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

    /// <summary>グラフでピークを拾っている最中か</summary>
    [Browsable(false)]
    public bool Picking { get; private set; }

    #region プロファイルごとの状態
    private class FindResult
    {
        public string Signature;
        public FindRequest Request;
        public List<FindCandidate> Rows;
        public int Passed;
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
    private (double D, double I)[] previewLines = [];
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
        buttonClearManual.Text = "Clear";
        buttonCopy.Text = "Copy from automatic";
        buttonReplace.Text = "Replace";
        buttonReplaceCancel.Text = "Cancel";
        buttonElements.Text = "Elements...";
        buttonFind.Text = "Search";
        buttonStop.Text = "Stop";
        labelTolerance.Text = "d tolerance";
        labelStretch.Text = "Lattice scaling";
        labelSensitivity.Text = "Sensitivity";
        comboBoxTolerance.Items[1] = "0.5 % (default)";
        comboBoxStretch.Items[0] = "0 % (default)";
        (comboBoxSensitivity.Items[0], comboBoxSensitivity.Items[1], comboBoxSensitivity.Items[2]) = ("Low", "Default", "High");
        (ColumnName.HeaderText, ColumnMatched.HeaderText, ColumnDeviation.HeaderText, ColumnStretch.HeaderText) = ("Crystal", "Matched", "d error", "Scaling");
        ColumnMatched.ToolTipText = "Number of peaks with matching positions / number of peaks used in the search";
        ColumnDeviation.ToolTipText = "Root mean square of the relative differences in d of the matched peaks";
        ColumnStretch.ToolTipText = "Scaling of the lattice of the candidate to fit the observation";
        buttonAdd.Text = "&Add to crystal list";
        toolTip.SetToolTip(buttonPick, "Pick peaks of the profile. Ctrl+click (or double-click) to add, click to select, Ctrl+right-click to delete.\r\nThe position snaps to the nearby top (not while Alt is pressed). Press Esc to finish.");
        toolTip.SetToolTip(buttonCopy, "Copies the automatically detected peaks to the manual selection, so that you can edit them before searching.\r\nThe automatic peaks are kept as they are.");
        toolTip.SetToolTip(buttonElements, "In the periodic table, select the elements that must be included (blue) and excluded (red).\r\nFor \"only Si and O\", make all red and set Si and O back to yellow.");
        toolTip.SetToolTip(comboBoxTolerance, "An observed d and a d in the database \"match\" when their relative difference is smaller than this.");
        toolTip.SetToolTip(comboBoxStretch, "For samples with a contracted or expanded lattice (high pressure, high temperature, etc.), all the d values of a candidate are scaled by the same ratio.\r\nA larger range also increases accidental matches.");
        toolTip.SetToolTip(comboBoxSensitivity, "A higher sensitivity detects weaker peaks (and more of them).");
        toolTip.SetToolTip(buttonAdd, "Adds the selected candidate to the crystal list of the main window. The list is not changed until you press this.");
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
        => $"{d.SourceProfile.Pt.Count} {d.DoesTwoThetaOffset} {d.TwoThetaOffsetCoeff0} {d.TwoThetaOffsetCoeff1} {d.TwoThetaOffsetCoeff2} {d.IsShiftX} {d.ShiftX} {d.DoesSmoothing} {d.SazitkyGorayM} {d.SazitkyGorayN} {d.DoesRemoveKalpha2} {d.DoesBandpassFilter} {d.DoesHighPath} {d.DoesLowPath} {d.HighPathLimit} {d.LowPathLimit} {d.SubtractBackground} {d.BgMode} {d.BackgroundReferrenceScale} {d.DoesMaskAndInterpolate} {string.Join(",", d.maskingRanges?.Select(r => $"{r.Minimum}-{r.Maximum}") ?? [])}";

    /// <summary>拾っている間のグラフのクリック。処理したら true (メイン画面の普段の操作をしない)</summary>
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

    /// <summary>グラフの上の旗 (使うピーク)・仮表示の線・案内の 1 行</summary>
    internal void DrawOverlay(Graphics g, Size size, int bottom)
    {
        if (!Visible || target == null || !formMain.IsProfileShown(target)) return;
        var axis = formMain.HorizontalAxisProperty;
        using var font = new Font("Segoe UI", 8.5F);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        // 仮表示: 下の帯に、破線と白抜きの菱形
        if (selected != null)
        {
            using var pen = new Pen(Color.DarkOrange, 1.5F);
            using var dash = new Pen(Color.DarkOrange, 1.5F) { DashStyle = DashStyle.Dash };
            foreach (var (d, intensity) in previewLines)
            {
                var x = HorizontalAxisConverter.ConvertFromD(d * selected.Scale, axis);
                if (!double.IsFinite(x) || x <= formMain.LowerX || x >= formMain.UpperX) continue;
                var px = formMain.ConvToPicBoxCoord(x, 0).X;
                float y = bottom - 24 - (float)(formMain.WaveColor == WaveColor.Monochrome ? 60 * Math.Sqrt(intensity) : 20); // 白色では強度が当てにならないので、高さを揃える
                g.DrawLine(dash, px, bottom, px, y + 4);
                PointF[] diamond = [new(px, y - 4), new(px + 4, y), new(px, y + 4), new(px - 4, y)];
                g.FillPolygon(Brushes.White, diamond);
                g.DrawPolygon(pen, diamond);
            }
            g.DrawString(L.Loc(en: $"Candidate: {selected.Name}", ja: $"候補: {selected.Name}"), font, Brushes.DarkOrange, 48, bottom - 104);
        }

        // 旗
        var pt = target.Profile.Pt;
        var offset = formMain.ProfileOffset(target);
        var manual = State.Manual;
        var peaks = Peaks;
        float lastX = -99;
        int up = 0;
        foreach (var (d, i) in peaks.Select((d, i) => (d, i)).OrderBy(t => HorizontalAxisConverter.ConvertFromD(t.d, axis)))
        {
            var x = HorizontalAxisConverter.ConvertFromD(d, axis);
            if (!double.IsFinite(x) || x <= formMain.LowerX || x >= formMain.UpperX || pt.Count == 0) continue;
            int k = pt.FindIndex(p => p.X >= x); // 横軸は昇順
            var y = k < 0 ? pt[^1].Y : k == 0 ? pt[0].Y : pt[k - 1].Y + (pt[k].Y - pt[k - 1].Y) * (x - pt[k - 1].X) / (pt[k].X - pt[k - 1].X);
            var p = formMain.ConvToPicBoxCoord(x, y + offset);
            up = p.X - lastX < 18 ? (up + 1) % 3 : 0;
            lastX = p.X;
            float cy = Math.Max(Picking ? 36 : 12, Math.Min(p.Y, bottom) - 16 - 18 * up);
            var rect = new RectangleF(p.X - 8, cy - 8, 16, 16);
            using var pen = new Pen(Color.Firebrick, manual && i == State.HandSelected ? 2.5F : 1F);
            if (manual)
            {
                g.FillRectangle(Brushes.White, rect);
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
            }
            else
            {
                g.FillEllipse(Brushes.White, rect);
                g.DrawEllipse(pen, rect);
            }
            g.DrawString($"{i + 1}", font, Brushes.Firebrick, p.X + 0.5F, cy + 0.5F, center);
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
    private PointD[] LinearPoints()
        => [.. target.Profile.Pt.Select(p => new PointD(p.X, formMain.IsLogIntensity ? Math.Pow(10, p.Y) : p.Y)).Where(p => double.IsFinite(p.X) && double.IsFinite(p.Y))];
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
            return inc.Length == 0 ? only : only + L.Loc(en: $" (with {join(inc)})", ja: $" ({join(inc)} を含む)");
        }
        var t = new List<string>();
        if (inc.Length > 0) t.Add(L.Loc(en: $"With {join(inc)}", ja: $"{join(inc)} を含む"));
        if (exc.Length > 0) t.Add(exc.Length <= 6 ? L.Loc(en: $"Without {join(exc)}", ja: $"{join(exc)} を含まない") : L.Loc(en: $"Without {join(exc.Take(3))}, … ({exc.Length} elements)", ja: $"{join(exc.Take(3))} など {exc.Length} 元素を含まない"));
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
        if (sender == comboBoxSensitivity && State != null)
            (State.Auto, State.AutoResult) = (null, null);
        replacing = false;
        conditionChanged();
    }
    #endregion

    #region 検索
    private string Signature() => string.Join(" ", Peaks.Select(d => d.ToString("R"))) + $"|{Tolerance}|{Stretch}|{string.Join(",", Required)}|{string.Join(",", Excluded)}";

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
                message = L.Loc(en: "No peak was found. Raise the sensitivity, or use [Manual].", ja: "ピークが見つかりません。[検出感度] を上げるか、[手動選択] で選んでください。");
                return;
            }
            var request = new FindRequest(Peaks, Tolerance, Stretch, Required, Excluded);
            string signature = Signature();
            if (finder == null)
            {
                var prepared = await PrepareFinder(cts.Token);
                if (cts.IsCancellationRequested) return;
                finder ??= prepared;
                UpdateView();
            }
            var progress = new Progress<double>(v => { if (searching == cts) { progressBar.Style = ProgressBarStyle.Continuous; progressBar.Value = Math.Clamp((int)(v * 100), 0, 100); } });
            var (rows, passed) = await Task.Run(() => finder.Find(request, 200, progress, cts.Token));
            if (cts.IsCancellationRequested) return;
            var result = new FindResult { Signature = signature, Request = request, Rows = rows, Passed = passed };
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
    private void dataGridViewResult_SelectionChanged(object sender, EventArgs e)
    {
        if (skipEvent) return;
        added = "";
        Select(dataGridViewResult.SelectedRows.Count == 1 ? dataGridViewResult.SelectedRows[0].Tag as FindCandidate : null);
        UpdateView(false);
    }

    private async void Select(FindCandidate c, bool draw = true)
    {
        selected = c;
        previewLines = [];
        var version = ++previewVersion;
        if (c == null)
        {
            if (draw) formMain.Draw();
            return;
        }
        var c2 = finder.Get(c.Index);
        previewLines = [.. c2.d.Select(d => ((double)d, 0.2))]; // 先に登録の 16 本を出し、計算できたら強度つきの線に替える
        if (draw) formMain.Draw();
        double dMin = Peaks.DefaultIfEmpty(0.1).Min() * 0.9 / c.Scale, wave = formMain.WaveLength;
        var (source, color) = (formMain.WaveSource, formMain.WaveColor);
        try
        {
            var lines = await Task.Run(() =>
            {
                var cry = Crystal2.GetCrystal(c2);
                cry.SetPlanes(1000, dMin, true, true, false, true, HorizontalAxis.d, 1e-4, wave);
                cry.SetPeakIntensity(source, color, wave, null);
                return cry.Plane.Where(p => p.Intensity > 0.005).Select(p => (p.d, p.Intensity)).ToArray();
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
        => c != null && Result is { } r && r.Signature == Signature() && r.Rows.Contains(c) && searching == null && periodicTable is not { Visible: true }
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
        bool zero = valid && r.Rows.Count == 0;
        if (selected != null && (!valid || !r.Rows.Contains(selected)))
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
        labelReplace.Text = replacing ? L.Loc(en: $"Replace your {count(s.Hand.Count)} with the {s.Auto.Length} automatic ones?", ja: $"いまの {s.Hand.Count} 本を、自動検出の {s.Auto.Length} 本に置き換えますか?") : "";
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
        if (comboBoxTolerance.SelectedIndex != 1) differ.Add(L.Loc(en: $"d tolerance {comboBoxTolerance.Text}", ja: $"許容誤差 {comboBoxTolerance.Text}"));
        if (comboBoxStretch.SelectedIndex != 0) differ.Add(L.Loc(en: $"scaling {comboBoxStretch.Text}", ja: $"伸縮 {comboBoxStretch.Text}"));
        if (comboBoxSensitivity.SelectedIndex != 1) differ.Add(L.Loc(en: $"sensitivity {comboBoxSensitivity.Text}", ja: $"感度 {comboBoxSensitivity.Text}"));
        labelDetails.Text = differ.Count == 0 ? L.Loc(en: "default", ja: "標準") : string.Join(L.Loc(en: ", ", ja: "、"), differ);

        int n = r?.Rows.Count ?? 0, m = r?.Request.D.Length ?? 0;
        labelResult.Text = !has ? "" : busy ? (finder == null ? L.Loc(en: "Preparing the database", ja: "データベースを準備中") : L.Loc(en: "Searching", ja: "検索中")) : r == null ? ""
            : stale ? L.Loc(en: "The conditions have changed", ja: "条件が変わりました")
            : n == 0 ? L.Loc(en: $"No candidates, {count(m)}", ja: $"候補なし、ピーク {m} 本")
            : n >= 200 ? L.Loc(en: $"Top {n} candidates, {count(m)}", ja: $"候補 {n} 件 (上位のみ)、ピーク {m} 本")
            : L.Loc(en: n == 1 ? $"1 candidate, {count(m)}" : $"{n} candidates, {count(m)}", ja: $"候補 {n} 件、ピーク {m} 本");
        progressBar.Visible = busy;
        if (rows)
        {
            dataGridViewResult.Rows.Clear();
            if (valid)
                foreach (var c in r.Rows)
                {
                    var row = dataGridViewResult.Rows[dataGridViewResult.Rows.Add(c.Name, $"{c.Matched} / {c.Used}", $"{c.Deviation * 100:f2} %", $"{(c.Scale - 1) * 100:+0.0;-0.0;0.0} %")];
                    row.Cells[0].ToolTipText = c.Members > 1 ? $"{c.Name}\n" + L.Loc(en: $"{c.Members} similar entries are grouped", ja: $"似た登録 {c.Members} 件を 1 行にまとめています") : c.Name;
                    row.Tag = c;
                }
            dataGridViewResult.ClearSelection();
            foreach (DataGridViewRow row in dataGridViewResult.Rows) // 作り直しても、選んでいた行は選んだままにする
                if (selected != null && row.Tag == selected) row.Selected = true;
        }
        ColumnStretch.Visible = r != null && r.Request.Stretch > 0;

        bool canRetry = zero && r.Passed > 0 && r.Request.D.Length >= 3 && Stretch == 0, back = valid && Stretch > 0;
        tableLayoutPanelRetry.Visible = canRetry || back;
        buttonRetry.Text = back ? L.Loc(en: "Search without scaling", ja: "伸縮なしで再検索") : L.Loc(en: "Search with ±5 % scaling", ja: "格子の伸縮 ±5 % で再検索");
        labelRetry.Text = back ? L.Loc(en: "All the d values are scaled by the same ratio. Accidental matches have also increased.", ja: "すべての d 値を同じ割合で伸縮しています。偶然合う候補も増えています。")
            : L.Loc(en: "All the d values are scaled by the same ratio. Accidental matches also increase.", ja: "すべての d 値を同じ割合で伸縮します。偶然合う候補も増えます。");
        labelPreview.Text = added != "" ? L.Loc(en: $"Added: {added}", ja: $"追加済み: {added}") : selected != null ? L.Loc(en: $"Selected: {selected.Name}", ja: $"選択中: {selected.Name}") : L.Loc(en: "None selected", ja: "未選択");
        buttonAdd.Enabled = CanAdd(selected);

        SetNext(buttonPick, has && s.Manual && s.Hand.Count == 0 && !busy);
        SetNext(buttonFind, buttonFind.Enabled && (r == null || stale));
        SetNext(buttonRetry, canRetry);
        SetNext(buttonAdd, buttonAdd.Enabled);

        var scaled = selected == null || selected.Scale == 1 ? "" : $"{(selected.Scale - 1) * 100:+0.0;-0.0} %";
        labelGuide.Text = !has ? L.Loc(en: "Load a profile in the main window.", ja: "メイン画面でプロファイルを読み込んでください。")
            : busy ? L.Loc(en: $"Searching for candidates for {target.Name}.", ja: $"{target.Name} の候補を検索しています。")
            : editing ? L.Loc(en: "Specify the elements in the periodic table and press OK.", ja: "周期表で元素を指定して、OK を押してください。")
            : message != "" ? message
            : Picking ? L.Loc(en: "Ctrl+click (or double-click) peaks of the profile to add them. Press Esc to finish.", ja: "プロファイルのピークを Ctrl+クリック (またはダブルクリック) で追加します。Esc で終了します。")
            : replacing ? L.Loc(en: "Your manual selection will be replaced with the automatic peaks.", ja: "いまの手動選択を、自動検出の結果に置き換えます。")
            : added != "" ? L.Loc(en: $"{added} was added to the crystal list.", ja: $"{added} を結晶リストに追加しました。")
            : !shown ? L.Loc(en: "This profile is not shown. Check it in the profile list.", ja: "このプロファイルは表示されていません。プロファイルリストでチェックしてください。")
            : s.Manual && s.Hand.Count == 0 ? L.Loc(en: "Press [Pick on profile], or select [Automatic].", ja: "[プロファイル上で選ぶ] を押すか、[自動検出] を選んでください。")
            : stale ? L.Loc(en: "The conditions have changed. Press [Search] again.", ja: "条件が変わりました。もう一度 [検索] を押してください。")
            : selected != null && !buttonAdd.Enabled ? L.Loc(en: $"{selected.Name} is already in the crystal list.", ja: $"{selected.Name} は、結晶リストに追加済みです。")
            : selected != null ? L.Loc(en: $"The diffraction lines of {selected.Name}{(scaled == "" ? "" : $" (lattice scaled by {scaled})")} are shown. Press [Add to crystal list] to keep it.", ja: $"{selected.Name} の回折線を{(scaled == "" ? "" : $"、格子を {scaled} 伸縮して")}表示しています。残すには [結晶リストに追加] を押します。")
            : zero ? (r.Passed == 0 ? L.Loc(en: "No crystal satisfies the elements. Review the elements.", ja: "元素の指定に合う結晶がありません。指定を見直してください。")
                : m > 1 ? L.Loc(en: "No candidate matches two or more peaks.", ja: "2 本以上のピークが一致する候補はありません。") : L.Loc(en: "No candidate matches the peak.", ja: "ピークが一致する候補はありません。"))
            : r != null ? L.Loc(en: "Select a candidate to show its diffraction lines on the profile.", ja: "候補を選ぶと、プロファイルに回折線を表示します。")
            : s.Manual ? L.Loc(en: "Press [Search] to find candidates by the positions of the selected peaks.", ja: "[検索] を押すと、選んだピークの位置から候補を検索します。")
            : L.Loc(en: "Press [Search] to detect the peaks and find candidates by their positions.", ja: "[検索] を押すと、ピークを検出し、その位置から候補を検索します。");
        skipEvent = false;
        tableLayoutPanelRoot.ResumeLayout();
        ResumeLayout();
    }
    #endregion
}
