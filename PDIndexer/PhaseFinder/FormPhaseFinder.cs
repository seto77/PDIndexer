using Crystallography;
using Crystallography.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using L = Crystallography.Localization;

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): 「結晶相検索」。自動検出した (または手動で選んだ) ピークの位置から、データベースの結晶を検索する。
/// 文言は日本語と英語だけ (画面が決まってから 11 言語にする)。変わらない文は Designer に日本語で書き、英語は SetEnglishTexts で替える</summary>
public partial class FormPhaseFinder : FormBase
{
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public FormMain formMain { get; set; }

    /// <summary>プロファイル上でピークを選んでいる最中か</summary>
    [Browsable(false)]
    public bool Picking { get; private set; }

    #region プロファイルごとの状態
    private class FindResult
    {
        public string Signature;
        public FindRequest Request;
        public List<FindPhase> Phases;
        public int Passed, Total;
        /// <summary>プロファイルと照合したときの、照合の器と線源 (照合していなければ null)</summary>
        public ProfileVerifier Verifier;
        public WaveSource Source;
        /// <summary>見込みの小さい相も表に出すか</summary>
        public bool ShowMinor;
        /// <summary>表に出す相の数の上限 (「さらに表示」で増える)</summary>
        public int Limit = MaxRows;
        /// <summary>表に出す相 (上限の前)</summary>
        public List<FindPhase> Shown => ShowMinor ? Phases : [.. Phases.Where(p => !p.Minor)];
        /// <summary>展開している相</summary>
        public readonly HashSet<FindPhase> Expanded = [];
    }

    private class ProfileState
    {
        public bool Manual;
        /// <summary>自動で検出した d (nm)。null は未検出</summary>
        public double[] Auto;
        /// <summary>自分で選んだ d (nm)</summary>
        public List<double> Hand = [];
        public int HandSelected = -1;
        public FindResult AutoResult, HandResult;
        /// <summary>測定の条件と、プロファイルの処理の設定 (変わったら検出し直す)</summary>
        public HorizontalAxisProperty Source;
        public string Process;
        public int Sensitivity = -1;
    }

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<DiffractionProfile2, ProfileState> states = [];
    private DiffractionProfile2 target;
    private ProfileState State => target == null ? null : states.GetOrCreateValue(target);
    private double[] Peaks => State == null ? [] : State.Manual ? [.. State.Hand] : State.Auto ?? [];
    private FindResult Result => State == null ? null : State.Manual ? State.HandResult : State.AutoResult;
    #endregion

    private PhaseSearcher finder;
    private FormPeriodicTable periodicTable;
    private CancellationTokenSource searching;
    private bool skipEvent, replacing, detailsOpen, syncing;
    private readonly Dictionary<(int Index, double Scale), Crystal> addedCrystals = [];
    private int detailsHeight;
    private string added = "";
    private string message = "";

    // 仮表示
    private FindCandidate selected;
    private (double D, double I, LineState State)[] previewLines = [];
    /// <summary>仮表示の線を、プロファイルと照合した結果で描き分けるか</summary>
    private bool previewClassified;
    private const int MaxRows = 200;
    private int previewVersion;

    private static readonly double[] tolerances = [0.002, 0.005, 0.01, 0.02], stretches = [0, 0.02, 0.05, 0.1];
    private static readonly (int Max, double Sigma)[] sensitivities = [(8, 20), (14, 8), (24, 4)];

    private double Tolerance => tolerances[Math.Max(0, comboBoxTolerance.SelectedIndex)];
    private double Stretch => stretches[Math.Max(0, comboBoxStretch.SelectedIndex)];
    private byte[] Required => periodicTable?.Includes ?? [];
    private byte[] Excluded => periodicTable?.Excludes ?? [];

    public FormPhaseFinder()
    {
        InitializeComponent();
        if (System.Threading.Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName != "ja") SetEnglishTexts();
        skipEvent = true;
        comboBoxTolerance.SelectedIndex = 1;
        comboBoxStretch.SelectedIndex = 0;
        comboBoxSensitivity.SelectedIndex = 1;
        skipEvent = false;
    }

    /// <summary>変わらない文の英語 (日本語は Designer にある)</summary>
    private void SetEnglishTexts()
    {
        Text = "Phase Finder";
        groupBoxPeaks.Text = "Peaks to search with";
        radioButtonAuto.Text = "Automatic";
        radioButtonManual.Text = "Manual";
        buttonPick.Text = "Pick on profile";
        buttonFinishPick.Text = "Done";
        buttonClearManual.Text = "Delete all";
        buttonCopy.Text = "Copy automatic peaks";
        buttonReplace.Text = "Replace";
        buttonReplaceCancel.Text = "Cancel";
        buttonElements.Text = "Elements...";
        buttonFind.Text = "Search";
        buttonStop.Text = "Stop";
        labelTolerance.Text = "d-spacing tolerance";
        labelStretch.Text = "Lattice scaling";
        labelSensitivity.Text = "Sensitivity";
        comboBoxTolerance.Items[1] = "0.5 % (default)";
        comboBoxStretch.Items[0] = "0 % (default)";
        (comboBoxSensitivity.Items[0], comboBoxSensitivity.Items[1], comboBoxSensitivity.Items[2]) = ("Low", "Medium (default)", "High");
        ColumnSpaceGroup.HeaderText = "Space group";
        (ColumnName.HeaderText, ColumnMatched.HeaderText, ColumnDeviation.HeaderText, ColumnStretch.HeaderText) = ("Crystal", "Matched", "Deviation", "Scaling");
        ColumnMatched.ToolTipText = "Number of matched peaks / number of peaks used in the search";
        ColumnDeviation.ToolTipText = "RMS of the relative d-spacing differences of the matched peaks";
        ColumnStretch.ToolTipText = "Scaling of the candidate lattice to fit the observation";
        ColumnAgreement.HeaderText = "Agreement";
        ColumnAgreement.ToolTipText = "0 to 100. How much of the heights of the peaks used in the search the phase covers,\nminus the expected lines that are missing in the profile.\nLines hidden by other peaks are not penalized.\nIt is neither a probability nor a phase fraction, and cannot be compared between profiles.";
        checkBoxVerify.Text = "Compare the lines of candidates with the profile";
        toolTip.SetToolTip(checkBoxVerify, "Calculate the diffraction lines and intensities of the\r\ncandidates, and rank them by whether the expected lines\r\nare in the profile (only for profiles measured in 2θ\r\nwith monochromatic X-rays). Turn it off when the intensities are\r\nnot reliable, e.g. strong preferred orientation.");
        linkLabelMore.Text = "More";
        toolTip.SetToolTip(linkLabelMinor, "Phases much less likely than the others are normally not\r\nlisted. Show them to look for a minor phase in a mixture.");
        buttonAdd.Text = "&Add to crystal list";
        toolTip.SetToolTip(buttonPick, "Pick peaks on the profile. Press Esc to finish.\r\nCtrl+click (or double-click): add\r\nClick: select\r\nCtrl+right-click: delete\r\nThe position snaps to the nearby top (except while\r\nAlt is pressed).");
        toolTip.SetToolTip(buttonCopy, "Copy the automatically detected peaks to the manual\r\nselection, so that you can edit them before searching.\r\nThe automatic peaks are kept as they are.");
        toolTip.SetToolTip(buttonElements, "Open the periodic table to choose which elements must\r\nbe included (blue) or excluded (red). For only Si and O,\r\nexclude all the elements and set Si and O back to yellow.");
        toolTip.SetToolTip(comboBoxTolerance, "An observed d-spacing matches one in the database when\r\ntheir relative difference is within this tolerance.");
        toolTip.SetToolTip(comboBoxStretch, "For samples with a contracted or expanded lattice (high\r\npressure, high temperature, etc.), all the d-spacings of\r\na candidate are scaled by the same ratio. A larger range\r\nalso increases accidental matches.");
        toolTip.SetToolTip(comboBoxSensitivity, "A higher sensitivity detects weaker peaks\r\n(and more of them).");
        toolTip.SetToolTip(buttonAdd, "Add the selected candidate to the crystal list.\r\nThe list is not changed until you press this.");
    }

    #region 開く・閉じる
    private bool placed;
    private void FormPhaseFinder_VisibleChanged(object sender, EventArgs e)
    {
        if (formMain == null) return;
        if (Visible)
        {
            if (!placed)
            {// メイン画面の右、入らなければ左、それも無ければメイン画面の右端に重ねる
                placed = true;
                var m = formMain.Bounds;
                var area = Screen.FromControl(formMain).WorkingArea;
                if (area.Right - m.Right - 8 is var room && room < Width && room >= MinimumSize.Width) Width = room;
                int x = m.Right + Width + 8 <= area.Right ? m.Right + 8 : m.Left - Width - 8 >= area.Left ? m.Left - Width - 8 : Math.Max(area.Left, area.Right - Width - 8);
                Location = new Point(x, Math.Max(area.Top, Math.Min(m.Top, area.Bottom - Height)));
            }
            SyncTarget();
            UpdateView();
        }
        else
        {
            Cancel();
            Picking = replacing = false;
            Select(null);
            if (periodicTable is { Visible: true }) periodicTable.Visible = false;
        }
        formMain.Draw();
    }

    private void FormPhaseFinder_FormClosing(object sender, FormClosingEventArgs e)
    {
        e.Cancel = true;
        formMain.toolStripButtonPhaseFinder.Checked = false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            if (!EscapePressed()) formMain.toolStripButtonPhaseFinder.Checked = false;
            return true;
        }
        if (keyData == (Keys.Alt | Keys.R) && dataGridViewResult.Rows.Count > 0)
        {
            dataGridViewResult.Focus();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Esc で 1 つ戻す。戻すものがあれば true</summary>
    internal bool EscapePressed()
    {
        if (replacing) replacing = false;
        else if (Picking) Picking = false;
        else if (searching != null) Cancel();
        else return false;
        UpdateView();
        formMain.Draw();
        return true;
    }
    #endregion

    #region メイン画面からの呼び出し
    /// <summary>メイン画面の描画の前に呼ばれる。対象のプロファイルや測定の条件が変わっていれば、状態を切り替える</summary>
    internal void SyncTarget()
    {
        if (!Visible) return;
        var current = formMain.CurrentProfile;
        var changed = !ReferenceEquals(current, target);
        if (changed)
        {
            Cancel();
            Picking = replacing = false;
            target = current;
            added = message = "";
            Select(null, false);
        }
        if (State is { } s)
        {
            var process = ProcessKey(target);
            if (s.Process != null && (s.Source != target.SrcProperty || s.Process != process))
            {
                Cancel();
                Select(null, false);
                replacing = false;
                added = message = "";
                s.Auto = null;
                s.AutoResult = s.HandResult = null;
                var (a, b) = (s.Source, target.SrcProperty);
                if (a != b && a.AxisMode == b.AxisMode && a.TwoThetaUnit == b.TwoThetaUnit && a.EnergyUnit == b.EnergyUnit && a.DspacingUnit == b.DspacingUnit && a.WaveNumberUnit == b.WaveNumberUnit && a.TofTimeUnit == b.TofTimeUnit)
                    for (int i = 0; i < s.Hand.Count; i++) // 波長などの較正が変わっても、拾った点は、測った横軸の位置を保つ
                        s.Hand[i] = HorizontalAxisConverter.ConvertToD(HorizontalAxisConverter.ConvertFromD(s.Hand[i], a), b);
                changed = true;
            }
            (s.Source, s.Process) = (target.SrcProperty, process);
            if (s.Auto != null && s.Sensitivity != comboBoxSensitivity.SelectedIndex)
            {// 検出感度は全プロファイル共通なので、ほかのプロファイルを見ている間に変えたら、検出し直す
                (s.Auto, s.AutoResult) = (null, null);
                changed = true;
            }
            if (Picking && !formMain.IsProfileShown(target)) // 見えていない曲線には拾わせない
            {
                Picking = false;
                changed = true;
            }
        }
        if (changed || labelAxis.Text != AxisText || shown != (target != null && formMain.IsProfileShown(target)))
        {
            syncing = true;
            UpdateView();
            syncing = false;
        }
    }
    private bool shown;
    private string AxisText => target == null ? "" : formMain.AxisCaption;

    /// <summary>ピークの位置や強度を変える処理の設定を 1 つの文字列にする (表示の軸は含めない)</summary>
    private static string ProcessKey(DiffractionProfile2 d)
        => $"{d.SourceProfile.Pt.Count} {d.DoesTwoThetaOffset} {d.TwoThetaOffsetCoeff0} {d.TwoThetaOffsetCoeff1} {d.TwoThetaOffsetCoeff2} {d.IsShiftX} {d.ShiftX} {d.DoesSmoothing} {d.SazitkyGorayM} {d.SazitkyGorayN} {d.DoesRemoveKalpha2} {d.DoesBandpassFilter} {d.DoesHighPath} {d.DoesLowPath} {d.HighPathLimit} {d.LowPathLimit} {d.SubtractBackground} {d.BgMode} {d.BackgroundReferrenceScale} {d.DoesMaskAndInterpolate} {string.Join(",", d.maskingRanges?.Select(r => $"{r.Minimum}-{r.Maximum}") ?? [])} {d.BgPointsNumber} {string.Join(",", d.BgPoints?.Select(p => $"{p.X:R}:{p.Y:R}") ?? [])}";

    /// <summary>選んでいる間の、プロファイルのクリック。処理したら true (メイン画面の普段の操作をしない)</summary>
    internal bool GraphMouseDown(MouseEventArgs e, PointD pt)
    {
        if (!Picking || State is not { } s) return false;
        var data = target.Profile.Pt;
        if (e.Button == MouseButtons.Left && (e.Y < BannerHeight || data.Count == 0 || pt.X < data[0].X || pt.X > data[^1].X)) return true; // 案内の帯と、データの無い所では拾わない
        var range = Math.Abs(formMain.ConvToRealCoord(e.X + 8, e.Y).X - pt.X);
        int near = -1;
        for (int i = 0; i < s.Hand.Count; i++)
        {
            var dev = Math.Abs(HorizontalAxisConverter.ConvertFromD(s.Hand[i], formMain.HorizontalAxisProperty) - pt.X);
            if (dev <= range && (near < 0 || dev < Math.Abs(HorizontalAxisConverter.ConvertFromD(s.Hand[near], formMain.HorizontalAxisProperty) - pt.X))) near = i;
        }
        var ctrl = (ModifierKeys & Keys.Control) != 0;
        if (e.Button == MouseButtons.Left && (ctrl && e.Clicks == 1 || !ctrl && e.Clicks == 2))
        {
            var x = (ModifierKeys & Keys.Alt) != 0 ? pt.X : PeakDetector.Snap(LinearPoints(), pt.X, range * 5 / 8); // 吸着は 5 px、選択と削除は 8 px
            var d = HorizontalAxisConverter.ConvertToD(x, formMain.HorizontalAxisProperty);
            if (double.IsFinite(d) && d > 0)
            {
                if (!s.Hand.Any(h => Math.Abs(h / d - 1) < 1e-5)) s.Hand.Add(d);
                s.HandSelected = s.Hand.FindIndex(h => Math.Abs(h / d - 1) < 1e-5);
            }
        }
        else if (e.Button == MouseButtons.Left)
            s.HandSelected = near;
        else if (e.Button == MouseButtons.Right && ctrl)
        {
            if (near >= 0)
            {
                s.Hand.RemoveAt(near);
                s.HandSelected = -1;
            }
        }
        else
            return false; // 右ドラッグの拡大と中ドラッグの移動は、メイン画面が行う
        Select(null, false);
        added = message = "";
        UpdateView();
        formMain.Draw();
        return true;
    }

    private const int BannerHeight = 22;

    /// <summary>プロファイルの上の印 (検索に用いるピーク)・選択中の候補の回折線・案内の 1 行</summary>
    internal void DrawOverlay(Graphics g, Size size, int bottom)
    {
        if (!Visible || target == null || !formMain.IsProfileShown(target)) return;
        var axis = formMain.HorizontalAxisProperty;
        using var font = new Font("Segoe UI", 8.5F);

        // 仮表示: 下の帯に、破線と白抜きの菱形
        if (selected != null)
        {
            foreach (var (d, intensity, state) in previewLines)
            {
                var color = !previewClassified || state == LineState.Present ? Color.DarkOrange : state == LineState.Absent ? Color.Red : Color.Gray;
                using var pen = new Pen(color, 1.5F);
                using var dash = new Pen(color, previewClassified && state == LineState.Undecided ? 1F : 1.5F) { DashStyle = DashStyle.Dash };
                var x = HorizontalAxisConverter.ConvertFromD(d * selected.Scale, axis);
                if (!double.IsFinite(x) || x <= formMain.LowerX || x >= formMain.UpperX) continue;
                var px = formMain.ConvToPicBoxCoord(x, 0).X;
                float y = bottom - 24 - (float)(formMain.WaveColor == WaveColor.Monochrome ? 60 * Math.Sqrt(intensity) : 20); // 白色では強度が当てにならないので、高さを揃える
                g.DrawLine(dash, px, bottom, px, y + 4);
                if (previewClassified && state == LineState.Absent)
                {
                    g.DrawLine(pen, px - 4, y - 4, px + 4, y + 4);
                    g.DrawLine(pen, px - 4, y + 4, px + 4, y - 4);
                    continue;
                }
                PointF[] diamond = [new(px, y - 4), new(px + 4, y), new(px, y + 4), new(px - 4, y)];
                g.FillPolygon(Brushes.White, diamond);
                g.DrawPolygon(pen, diamond);
            }
            var caption = L.Loc(en: $"Candidate: {selectedText}", ja: $"候補: {selectedText}");
            using var back = new SolidBrush(Color.FromArgb(200, Color.White)); // 曲線に重なっても読めるように
            void write(string text, Brush brush, float cx)
            {
                g.FillRectangle(back, new RectangleF(new PointF(cx, bottom - 104), g.MeasureString(text, font)));
                g.DrawString(text, font, brush, cx, bottom - 104);
            }
            write(caption, Brushes.DarkOrange, 48);
            if (previewClassified)
            {
                float cx = 48 + g.MeasureString(caption, font).Width + 8;
                foreach (var (text, brush) in new[] { (L.Loc(en: "◇ peak found", ja: "◇ 対応するピークあり"), Brushes.DarkOrange), (L.Loc(en: "◇ undecided (overlap, weak)", ja: "◇ 判定保留（重なり・微弱）"), Brushes.Gray), (L.Loc(en: "× too low or missing", ja: "× 予想より低い、またはピークなし"), Brushes.Red) })
                {
                    write(text, brush, cx);
                    cx += g.MeasureString(text, font).Width + 8;
                }
            }
        }

        // 検索に用いるピーク: 曲線の少し上に、塗りつぶした円 (手動選択で選んでいるものは、外側に輪を付ける)
        var pt = target.Profile.Pt;
        var offset = formMain.ProfileOffset(target);
        foreach (var (d, i) in Peaks.Select((d, i) => (d, i)))
        {
            var x = HorizontalAxisConverter.ConvertFromD(d, axis);
            if (!double.IsFinite(x) || x <= formMain.LowerX || x >= formMain.UpperX || pt.Count == 0) continue;
            int k = pt.FindIndex(p => p.X >= x); // 横軸は昇順
            var y = k < 0 ? pt[^1].Y : k == 0 ? pt[0].Y : pt[k - 1].Y + (pt[k].Y - pt[k - 1].Y) * (x - pt[k - 1].X) / (pt[k].X - pt[k - 1].X);
            var p = formMain.ConvToPicBoxCoord(x, y + offset);
            float cy = Math.Max(Picking ? BannerHeight + 8 : 8, Math.Min(p.Y, bottom) - 10);
            g.FillEllipse(Brushes.Firebrick, p.X - 4.5F, cy - 4.5F, 9, 9);
            if (State.Manual && i == State.HandSelected)
            {
                using var ring = new Pen(Color.Firebrick, 1.5F);
                g.DrawEllipse(ring, p.X - 7.5F, cy - 7.5F, 15, 15);
            }
        }

        if (Picking)
        {
            using var brush = new SolidBrush(Color.FromArgb(235, SystemColors.Info));
            g.FillRectangle(brush, 0, 0, size.Width, BannerHeight);
            g.DrawString(L.Loc(en: $"{target.Name}: Ctrl+click or double-click to add, click to select, Ctrl+right-click to delete. Esc to finish.", ja: $"{target.Name}: Ctrl+クリック または ダブルクリックで追加、クリックで選択、Ctrl+右クリックで削除。Esc で終了。"), font, SystemBrushes.InfoText, 6, 3);
        }
    }
    #endregion

    #region 使うピーク
    private void radioButtonSource_CheckedChanged(object sender, EventArgs e)
    {
        if (skipEvent || State == null || State.Manual == radioButtonManual.Checked) return;
        Cancel();
        State.Manual = radioButtonManual.Checked;
        Picking = replacing = false;
        added = message = "";
        Select(null, false);
        UpdateView();
        formMain.Draw();
    }

    private void buttonCopy_Click(object sender, EventArgs e)
    {
        if (State.Hand.Count > 0)
        {
            replacing = true;
            UpdateView();
        }
        else
            copy();
    }
    private void buttonReplace_Click(object sender, EventArgs e) => copy();
    private void buttonReplaceCancel_Click(object sender, EventArgs e)
    {
        replacing = false;
        UpdateView();
    }
    private void copy()
    {
        replacing = false;
        State.Hand = [.. State.Auto];
        State.HandSelected = -1;
        Select(null, false);
        added = message = "";
        UpdateView();
        formMain.Draw();
    }

    private void buttonPick_Click(object sender, EventArgs e)
    {
        Picking = true;
        added = message = "";
        Select(null, false);
        UpdateView();
        formMain.Draw();
        formMain.Activate();
    }

    private void buttonFinishPick_Click(object sender, EventArgs e)
    {
        Picking = false;
        UpdateView();
        formMain.Draw();
    }

    private void buttonClearManual_Click(object sender, EventArgs e)
    {
        State.Hand.Clear();
        State.HandSelected = -1;
        Select(null, false);
        UpdateView();
        formMain.Draw();
    }

    /// <summary>対象のプロファイルの点 (横軸は表示の軸、強度はリニア)</summary>
    /// <summary>対象のプロファイル (いまの横軸、リニア強度)。対数表示では、表示の値を戻すのでなく、リニアで処理し直したもの (Kα2 の除去や背景の差し引きの効き方が違うため)</summary>
    private PointD[] LinearPoints()
    {
        IEnumerable<PointD> pt = !formMain.IsLogIntensity ? target.Profile.Pt
            : LinearProfiles.TryCreate(formMain.dataSet.DataTableProfile.Items, [target], formMain.HorizontalAxisProperty, out var linear, out _) ? linear[target].Profile.Pt
            : target.Profile.Pt.Select(p => new PointD(p.X, Math.Pow(10, p.Y)));
        return [.. pt.Where(p => double.IsFinite(p.X) && double.IsFinite(p.Y))];
    }
    #endregion

    #region 元素・詳しい設定
    private void buttonElements_Click(object sender, EventArgs e)
    {
        if (periodicTable == null)
        {
            periodicTable = new FormPeriodicTable { Owner = this, StartPosition = FormStartPosition.Manual };
            periodicTable.VisibleChanged += (_, _) => { if (!periodicTable.Visible) conditionChanged(); };
        }
        var p = buttonElements.PointToScreen(new Point(0, buttonElements.Height + 2));
        var area = Screen.FromControl(this).WorkingArea;
        periodicTable.Location = new Point(Math.Max(area.Left, Math.Min(p.X, area.Right - periodicTable.Width)), Math.Max(area.Top, Math.Min(p.Y, area.Bottom - periodicTable.Height)));
        periodicTable.Visible = true;
        periodicTable.BringToFront();
        UpdateView();
    }

    private void conditionChanged()
    {
        Select(null, false);
        added = message = "";
        UpdateView();
        formMain.Draw();
    }

    /// <summary>最後の 111 元素の状態から作る要約</summary>
    private string ElementSummary()
    {
        byte[] inc = Required, exc = Excluded;
        var sep = L.Loc(en: ", ", ja: "・");
        string join(IEnumerable<byte> z) => string.Join(sep, z.Select(n => AtomStatic.AtomicName(n)));
        if (inc.Length == 0 && exc.Length == 0) return L.Loc(en: "Any", ja: "指定なし");
        if (exc.Length > 55)
        {
            var allowed = Enumerable.Range(1, 111).Select(z => (byte)z).Where(z => !exc.Contains(z)).ToArray();
            if (allowed.Length == 0) return L.Loc(en: "No element is allowed", ja: "含められる元素がありません");
            var only = allowed.Length <= 6 ? L.Loc(en: $"Only {join(allowed)}", ja: $"{join(allowed)} のみ") : L.Loc(en: $"Only {allowed.Length} elements", ja: $"{allowed.Length} 元素のみ");
            return inc.Length == 0 ? only : only + L.Loc(en: $" (include {join(inc)})", ja: $" ({join(inc)} を含む)");
        }
        var t = new List<string>();
        if (inc.Length > 0) t.Add(L.Loc(en: $"Include {join(inc)}", ja: $"{join(inc)} を含む"));
        if (exc.Length > 0) t.Add(exc.Length <= 6 ? L.Loc(en: $"Exclude {join(exc)}", ja: $"{join(exc)} を除外") : L.Loc(en: $"Exclude {join(exc.Take(3))}, … ({exc.Length} elements)", ja: $"{join(exc.Take(3))} など {exc.Length} 元素を除外"));
        return string.Join(L.Loc(en: "; ", ja: "、"), t);
    }

    private void buttonDetails_Click(object sender, EventArgs e)
    {
        detailsOpen = !detailsOpen;
        UpdateView(false);
        // 開いた分だけ窓を伸ばす (画面に入らなければ、入るところまで)。閉じたら戻す
        if (detailsOpen)
        {
            var room = Screen.FromControl(this).WorkingArea.Bottom - Bottom;
            detailsHeight = Math.Clamp(tableLayoutPanelDetailItems.Height, 0, Math.Max(0, room));
            Height += detailsHeight;
        }
        else
            Height -= detailsHeight;
    }

    private void comboBox_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (skipEvent) return;
        if (sender == checkBoxVerify) Select(null);
        if (sender == comboBoxSensitivity && State != null)
            (State.Auto, State.AutoResult) = (null, null);
        replacing = false;
        conditionChanged();
    }
    #endregion

    #region 検索
    private string Signature() => string.Join(" ", Peaks.Select(d => d.ToString("R"))) + $"|{Tolerance}|{Stretch}|{string.Join(",", Required)}|{string.Join(",", Excluded)}|{checkBoxVerify.Checked}";

    private void Cancel()
    {
        searching?.Cancel();
        searching = null;
    }

    private void buttonStop_Click(object sender, EventArgs e)
    {
        Cancel();
        UpdateView();
    }

    private void buttonRetry_Click(object sender, EventArgs e)
    {
        skipEvent = true;
        comboBoxStretch.SelectedIndex = Stretch > 0 ? 0 : 2;
        skipEvent = false;
        buttonFind_Click(sender, e);
    }

    private async void buttonFind_Click(object sender, EventArgs e)
    {
        if (State is not { } s || searching != null) return;
        Picking = replacing = false;
        added = message = "";
        Select(null, false);
        var cts = searching = new CancellationTokenSource();
        bool manual = s.Manual;
        progressBar.Style = ProgressBarStyle.Marquee;
        UpdateView();
        formMain.Draw();
        try
        {
            if (!manual && s.Auto == null)
            {
                var (pt, axis, sensitivity) = (LinearPoints(), formMain.HorizontalAxisProperty, comboBoxSensitivity.SelectedIndex);
                var (max, sigma) = sensitivities[sensitivity];
                var found = await Task.Run(() => PeakDetector.Detect(pt, max, sigma));
                if (cts.IsCancellationRequested) return;
                s.Auto = [.. found.Select(x => HorizontalAxisConverter.ConvertToD(x, axis)).Where(d => double.IsFinite(d) && d > 0).OrderByDescending(d => d)];
                s.Sensitivity = sensitivity;
                formMain.Draw();
            }
            if (Peaks.Length == 0)
            {
                message = L.Loc(en: "No peak was found. Raise the sensitivity, or use 'Manual'.", ja: "ピークが見つかりません。「検出感度」を上げるか、「手動選択」で選んでください。");
                return;
            }
            var request = new FindRequest(Peaks, Tolerance, Stretch, Required, Excluded, MonochromaticXray);
            string signature = Signature();
            if (finder == null)
            {
                var prepared = await PrepareFinder(cts.Token);
                if (cts.IsCancellationRequested) return;
                finder ??= prepared;
                UpdateView();
            }
            var progress = new Progress<double>(v => { if (searching == cts) { progressBar.Style = ProgressBarStyle.Continuous; progressBar.Value = Math.Clamp((int)(v * 100), 0, 100); } });
            var (phases, passed, total) = await Task.Run(() => finder.Find(request, progress, cts.Token));
            if (cts.IsCancellationRequested) return;
            var result = new FindResult { Signature = signature, Request = request, Phases = phases, Passed = passed, Total = total };
            if (checkBoxVerify.Checked && phases.Count > 0 && AnglePoints() is { Length: > 50 } points)
            {// プロファイルとの照合 (2θ で測定した単色のプロファイルだけ)
                var source = target.SrcProperty.WaveSource;
                var wave = target.SrcProperty.WaveLength;
                var masks = MaskedAngles();
                var (verifier, verified) = await Task.Run(() => { var v = new ProfileVerifier(points, wave, request.D, request.Tolerance, masks); return (v, v.Usable ? finder.Verify(phases, request, v, source, progress, cts.Token) : null); });
                if (cts.IsCancellationRequested) return;
                if (verified != null && verified != phases) (result.Phases, result.Verifier, result.Source) = (verified, verifier, source);
            }
            if (manual) s.HandResult = result; else s.AutoResult = result;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (searching == cts) message = ex.Message; }
        finally
        {
            if (searching == cts) // 取り消された古い検索は、いまの画面に触らない
            {
                searching = null;
                UpdateView();
                formMain.Draw();
            }
        }
    }

    /// <summary>単色の X 線で、2θ で測定したプロファイルか</summary>
    private bool MonochromaticXray => target.SrcProperty is { AxisMode: HorizontalAxis.Angle, WaveSource: WaveSource.Xray, WaveColor: WaveColor.Monochrome, WaveLength: > 0 };

    /// <summary>照合に使うプロファイル: 横軸は 2θ (度)、強度はリニア。単色の X 線で、2θ で測定したものでなければ null</summary>
    private PointD[] AnglePoints()
    {
        var src = target.SrcProperty;
        if (!MonochromaticXray) return null;
        var axis = formMain.HorizontalAxisProperty;
        return [.. LinearPoints().Select(p => new PointD(ToAngle(p.X, axis), p.Y)).Where(p => double.IsFinite(p.X)).OrderBy(p => p.X).DistinctBy(p => p.X)];
    }

    private double ToAngle(double x, HorizontalAxisProperty axis) => 2 * Math.Asin(target.SrcProperty.WaveLength / 2 / HorizontalAxisConverter.ConvertToD(x, axis)) * 180 / Math.PI;

    /// <summary>マスクした区間 (2θ、度)。補間した値が入っているので、線の有無を判定しない</summary>
    private (double Min, double Max)[] MaskedAngles()
    {
        if (!target.DoesMaskAndInterpolate) return [];
        var axis = formMain.HorizontalAxisProperty;
        return [.. target.maskingRanges.Select(r => (A: ToAngle(r.Minimum, axis), B: ToAngle(r.Maximum, axis))).Where(r => double.IsFinite(r.A) && double.IsFinite(r.B)).Select(r => (Math.Min(r.A, r.B), Math.Max(r.A, r.B)))];
    }

    private void linkLabelMinor_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        if (Result is not { } r) return;
        (r.ShowMinor, r.Limit) = (!r.ShowMinor, MaxRows);
        UpdateView();
    }

    private void linkLabelMore_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        if (Result is not { } r) return;
        int row = dataGridViewResult.FirstDisplayedScrollingRowIndex;
        r.Limit += MaxRows;
        UpdateView();
        if (row >= 0 && row < dataGridViewResult.Rows.Count) dataGridViewResult.FirstDisplayedScrollingRowIndex = row;
    }

    /// <summary>AMCSD を読み込み (まだなら)、検索用の索引を作る。AMCSD は「結晶パラメーター」の画面と共用する</summary>
    private async Task<PhaseSearcher> PrepareFinder(CancellationToken token)
    {
        var db = formMain.formCrystal.crystalDatabaseControl;
        bool hasAmcsd() => db.Table.Count > 0 && Enumerable.Range(0, db.Table.Count).Any(i => db.Table.GetDataType(i) == (byte)Crystal2.DataType.AMCSD);
        if (!db.Enabled || !hasAmcsd())
        {
            var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void changed(object o, double v, string text) { if (v >= 1 && text.StartsWith("Total loading time", StringComparison.Ordinal)) loaded.TrySetResult(); }
            db.ProgressChanged += changed;
            try
            {
                if (!db.AMCSD_Checked) db.AMCSD_Checked = true; // 読み込みが始まる
                else if (db.Enabled) throw new InvalidOperationException(L.Loc(en: "AMCSD could not be loaded.", ja: "AMCSD を読み込めませんでした。"));
                await loaded.Task.WaitAsync(TimeSpan.FromMinutes(2), token);
            }
            finally { db.ProgressChanged -= changed; }
            if (!hasAmcsd()) throw new InvalidOperationException(L.Loc(en: "AMCSD could not be loaded.", ja: "AMCSD を読み込めませんでした。"));
        }
        var data = Enumerable.Range(0, db.Table.Count).Where(i => db.Table.GetDataType(i) == (byte)Crystal2.DataType.AMCSD).Select(i => (byte[])db.Table.Rows[i][0]).ToArray();
        return await Task.Run(() => new PhaseSearcher(data, token), token);
    }
    #endregion

    #region 候補・仮表示・追加
    /// <summary>結果の表の行。相の行 (Child = false) は、代表の登録 (先頭) を指す</summary>
    private record ResultRow(FindPhase Phase, FindCandidate Candidate, bool Child);

    private void dataGridViewResult_SelectionChanged(object sender, EventArgs e)
    {
        if (skipEvent) return;
        added = "";
        Select((dataGridViewResult.SelectedRows.Count == 1 ? dataGridViewResult.SelectedRows[0].Tag as ResultRow : null)?.Candidate);
        UpdateView(false);
    }

    private void dataGridViewResult_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex >= 0 && e.ColumnIndex == ColumnName.Index && e.Button == MouseButtons.Left && e.X < LogicalToDeviceUnits(18)) Toggle(e.RowIndex, null);
    }

    private void dataGridViewResult_CellMouseDoubleClick(object sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex >= 0 && e.Button == MouseButtons.Left && !(e.ColumnIndex == ColumnName.Index && e.X < LogicalToDeviceUnits(18))) Toggle(e.RowIndex, null);
    }

    private void dataGridViewResult_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode is not (Keys.Right or Keys.Left) || dataGridViewResult.SelectedRows.Count != 1) return;
        e.Handled = true;
        var row = dataGridViewResult.SelectedRows[0];
        if (row.Tag is ResultRow { Child: true } c)
        {
            if (e.KeyCode == Keys.Left) // 登録の行では、相の行に戻る
                foreach (DataGridViewRow r in dataGridViewResult.Rows)
                    if (r.Tag is ResultRow { Child: false } p && p.Phase == c.Phase)
                    {
                        dataGridViewResult.CurrentCell = r.Cells[0];
                        r.Selected = true;
                    }
        }
        else
            Toggle(row.Index, e.KeyCode == Keys.Right);
    }

    /// <summary>相の行を開く (中の登録を 1 件ずつ並べる) ・閉じる。open が null のときは切り替える</summary>
    private void Toggle(int index, bool? open)
    {
        if (Result is not { } r || dataGridViewResult.Rows[index].Tag is not ResultRow { Child: false } row || row.Phase.Members.Count < 2) return;
        var expanded = r.Expanded.Contains(row.Phase);
        if (open == expanded) return;
        skipEvent = true;
        if (expanded)
        {
            r.Expanded.Remove(row.Phase);
            while (index + 1 < dataGridViewResult.Rows.Count && dataGridViewResult.Rows[index + 1].Tag is ResultRow { Child: true })
                dataGridViewResult.Rows.RemoveAt(index + 1);
        }
        else
        {
            r.Expanded.Add(row.Phase);
            dataGridViewResult.Rows.InsertRange(index + 1, [.. row.Phase.Members.Select(m => MakeRow(new ResultRow(row.Phase, m, true)))]);
        }
        dataGridViewResult.Rows[index].Cells[0].Value = PhaseText(row.Phase, !expanded);
        dataGridViewResult.CurrentCell = dataGridViewResult.Rows[index].Cells[0];
        dataGridViewResult.Rows[index].Selected = true;
        skipEvent = false;
        if (selected != row.Candidate) dataGridViewResult_SelectionChanged(this, EventArgs.Empty);
    }

    private static string PhaseText(FindPhase p, bool expanded) => p.Members.Count > 1 ? $"{(expanded ? "▾" : "▸")} {p.Name} ({p.Members.Count})" : p.Name;

    /// <summary>空間群の記号。"P2sub1/m=P2sub1/m11"・"Fd-3m(1)"・"R-3cHex" などの補足を除く</summary>
    private static string SpaceGroupText(short sym, bool setting)
    {
        var hm = SymmetryStatic.Symmetries[sym].SpaceGroupHMStr.Split('=');
        return SeitzNotation.PrettyHM(System.Text.RegularExpressions.Regex.Replace(setting ? hm[^1] : hm[0], @"\(\d\)$|Hex$|Rho$", ""));
    }

    private DataGridViewRow MakeRow(ResultRow r)
    {
        var c = r.Candidate;
        var row = new DataGridViewRow { Tag = r };
        row.CreateCells(dataGridViewResult);
        var c2 = r.Child ? finder.Get(c.Index) : null;
        row.Cells[ColumnName.Index].Value = r.Child ? EntryText(c2) : PhaseText(r.Phase, Result?.Expanded.Contains(r.Phase) == true);
        row.Cells[ColumnName.Index].Style.Padding = new Padding(LogicalToDeviceUnits(r.Child ? 24 : r.Phase.Members.Count > 1 ? 0 : 12), 0, 0, 0);
        row.Cells[ColumnSpaceGroup.Index].Value = r.Child && c.Sym == r.Phase.Members[0].Sym ? "" : SpaceGroupText(c.Sym, r.Child); // 登録の行には、代表と軸の取り方が違うときだけ出す
        row.Cells[ColumnMatched.Index].Value = $"{c.Matched} / {c.Used}";
        row.Cells[ColumnAgreement.Index].Value = double.IsNaN(c.Agreement) ? "" : $"{c.Agreement * 100:f0}";
        row.Cells[ColumnDeviation.Index].Value = $"{c.Deviation * 100:f2} %";
        row.Cells[ColumnStretch.Index].Value = $"{(c.Scale - 1) * 100:+0.0;-0.0;0.0} %";
        row.Cells[ColumnSpaceGroup.Index].ToolTipText = $"No. {SymmetryStatic.Symmetries[c.Sym].SpaceGroupNumber}";
        if (r.Child)
        {
            row.Cells[ColumnName.Index].ToolTipText = EntryDetails(c2);
            row.DefaultCellStyle.BackColor = Color.FromArgb(246, 246, 246);
        }
        return row;
    }

    /// <summary>登録 1 件の出どころ: 著者 (年)</summary>
    private static string EntrySource(Crystal2 c)
    {
        var authors = (c.auth ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var author = authors.Length == 0 ? "" : System.Text.RegularExpressions.Regex.Replace(authors[0], @"(\s+[A-Z]{1,2}\.?)+$", "");
        var year = System.Text.RegularExpressions.Regex.Match(c.jour ?? "", @"\((\d{4})\)");
        return $"{author}{(authors.Length > 1 ? L.Loc(en: " et al.", ja: " ほか") : "")}{(year.Success ? $" ({year.Groups[1].Value})" : "")}";
    }

    /// <summary>登録 1 件の見出し: 著者 (年) と、測定の温度・圧力。無ければ化学式</summary>
    private static string EntryText(Crystal2 c)
    {
        var conditions = string.Join(", ", System.Text.RegularExpressions.Regex.Matches(c.sect ?? "", @"\b[TP]\s*=\s*[-+~<>]?\s*\d+(\.\d+)?(\s*(deg\.? ?C|C|K|GPa|MPa|kbars?|kb|bars?|atm)\b)?")
            .Select(m => System.Text.RegularExpressions.Regex.Replace(m.Value.Trim(), @"\s*(deg\.? ?)?C$", " °C")).Distinct());
        return $"{EntrySource(c)}: {(conditions != "" ? conditions : c.formula)}";
    }

    /// <summary>登録 1 件の説明 (カーソルを合わせたとき): 化学式・格子定数・題名など・雑誌</summary>
    private static string EntryDetails(Crystal2 c)
    {
        var v = c.CellOnlyValue;
        var angles = v.Alpha == 90 && v.Beta == 90 && v.Gamma == 90 ? "" : $"  α {v.Alpha:g6}  β {v.Beta:g6}  γ {v.Gamma:g6}°";
        return $"{c.name}   {c.formula}\na {v.A:f4}  b {v.B:f4}  c {v.C:f4} Å{angles}\n{(c.sect ?? "").Trim()}\n{c.auth}\n{c.jour}";
    }

    /// <summary>選択中の登録の名前と出どころ</summary>
    private string selectedText = "";

    private async void Select(FindCandidate c, bool draw = true)
    {
        selected = c;
        selectedText = c == null ? "" : finder.Get(c.Index) is var entry && EntrySource(entry) is { Length: > 0 } source ? $"{c.Name}, {source}" : c.Name;
        (previewLines, previewClassified) = ([], false);
        var version = ++previewVersion;
        if (c == null)
        {
            if (draw) formMain.Draw();
            return;
        }
        var c2 = finder.Get(c.Index);
        previewLines = [.. c2.d.Select(d => ((double)d, 0.2, LineState.Undecided))]; // 先に登録の 16 本を出し、計算できたら強度つきの線に替える
        if (draw) formMain.Draw();
        double dMin = Peaks.DefaultIfEmpty(0.1).Min() * 0.9 / c.Scale, wave = formMain.WaveLength;
        var (waveSource, color) = (formMain.WaveSource, formMain.WaveColor);
        try
        {
            if (Result is { Verifier: { } verifier } r && r.Signature == Signature())
            {// 照合した候補は、線ごとに「ある・判定できない・無い」を描き分ける
                var classified = await Task.Run(() => verifier.Classify(finder.Lines(c.Index, verifier.Wave, r.Source, verifier.MinD / (1 + r.Request.Stretch)) ?? [], c.Scale));
                if (version != previewVersion) return;
                if (classified.Length > 0)
                {
                    (previewLines, previewClassified) = ([.. classified.Where(q => q.I > 0.005)], true);
                    formMain.Draw();
                    return;
                }
            }
            var lines = await Task.Run(() =>
            {
                var cry = Crystal2.GetCrystal(c2);
                cry.SetPlanes(1000, dMin, true, true, false, true, HorizontalAxis.d, 1e-4, wave);
                cry.SetPeakIntensity(waveSource, color, wave, null);
                return cry.Plane.Where(p => p.Intensity > 0.005).Select(p => (p.d, p.Intensity, LineState.Undecided)).ToArray();
            });
            if (version != previewVersion || lines.Length == 0) return;
            previewLines = lines;
            formMain.Draw();
        }
        catch { } // 強度の計算に失敗しても、登録の 16 本は出ている
    }

    private void buttonAdd_Click(object sender, EventArgs e)
    {
        if (selected is not { } c || !CanAdd(c)) return;
        var cry = Crystal2.GetCrystal(finder.Get(c.Index));
        addedCrystals[(c.Index, c.Scale)] = cry;
        cry.SaveInitialCellConstants();
        if (c.Scale != 1)
        {
            cry.A *= c.Scale; cry.B *= c.Scale; cry.C *= c.Scale;
            cry.SetAxis();
        }
        Select(null, false);
        formMain.formCrystal.AddCrystal(cry);
        added = c.Name;
        skipEvent = true;
        dataGridViewResult.ClearSelection();
        skipEvent = false;
        UpdateView(false);
    }
    #endregion

    #region 表示の更新
    /// <summary>いまの対象・条件で有効な表の行で、まだ (同じ伸縮で) 結晶リストに入れていないか</summary>
    private bool CanAdd(FindCandidate c)
        => c != null && Result is { } r && r.Signature == Signature() && r.Phases.Any(p => p.Members.Contains(c)) && searching == null && periodicTable is not { Visible: true }
        && !(addedCrystals.TryGetValue((c.Index, c.Scale), out var cry) && formMain.dataSet.DataTableCrystal.Items.Any(x => ReferenceEquals(x, cry)));

    private void SetNext(Button b, bool next)
    {// 次に押すボタンだけを強調する
        b.UseVisualStyleBackColor = !next;
        b.BackColor = next ? Color.SteelBlue : SystemColors.Control;
        b.ForeColor = next ? SystemColors.ControlLightLight : SystemColors.ControlText;
    }

    private void UpdateView(bool rows = true)
    {
        if (formMain == null || IsDisposed) return;
        var (s, r, peaks, busy) = (State, Result, Peaks, searching != null);
        bool has = s != null, stale = r != null && r.Signature != Signature(), editing = periodicTable is { Visible: true };
        bool valid = r != null && !stale && !busy && !editing;
        bool zero = valid && r.Phases.Count == 0;
        if (selected != null && (!valid || !r.Phases.Any(p => p.Members.Contains(selected))))
        {// 表から消えた候補は、仮表示も追加もできない
            Select(null, false);
            if (!syncing) formMain.Draw();
        }
        replacing &= has && s.Manual && s.Auto is { Length: > 0 } && s.Hand.Count > 0;
        shown = has && formMain.IsProfileShown(target);

        SuspendLayout();
        tableLayoutPanelRoot.SuspendLayout();
        skipEvent = true;
        labelTarget.Text = has ? target.Name : L.Loc(en: "No profile", ja: "プロファイルなし");
        labelAxis.Text = AxisText;
        groupBoxPeaks.Enabled = has;
        radioButtonAuto.Checked = !has || !s.Manual;
        radioButtonManual.Checked = has && s.Manual;
        string count(int n) => L.Loc(en: n == 1 ? "1 peak" : $"{n} peaks", ja: $"{n} 本");
        labelAutoCount.Text = s?.Auto == null ? "" : count(s.Auto.Length);
        labelManualCount.Text = s == null || s.Hand.Count == 0 && !s.Manual ? "" : count(s.Hand.Count);
        buttonCopy.Visible = has && s.Manual && s.Auto is { Length: > 0 } && !replacing && !Picking;
        buttonCopy.Enabled = !busy;
        tableLayoutPanelReplace.Visible = replacing;
        labelReplace.Text = replacing ? L.Loc(en: $"Replace your {count(s.Hand.Count)} with the {s.Auto.Length} automatic ones?", ja: $"現在の {s.Hand.Count} 本を、自動検出の {s.Auto.Length} 本に置き換えますか?") : "";
        tableLayoutPanelPick.Visible = has && s.Manual;
        buttonPick.Visible = !Picking;
        buttonFinishPick.Visible = Picking;
        buttonClearManual.Visible = has && s.Hand.Count > 0 && !Picking;
        buttonPick.Enabled = !busy && shown && !editing;
        buttonClearManual.Enabled = !busy;

        buttonElements.Enabled = has && !busy && !Picking;
        labelElements.Text = ElementSummary();
        buttonFind.Enabled = has && !busy && !editing && (!s.Manual || s.Hand.Count > 0);
        buttonStop.Visible = busy;
        buttonDetails.Enabled = has && !busy && !Picking;
        buttonDetails.Text = (detailsOpen ? "▾ " : "▸ ") + L.Loc(en: "Options", ja: "詳細設定");
        tableLayoutPanelDetailItems.Visible = detailsOpen;
        tableLayoutPanelDetailItems.Enabled = buttonDetails.Enabled;
        labelSensitivity.Visible = comboBoxSensitivity.Visible = !has || !s.Manual;
        var differ = new List<string>();
        if (comboBoxTolerance.SelectedIndex != 1) differ.Add(L.Loc(en: $"tolerance {comboBoxTolerance.Text}", ja: $"許容誤差 {comboBoxTolerance.Text}"));
        if (comboBoxStretch.SelectedIndex != 0) differ.Add(L.Loc(en: $"scaling {comboBoxStretch.Text}", ja: $"伸縮 {comboBoxStretch.Text}"));
        if (comboBoxSensitivity.SelectedIndex != 1) differ.Add(L.Loc(en: $"sensitivity {comboBoxSensitivity.Text}", ja: $"感度 {comboBoxSensitivity.Text}"));
        if (!checkBoxVerify.Checked) differ.Add(L.Loc(en: "no comparison with the profile", ja: "照合なし"));
        labelDetails.Text = differ.Count == 0 ? L.Loc(en: "default", ja: "既定") : string.Join(L.Loc(en: ", ", ja: "、"), differ);

        int n = r?.Phases.Count ?? 0, m = r?.Request.D.Length ?? 0;
        var list = r?.Shown ?? [];
        labelResult.Text = !has ? "" : busy ? (finder == null ? L.Loc(en: "Preparing the database", ja: "データベースを準備中") : L.Loc(en: "Searching", ja: "検索中")) : r == null ? ""
            : stale ? L.Loc(en: "The conditions have changed", ja: "条件が変わりました")
            : n == 0 ? L.Loc(en: $"No candidates, {count(m)}", ja: $"候補なし、ピーク {m} 本")
            : list.Count > r.Limit ? L.Loc(en: $"Top {r.Limit} of {list.Count} phases, {count(m)}", ja: $"候補 {list.Count} 相のうち上位 {r.Limit} 相、ピーク {m} 本")
            : L.Loc(en: $"{list.Count} phase{(list.Count == 1 ? "" : "s")}, {count(m)}", ja: $"候補 {list.Count} 相、ピーク {m} 本");
        int minor = valid ? n - r.Phases.Count(p => !p.Minor) : 0;
        linkLabelMinor.Visible = minor > 0;
        linkLabelMinor.Text = minor == 0 ? "" : r.ShowMinor ? L.Loc(en: "Hide less likely ones", ja: "見込みの小さい相を隠す") : L.Loc(en: $"Show {minor} less likely", ja: $"ほかの {minor} 相も表示");
        linkLabelMore.Visible = valid && list.Count > r.Limit;
        progressBar.Visible = busy;
        if (rows)
        {
            dataGridViewResult.Rows.Clear();
            if (valid)
                dataGridViewResult.Rows.AddRange([.. list.Take(r.Limit).SelectMany(p => r.Expanded.Contains(p) ? p.Members.Select(m => new ResultRow(p, m, true)).Prepend(new ResultRow(p, p.Members[0], false)) : [new ResultRow(p, p.Members[0], false)]).Select(MakeRow)]);
            dataGridViewResult.ClearSelection();
            var same = dataGridViewResult.Rows.Cast<DataGridViewRow>().Where(row => selected != null && (row.Tag as ResultRow)?.Candidate == selected).ToArray(); // 作り直しても、選んでいた行は選んだままにする
            if (same.Length > 0) same[0].Selected = true;
            else if (selected != null)
            {// 表に出さなくなった候補は、仮表示も追加もしない
                Select(null, false);
                if (!syncing) formMain.Draw();
            }
        }
        ColumnStretch.Visible = r != null && r.Request.Stretch > 0;
        ColumnAgreement.Visible = r?.Verifier != null;

        bool canRetry = zero && r.Passed > 0 && r.Request.D.Length >= 3 && Stretch == 0, back = valid && Stretch > 0;
        tableLayoutPanelRetry.Visible = canRetry || back;
        buttonRetry.Text = back ? L.Loc(en: "Search without scaling", ja: "伸縮なしで再検索") : L.Loc(en: "Search with ±5 % scaling", ja: "格子の伸縮 ±5 % で再検索");
        labelRetry.Text = back ? L.Loc(en: "All the d-spacings are scaled by the same ratio. Accidental matches have also increased.", ja: "すべての d 値を同じ割合で伸縮しています。偶然一致する候補も増えています。")
            : L.Loc(en: "All the d-spacings are scaled by the same ratio. Accidental matches also increase.", ja: "すべての d 値を同じ割合で伸縮します。偶然一致する候補も増えます。");
        labelPreview.Text = added != "" ? L.Loc(en: $"Added: {added}", ja: $"追加済み: {added}") : selected != null ? L.Loc(en: $"Selected: {selectedText}", ja: $"選択中: {selectedText}") : L.Loc(en: "None selected", ja: "未選択");
        buttonAdd.Enabled = CanAdd(selected);

        SetNext(buttonPick, has && s.Manual && s.Hand.Count == 0 && !busy);
        SetNext(buttonFind, buttonFind.Enabled && (r == null || stale));
        SetNext(buttonRetry, canRetry);
        SetNext(buttonAdd, buttonAdd.Enabled);

        var scaled = selected == null || selected.Scale == 1 ? "" : $"{(selected.Scale - 1) * 100:+0.0;-0.0} %";
        labelGuide.Text = !has ? L.Loc(en: "Read a profile in the main window.", ja: "メイン画面でプロファイルを読み込んでください。")
            : busy ? L.Loc(en: $"Searching for candidates for {target.Name}.", ja: $"{target.Name} の候補を検索しています。")
            : editing ? L.Loc(en: "Specify the elements in the periodic table and press OK.", ja: "周期表で元素を指定して、OK を押してください。")
            : message != "" ? message
            : Picking ? L.Loc(en: "Ctrl+click (or double-click) peaks of the profile to add them. Press Esc to finish.", ja: "プロファイルのピークを Ctrl+クリック (またはダブルクリック) で追加します。Esc で終了します。")
            : replacing ? L.Loc(en: "Your manual selection will be replaced with the automatic peaks.", ja: "現在の手動選択を、自動検出の結果に置き換えます。")
            : added != "" ? L.Loc(en: $"{added} was added to the crystal list.", ja: $"{added} を結晶リストに追加しました。")
            : !shown ? L.Loc(en: "This profile is not shown. Check it in the profile list.", ja: "このプロファイルは表示されていません。プロファイルリストでチェックしてください。")
            : s.Manual && s.Hand.Count == 0 ? L.Loc(en: "Press 'Pick on profile', or select 'Automatic'.", ja: "「プロファイル上で選ぶ」を押すか、「自動検出」を選んでください。")
            : stale ? L.Loc(en: "The conditions have changed. Press 'Search' again.", ja: "条件が変わりました。もう一度「検索」を押してください。")
            : selected != null && !buttonAdd.Enabled ? L.Loc(en: $"{selected.Name} is already in the crystal list.", ja: $"{selected.Name} は、結晶リストに追加済みです。")
            : selected != null ? L.Loc(en: $"The diffraction lines of {selected.Name}{(scaled == "" ? "" : $" (lattice scaled by {scaled})")} are shown. Press 'Add to crystal list' to keep it.", ja: $"{selected.Name} の回折線を{(scaled == "" ? "" : $"、格子を {scaled} 伸縮して")}表示しています。残すには「結晶リストに追加」を押してください。")
            : zero ? (r.Passed == 0 ? L.Loc(en: "No crystal satisfies the specified elements. Please review them.", ja: "元素の指定に合う結晶がありません。指定を見直してください。")
                : m > 1 ? L.Loc(en: "No candidate matches two or more peaks.", ja: "2 本以上のピークが一致する候補はありません。") : L.Loc(en: "No candidate matches the peak.", ja: "ピークが一致する候補はありません。"))
            : r != null ? L.Loc(en: "Select a candidate to show its diffraction lines on the profile. ▸ opens the entries of the phase.", ja: "候補を選ぶと、プロファイルに回折線を表示します。▸ を押すと、その相の登録を開きます。")
            : s.Manual ? L.Loc(en: "Press 'Search' to find candidates by the positions of the selected peaks.", ja: "「検索」を押すと、選んだピークの位置から候補を検索します。")
            : L.Loc(en: "Press 'Search' to detect the peaks and find candidates by their positions.", ja: "「検索」を押すと、ピークを検出し、その位置から候補を検索します。");
        skipEvent = false;
        tableLayoutPanelRoot.ResumeLayout();
        ResumeLayout();
    }
    #endregion
}
