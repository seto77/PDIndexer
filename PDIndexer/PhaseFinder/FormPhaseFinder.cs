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
using T = PDIndexer.PhaseFinderText;

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): 「結晶相検索」。自動検出した (または手動で選んだ) ピークの位置から、データベースの結晶を検索する。
/// 文言は PhaseFinderText (11 言語)。Designer の文は、デザイナーで見るための日本語で、起動時に SetTexts で入れ直す</summary>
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
        /// <summary>検索の条件 (D は、既知の相のピークを除いた残り)</summary>
        public FindRequest Request;
        /// <summary>チェックした結晶で説明できるので、検索に使わなかったピークの d (nm)</summary>
        public double[] Explained = [];
        public List<FindPhase> Phases;
        public int Passed, Total;
        /// <summary>検索器。候補の番号は、この検索器のもの (データベースを読み直すと、検索器は作り直される)</summary>
        public PhaseSearcher Finder;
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
        /// <summary>自動で検出した d (強い順)。Auto より多い (既知の相のピークを除いた後の補充に使う)</summary>
        public double[] Pool;
        /// <summary>一度は検索したか (その後は、条件を変えるたびに自動で検索し直す)</summary>
        public bool Searched;
        /// <summary>自分で選んだ d (nm)</summary>
        public List<double> Hand = [];
        public int HandSelected = -1;
        public FindResult AutoResult, HandResult;
        /// <summary>測定の条件と、プロファイルの処理の設定 (変わったら検出し直す)</summary>
        public HorizontalAxisProperty Source;
        public string Process;
        public int Sensitivity = -1;
        /// <summary>処理などが変わって、結果を捨てた回数</summary>
        public int Version;
        /// <summary>止めた検索 (RequestKey)。同じ条件では、自動では検索しない</summary>
        public string AutoStopped, HandStopped;
        /// <summary>測定した点 (SourceProfile の順) が、横軸 Axis のどこに出るか (拾った点を、処理や較正が変わったときに移すため)</summary>
        public double[] ShownX;
        public HorizontalAxisProperty Axis;
    }

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<DiffractionProfile2, ProfileState> states = [];
    private DiffractionProfile2 target;
    private ProfileState State => target == null ? null : states.GetOrCreateValue(target);
    private double[] Peaks => State == null ? [] : State.Manual ? [.. State.Hand] : State.Auto ?? [];
    /// <summary>自動検出のうち、検索に使ったピーク (いまの条件での結果が無ければ、検出したもの)</summary>
    private double[] AutoUsed => State?.AutoResult is { } r && r.Signature == SignatureOf(State.Auto ?? []) ? r.Request.D : State?.Auto ?? [];
    private FindResult Result => State == null ? null : State.Manual ? State.HandResult : State.AutoResult;
    #endregion

    private PhaseSearcher finder;
    private FormPeriodicTable periodicTable;
    private CancellationTokenSource searching;
    private bool skipEvent, replacing, detailsOpen, syncing;
    /// <summary>いま走っている検索が、自動の検索し直しか (画面の操作を止めず、前の結果も出したままにする)</summary>
    private bool updating;
    /// <summary>自動の検索し直しが、続けて 1 秒を超えた回数 (2 回で、自動では検索しなくなる。「検索」を押せば戻る)</summary>
    private int slow;
    /// <summary>自動の検索し直しを予約した (または走らせた) 条件</summary>
    private string scheduled;
    /// <summary>「チェックした結晶のピークを除く」を、自分で切り替えたか</summary>
    private bool knownTouched;
    private int knownShown = -1, knownCount = -1;
    private readonly Dictionary<(byte[] Entry, double Scale), Crystal> addedCrystals = [];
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
        HelpPage = "9-phase-finder";
        SetTexts();
        skipEvent = true;
        comboBoxTolerance.SelectedIndex = 1;
        comboBoxStretch.SelectedIndex = 0;
        comboBoxSensitivity.SelectedIndex = 1;
        skipEvent = false;
    }

    /// <summary>変わらない文を入れる</summary>
    private void SetTexts()
    {
        Text = T.Title;
        groupBoxPeaks.Text = T.Peaks;
        radioButtonAuto.Text = T.Automatic;
        radioButtonManual.Text = T.Manual;
        buttonPick.Text = T.Pick;
        buttonFinishPick.Text = T.Done;
        buttonClearManual.Text = T.DeleteAll;
        buttonCopy.Text = T.CopyAuto;
        buttonReplace.Text = T.Replace;
        buttonReplaceCancel.Text = T.Cancel;
        buttonElements.Text = T.Elements;
        buttonFind.Text = T.Search;
        buttonStop.Text = T.Stop;
        labelTolerance.Text = T.Tolerance;
        labelStretch.Text = T.Scaling;
        labelSensitivity.Text = T.Sensitivity;
        comboBoxTolerance.Items[1] = T.TolerancePoint5;
        comboBoxStretch.Items[0] = T.Scaling0;
        (comboBoxSensitivity.Items[0], comboBoxSensitivity.Items[1], comboBoxSensitivity.Items[2]) = (T.Low, T.Medium, T.High);
        checkBoxVerify.Text = T.Verify;
        checkBoxLive.Text = T.Live;
        checkBoxCod.Text = T.Cod;
        linkLabelMore.Text = T.More;
        buttonAdd.Text = T.Add;
        (ColumnName.HeaderText, ColumnSpaceGroup.HeaderText, ColumnMatched.HeaderText, ColumnAgreement.HeaderText, ColumnDeviation.HeaderText, ColumnStretch.HeaderText) = (T.ColumnName, T.ColumnSpaceGroup, T.ColumnMatched, T.ColumnAgreement, T.ColumnDeviation, T.ColumnStretch);
        (ColumnMatched.ToolTipText, ColumnAgreement.ToolTipText, ColumnDeviation.ToolTipText, ColumnStretch.ToolTipText) = (T.MatchedTip, T.AgreementTip, T.DeviationTip, T.StretchTip);
        toolTip.SetToolTip(checkBoxKnown, T.KnownTip);
        toolTip.SetToolTip(buttonPick, T.PickTip);
        toolTip.SetToolTip(buttonCopy, T.CopyTip);
        toolTip.SetToolTip(buttonElements, T.ElementsTip);
        toolTip.SetToolTip(comboBoxTolerance, T.ToleranceTip);
        toolTip.SetToolTip(comboBoxStretch, T.ScalingTip);
        toolTip.SetToolTip(comboBoxSensitivity, T.SensitivityTip);
        toolTip.SetToolTip(checkBoxVerify, T.VerifyTip);
        toolTip.SetToolTip(checkBoxLive, T.LiveTip);
        toolTip.SetToolTip(checkBoxCod, T.CodTip);
        toolTip.SetToolTip(linkLabelMinor, T.MinorTip);
        toolTip.SetToolTip(buttonAdd, T.AddTip);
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
        else if (!formMain.toolStripButtonPhaseFinder.Checked) // 主画面を最小化しただけなら、検索や選択を続ける
        {
            Cancel();
            timerLive.Stop();
            scheduled = null;
            Picking = replacing = false;
            Select(null);
            if (periodicTable is { Visible: true }) periodicTable.Visible = false;
        }
        formMain.Draw();
    }

    private void FormPhaseFinder_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.FormOwnerClosing) return; // 主画面が閉じるときは主画面に任せる (終了を取り消したときに、この画面だけ隠れないように)
        e.Cancel = true;
        formMain.toolStripButtonPhaseFinder.Checked = false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && !comboBoxTolerance.DroppedDown && !comboBoxStretch.DroppedDown && !comboBoxSensitivity.DroppedDown) // 開いた一覧を閉じる Esc は、一覧に任せる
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
        else if (searching != null) StopSearch();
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
            if (s.Process != process || s.Source != target.SrcProperty)
            {
                var shownX = target.ConvertSourceX([.. target.SourceProfile.Pt.Select(p => p.X)]);
                if (s.Process != null)
                {
                    Cancel();
                    Select(null, false);
                    replacing = false;
                    added = message = "";
                    s.Auto = null;
                    s.AutoResult = s.HandResult = null;
                    s.Version++;
                    if (s.ShownX?.Length == shownX.Length) // 補正・シフト・波長などが変わっても、拾った点は、測定した点に付いていく
                        for (int i = 0; i < s.Hand.Count; i++) s.Hand[i] = Follow(s.Hand[i], s.ShownX, s.Axis, shownX, target.DstProperty);
                    changed = true;
                }
                (s.ShownX, s.Axis) = (shownX, target.DstProperty);
            }
            (s.Source, s.Process) = (target.SrcProperty, process);
            if (s.Auto != null && s.Sensitivity != comboBoxSensitivity.SelectedIndex)
            {// 検出感度は全プロファイル共通なので、ほかのプロファイルを見ている間に変えたら、検出し直す
                Cancel();
                (s.Auto, s.AutoResult) = (null, null);
                changed = true;
            }
            if (knownShown != KnownState() || knownCount != CheckedCrystals.Length) changed = true; // 結晶リストのチェックや格子が変わった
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
    /// <summary>前の横軸の d (nm) の点を、同じ測定の位置の、新しい横軸での d にする</summary>
    private static double Follow(double d, double[] before, HorizontalAxisProperty axisBefore, double[] after, HorizontalAxisProperty axisAfter)
    {
        var x = HorizontalAxisConverter.ConvertFromD(d, axisBefore);
        for (int i = 1; i < before.Length; i++)
        {
            double a = before[i - 1], b = before[i];
            if (a == b || !((a - x) * (b - x) <= 0)) continue;
            var moved = HorizontalAxisConverter.ConvertToD(after[i - 1] + (x - a) / (b - a) * (after[i] - after[i - 1]), axisAfter);
            return double.IsFinite(moved) && moved > 0 && Math.Abs(moved / d - 1) > 1e-5 ? moved : d; // 横軸を替えただけなら、補間の誤差を溜めない
        }
        return d;
    }

    private bool shown;
    private string AxisText => target == null ? "" : formMain.AxisCaption;

    /// <summary>ピークの位置や強度を変える処理の設定を 1 つの文字列にする。横軸のシフト・マスク・Kα2 の除去・背景は表示の軸で行われるので、表示の軸も含める</summary>
    private static string ProcessKey(DiffractionProfile2 d)
        => d.DstProperty is var x ? $"{x.AxisMode} {x.WaveSource} {x.WaveColor} {x.WaveLength} {x.TwoThetaUnit} {x.DspacingUnit} {x.EnergyUnit} {x.WaveNumberUnit} {x.TofTimeUnit} {x.EnergyTakeoffAngle} {x.TofAngle} {x.TofLength} {d.SourceProfile.Pt.Count} {d.DoesTwoThetaOffset} {d.TwoThetaOffsetCoeff0} {d.TwoThetaOffsetCoeff1} {d.TwoThetaOffsetCoeff2} {d.IsShiftX} {d.ShiftX} {d.DoesSmoothing} {d.SazitkyGorayM} {d.SazitkyGorayN} {d.DoesRemoveKalpha2} {d.DoesBandpassFilter} {d.DoesHighPath} {d.DoesLowPath} {d.HighPathLimit} {d.LowPathLimit} {d.SubtractBackground} {d.BgMode} {d.BackgroundReferrenceScale} {d.DoesMaskAndInterpolate} {string.Join(",", d.maskingRanges?.Select(r => $"{r.Minimum}-{r.Maximum}") ?? [])} {(d.SubtractBackground ? $"{d.DoesNormarizeIntensity} {d.NormarizeAsAverage} {d.NormarizeRangeStart} {d.NormarizeRangeEnd} {d.NormarizeIntensity} {d.IsCPS} {d.ExposureTime}" : "")} {d.InterpolationOrder} {d.InterpolationPoints} {d.BgPointsNumber} {string.Join(",", d.BgPoints?.Select(p => $"{p.X:R}:{p.Y:R}") ?? [])} {(d.SubtractBackground && d.BgMode == BackgroundMode.ReferrenceProfile && d.BackgroundReferrenceProfile is { } r ? $"{r.Pt.Count} {r.Pt.Sum(p => p.Y):R}" : "")}" : "";

    /// <summary>選んでいる間の、プロファイルのクリック。処理したら true (メイン画面の普段の操作をしない)</summary>
    internal bool GraphMouseDown(MouseEventArgs e, PointD pt)
    {
        if (!Picking || State is not { } s || target.Mode != DiffractionProfileMode.Concentric) return false;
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
        if (!LiveReady) Select(null, false);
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
            var caption = T.Candidate(selectedText);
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
                foreach (var (text, brush) in new[] { (T.Found, Brushes.DarkOrange), (T.Undecided, Brushes.Gray), (T.Missing, Brushes.Red) })
                {
                    write(text, brush, cx);
                    cx += g.MeasureString(text, font).Width + 8;
                }
            }
        }

        // 検索に用いるピーク: 曲線の少し上に、塗りつぶした円 (手動選択で選んでいるものは、外側に輪を付ける)。チェックした結晶で説明できるので除いたものは、白抜き
        var pt = target.Profile.Pt;
        var offset = formMain.ProfileOffset(target);
        var result = Result is { } res && (res.Signature == Signature() || Waiting) ? res : null;
        bool near(double p, double q) => Math.Abs(p / q - 1) < 1e-9;
        var marks = State.Manual || result == null ? Peaks : [.. result.Request.D, .. result.Explained.Where(e => State.Auto?.Any(a => near(a, e)) == true)]; // 自動検出では、検索に使ったもの (白抜きは、元の検出にあったものだけ)
        foreach (var (d, i) in marks.Select((d, i) => (d, i)))
        {
            var x = HorizontalAxisConverter.ConvertFromD(d, axis);
            if (!double.IsFinite(x) || x <= formMain.LowerX || x >= formMain.UpperX || pt.Count == 0) continue;
            int k = pt.FindIndex(p => p.X >= x); // 横軸は昇順
            var y = k < 0 ? pt[^1].Y : k == 0 ? pt[0].Y : pt[k - 1].Y + (pt[k].Y - pt[k - 1].Y) * (x - pt[k - 1].X) / (pt[k].X - pt[k - 1].X);
            var p = formMain.ConvToPicBoxCoord(x, y + offset);
            float cy = Math.Max(Picking ? BannerHeight + 8 : 8, Math.Min(p.Y, bottom) - 10);
            if (result != null && result.Explained.Any(e => near(e, d)))
            {
                using var hollow = new Pen(Color.Firebrick, 1.5F);
                g.FillEllipse(Brushes.White, p.X - 4, cy - 4, 8, 8);
                g.DrawEllipse(hollow, p.X - 4, cy - 4, 8, 8);
            }
            else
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
            g.DrawString(T.Banner(target.Name), font, SystemBrushes.InfoText, 6, 3);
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
        State.Hand = [.. AutoUsed];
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
        if (!LiveReady) Select(null, false);
        added = message = "";
        UpdateView();
        formMain.Draw();
    }

    /// <summary>最後の 111 元素の状態から作る要約</summary>
    private string ElementSummary()
    {
        byte[] inc = Required, exc = Excluded;
        string join(IEnumerable<byte> z) => T.Join(z.Select(n => AtomStatic.AtomicName(n)));
        if (inc.Length == 0 && exc.Length == 0) return T.AnyElement;
        if (exc.Length > 55)
        {
            var allowed = Enumerable.Range(1, 111).Select(z => (byte)z).Where(z => !exc.Contains(z)).ToArray();
            if (allowed.Length == 0) return T.NoElement;
            var only = allowed.Length <= 6 ? T.Only(join(allowed)) : T.OnlyCount(allowed.Length);
            return inc.Length == 0 ? only : only + T.Including(join(inc));
        }
        var t = new List<string>();
        if (inc.Length > 0) t.Add(T.Include(join(inc)));
        if (exc.Length > 0) t.Add(exc.Length <= 6 ? T.Exclude(join(exc)) : T.ExcludeMany(join(exc.Take(3)), exc.Length));
        return string.Join(T.Semicolon, t);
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
        if (sender == checkBoxKnown) knownTouched = true;
        if (sender == checkBoxLive) slow = 0;
        if (sender == comboBoxSensitivity && State != null)
        {
            Cancel();
            (State.Auto, State.AutoResult) = (null, null);
        }
        replacing = false;
        conditionChanged();
    }
    #endregion

    #region 検索
    private string Signature() => SignatureOf(Peaks);
    private string SignatureOf(double[] peaks) => string.Join(" ", peaks.Select(d => d.ToString("R"))) + Conditions();
    /// <summary>自動の検索し直しの 1 回分を見分ける鍵 (自動検出のピークは、検索の途中で決まるので含めない)</summary>
    private string RequestKey() => State is not { } s ? "" : $"{System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(s)} {s.Version} {(s.Manual ? string.Join(" ", s.Hand.Select(d => d.ToString("R"))) : $"auto {comboBoxSensitivity.SelectedIndex}")}{Conditions()}";
    private string Conditions() => $"|{Tolerance}|{Stretch}|{string.Join(",", Required)}|{string.Join(",", Excluded)}|{checkBoxVerify.Checked}|{checkBoxCod.Checked}|{KnownState()}";

    /// <summary>結晶リストでチェックした結晶 (原子があって、線の強度を計算できるもの)</summary>
    private Crystal[] CheckedCrystals => [.. formMain.dataSet.DataTableCrystal.CheckedItems.Where(c => c?.Atoms is { Length: > 0 })];

    /// <summary>構造の鍵 (線の位置と強度に効くもの)</summary>
    private static int KnownKey(Crystal c)
    {
        var h = new HashCode();
        h.Add(c.A); h.Add(c.B); h.Add(c.C); h.Add(c.Alpha); h.Add(c.Beta); h.Add(c.Gamma); h.Add(c.SymmetrySeriesNumber);
        foreach (var a in c.Atoms)
        {
            h.Add(a.AtomicNumber); h.Add(a.SubNumberXray); h.Add(a.X); h.Add(a.Y); h.Add(a.Z); h.Add(a.Occ);
            h.Add(a.Dsf.UseIso); h.Add(a.Dsf.Biso); h.Add(a.Dsf.B11); h.Add(a.Dsf.B22); h.Add(a.Dsf.B33); h.Add(a.Dsf.B12); h.Add(a.Dsf.B23); h.Add(a.Dsf.B31);
        }
        return h.ToHashCode();
    }

    /// <summary>チェックした結晶の状態 (除かないときは 0、チェックした結晶が無ければ 1)</summary>
    private int KnownState() => !checkBoxKnown.Checked ? 0 : CheckedCrystals is { Length: > 0 } known ? known.Aggregate(17, (h, c) => HashCode.Combine(h, KnownKey(c), c.Name)) : 1;

    private readonly Dictionary<(int Key, double Wave, double MinD), (double D, double I)[]> knownLines = [];
    private readonly Dictionary<int, (ushort[] D, byte[] I)> knownCodes = [];

    private void Cancel()
    {
        searching?.Cancel();
        searching = null;
        updating = false;
    }

    private void buttonStop_Click(object sender, EventArgs e)
    {
        StopSearch();
        UpdateView();
    }

    private void StopSearch()
    {
        Cancel();
        timerLive.Stop();
        if (State is not { } s) return;
        if (s.Manual) s.HandStopped = RequestKey();
        else s.AutoStopped = RequestKey();
    }

    private void buttonRetry_Click(object sender, EventArgs e)
    {
        skipEvent = true;
        comboBoxStretch.SelectedIndex = Stretch > 0 ? 0 : 2;
        skipEvent = false;
        buttonFind_Click(sender, e);
    }

    #region 条件を変えるたびに自動で検索
    /// <summary>条件が変わったら、自動で検索し直すか (検索の用意ができていて、一度は検索した、または手動で選んだピークがある)</summary>
    private bool LiveReady => checkBoxLive.Checked && finder != null && (!checkBoxCod.Checked || finder.HasCod) && slow < 2 && Visible && !replacing && State is { } s && target.Mode == DiffractionProfileMode.Concentric && (s.Manual ? s.Hand.Count > 0 : s.Searched)
        && periodicTable is not { Visible: true };

    /// <summary>自動の検索し直しを待っているか (その間は、前の結果を出したままにする)</summary>
    private bool Waiting => LiveReady && (searching == null || updating) && (updating || timerLive.Enabled);

    private async void timerLive_Tick(object sender, EventArgs e)
    {
        timerLive.Stop();
        if (formMain.formSequentialAnalysis is { Running: true }) timerLive.Start(); // 連続分析の間は待つ
        else if (LiveReady && (searching == null || updating)) await Search(true);
        else scheduled = null;
    }
    #endregion

    private async void buttonFind_Click(object sender, EventArgs e)
    {
        if (searching != null && !updating) return;
        slow = 0;
        await Search(false);
    }

    /// <summary>走っている (または取り消した後の) 検索の計算</summary>
    private Task running;

    /// <summary>live は、条件が変わったので自動で検索し直すとき (画面の状態を変えず、前の結果も新しい結果が出るまで残す)</summary>
    private async Task Search(bool live)
    {
        if (State is not { } s || target.Mode != DiffractionProfileMode.Concentric) return;
        Cancel();
        timerLive.Stop();
        if (!live)
        {
            if (s.Manual) s.HandStopped = null;
            else s.AutoStopped = null;
            Picking = replacing = false;
            added = message = "";
            Select(null, false);
        }
        var cts = searching = new CancellationTokenSource();
        updating = live;
        bool manual = s.Manual;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        progressBar.Style = ProgressBarStyle.Marquee;
        if (!live)
        {
            UpdateView();
            formMain.Draw();
        }
        try
        {
            async Task<double[]> detect(int sensitivity)
            {// 強い順
                var (pt, axis, max, sigma) = (LinearPoints(), formMain.HorizontalAxisProperty, sensitivities[sensitivity].Max, sensitivities[sensitivity].Sigma);
                var found = await Task.Run(() => PeakDetector.Detect(pt, 3 * max, sigma));
                return [.. found.Select(x => HorizontalAxisConverter.ConvertToD(x, axis)).Where(d => double.IsFinite(d) && d > 0)];
            }
            var max = manual ? int.MaxValue : sensitivities[comboBoxSensitivity.SelectedIndex].Max;
            if (!manual && s.Auto == null)
            {
                var sensitivity = comboBoxSensitivity.SelectedIndex;
                var found = await detect(sensitivity);
                if (cts.IsCancellationRequested || sensitivity != comboBoxSensitivity.SelectedIndex) return;
                (s.Pool, s.Auto, s.Sensitivity) = (found, [.. found.Take(max).OrderByDescending(d => d)], sensitivity);
                formMain.Draw();
            }
            if (!manual) s.Searched = true;
            if (Peaks.Length == 0)
            {
                message = T.NoPeak;
                return;
            }
            if (finder == null || checkBoxCod.Checked && !finder.HasCod)
            {
                var prepared = await PrepareFinder(cts.Token);
                if (cts.IsCancellationRequested) return;
                finder = prepared;
                UpdateView();
            }
            while (running is { IsCompleted: false }) await Task.WhenAny(running); // 取り消した古い検索が終わるのを待つ
            if (cts.IsCancellationRequested) return;
            string signature = Signature(), request0 = RequestKey();
            Crystal[] known = checkBoxKnown.Checked ? CheckedCrystals : [];
            var keys = known.Select(c => PhaseSearcher.PhaseKey(c.Name, c.SymmetrySeriesNumber)).ToHashSet();
            known = [.. known.DistinctBy(KnownKey)]; // 同じ構造は 1 回だけ引く
            var basis = known.Length == 0 ? [] : s.Auto != null ? s.Pool : await detect(1);
            if (cts.IsCancellationRequested) return;
            var all = known.Length > 0 && !manual ? s.Pool : Peaks; // 既知の相のピークを除いたら、次に強いピークで補う
            var request = new FindRequest(all, Tolerance, Stretch, Required, Excluded, MonochromaticXray, SpacingRange(), checkBoxCod.Checked);
            var progress = new Progress<double>(v => { if (searching == cts && !live) { progressBar.Style = ProgressBarStyle.Continuous; progressBar.Value = Math.Clamp((int)(v * 100), 0, 100); } });
            var points = checkBoxVerify.Checked ? AnglePoints() : null; // プロファイルとの照合 (単色の X 線で、2θ で測定したプロファイルだけ)
            var source = target.SrcProperty.WaveSource;
            var wave = target.SrcProperty.WaveLength;
            var masks = MaskedAngles();
            var copies = known.Select(c => (Key: KnownKey(c), Copy: new Crystal(c))).ToArray(); // 計算は別のスレッドなので、写しを渡す
            var search = finder;
            var task = Task.Run(() =>
            {
                var v = points is { Length: > 50 } ? new ProfileVerifier(points, wave, request.D, request.Tolerance, masks) : null;
                if (v is { Usable: false }) v = null;
                double[] explained = [];
                if (copies.Length > 0)
                {
                    explained = v != null ? v.Subtract(copies.Select(c => get(knownLines, (c.Key, wave, v.MinD), () => PhaseSearcher.Lines(c.Copy, wave, source, v.MinD))).ToArray(), basis)
                        : PhaseSearcher.ExplainedByPosition(all, copies.Select(c => get(knownCodes, c.Key, () => c.Copy.GetPowderLines())).ToArray(), request);
                    var left = all.Where(d => !explained.Any(e => Math.Abs(e / d - 1) < 1e-9)).ToArray();
                    var kept = v?.Keep(left, max); // 自動検出では、残りの高さの大きいものから
                    request = request with { D = [.. (manual || v == null ? left.Take(max) : kept).OrderByDescending(d => d)] };
                }
                var (phases, passed, total, verified) = search.Find(request, v, progress, cts.Token);
                foreach (var p in phases) p.Minor |= keys.Contains(p.Key); // 既に分かっている相は、次の相の候補としては、普段は出さない
                return new FindResult { Signature = signature, Request = request, Explained = explained, Phases = phases, Passed = passed, Total = total, Finder = search, Verifier = verified ? v : null, Source = source };
            });
            running = task;
            var result = await task;
            if (cts.IsCancellationRequested || live && request0 != RequestKey()) return; // 途中で条件が変わった、自動の検索の結果は使わない
            if (live) slow = watch.ElapsedMilliseconds > 1000 ? slow + 1 : 0;
            var old = manual ? s.HandResult : s.AutoResult;
            if (live && old != null)
            {// 開いていた相と、選んでいた候補は、新しい結果でも保つ
                foreach (var p in result.Phases)
                    if (old.Expanded.Any(o => o.Key == p.Key)) result.Expanded.Add(p);
                result.ShowMinor = old.ShowMinor;
            }
            var phase = selected == null ? null : old?.Phases.FirstOrDefault(p => p.Members.Contains(selected));
            if (manual) s.HandResult = result; else s.AutoResult = result;
            if (phase != null && result.Phases.FirstOrDefault(p => p.Key == phase.Key) is { } same)
                Select((dataGridViewResult.SelectedRows.Count == 1 && dataGridViewResult.SelectedRows[0].Tag is ResultRow { Child: true } ? same.Members.FirstOrDefault(m => result.Finder.Data(m.Index) == old.Finder.Data(selected.Index)) : same.Members[0]), false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (searching == cts) message = ex.Message; }
        finally
        {
            if (searching == cts) // 取り消された古い検索は、いまの画面に触らない
            {
                searching = null;
                updating = false;
                UpdateView();
                formMain.Draw();
            }
        }

        static TValue get<TKey, TValue>(Dictionary<TKey, TValue> cache, TKey key, Func<TValue> make)
        {
            lock (cache)
            {
                if (cache.TryGetValue(key, out var v)) return v;
                if (cache.Count > 100) cache.Clear();
                return cache[key] = make();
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

    /// <summary>測定の範囲の d (nm)</summary>
    private (double Min, double Max)? SpacingRange()
    {
        var axis = formMain.HorizontalAxisProperty;
        var d = target.Profile.Pt.Select(p => HorizontalAxisConverter.ConvertToD(p.X, axis)).Where(v => double.IsFinite(v) && v > 0).ToArray();
        if (d.Length == 0) return null;
        // 2θ・波数・エネルギーが 0 以下の点があれば、d の大きい側は限りが無い (d や TOF の 0 は、d の小さい側の端)
        var open = axis.AxisMode is not (HorizontalAxis.d or HorizontalAxis.NeutronTOF) && target.Profile.Pt.Any(p => p.X <= 0);
        return (d.Min(), open ? double.PositiveInfinity : d.Max());
    }

    private double ToAngle(double x, HorizontalAxisProperty axis) => 2 * Math.Asin(target.SrcProperty.WaveLength / 2 / HorizontalAxisConverter.ConvertToD(x, axis)) * 180 / Math.PI;

    /// <summary>マスクした区間 (2θ、度)。補間した値が入っているので、線の有無を判定しない</summary>
    private (double Min, double Max)[] MaskedAngles()
    {
        if (!target.DoesMaskAndInterpolate) return [];
        var axis = formMain.HorizontalAxisProperty;
        double edge(double x)
        {
            var d = HorizontalAxisConverter.ConvertToD(x, axis);
            return d > target.SrcProperty.WaveLength / 2 && double.IsFinite(d) ? ToAngle(x, axis) : axis.AxisMode == HorizontalAxis.d || d > 0 && double.IsFinite(d) ? 180 : 0; // 測れない側の端
        }
        return [.. target.maskingRanges.Select(r => (A: edge(r.Minimum), B: edge(r.Maximum))).Select(r => (Math.Min(r.A, r.B), Math.Max(r.A, r.B)))];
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

    /// <summary>AMCSD (と、指定されていれば COD) を読み込み (まだなら)、検索の用意をする。データベースは「結晶パラメーター」の画面と共用する</summary>
    private async Task<PhaseSearcher> PrepareFinder(CancellationToken token)
    {
        var db = formMain.formCrystal.crystalDatabaseControl;
        bool hasAmcsd() => db.Table.Count > 0 && Enumerable.Range(0, db.Table.Count).Any(i => db.Table.GetDataType(i) == (byte)Crystal2.DataType.AMCSD);
        async Task loaded() { while (!db.Enabled) await Task.Delay(100, token); } // 読み込みの間は、使えない状態になっている。待つのをやめても、読み込みは続く
        await loaded();
        if (!hasAmcsd())
        {
            if (db.AMCSD_Checked) throw new InvalidOperationException(T.CannotLoad("AMCSD")); // 前の読み込みに失敗している
            db.AMCSD_Checked = true; // 読み込みが始まる
            await loaded();
            if (!hasAmcsd()) throw new InvalidOperationException(T.CannotLoad("AMCSD"));
        }
        byte[][] rows(Crystal2.DataType type) => [.. Enumerable.Range(0, db.Table.Count).Where(i => db.Table.GetDataType(i) == (byte)type).Select(i => (byte[])db.Table.Rows[i][0])];
        byte[][] cod = [];
        if (checkBoxCod.Checked)
        {
            if (!db.COD_Has_Read)
            {
                db.COD_Checked = false; // 前の読み込みが失敗していたときも、読み直す
                db.COD_Checked = true; // 読み込みが始まる (手元に無い・最新でないときは、尋ねずに取得する)
                await loaded();
            }
            if (db.COD_Has_Read) cod = rows(Crystal2.DataType.COD); // 途中までしか読めなかったものは使わない
            if (cod.Length == 0)
            {
                skipEvent = true;
                checkBoxCod.Checked = false;
                skipEvent = false;
                throw new InvalidOperationException(T.CannotLoad("COD"));
            }
        }
        var amcsd = rows(Crystal2.DataType.AMCSD);
        return await Task.Run(() => new PhaseSearcher([.. amcsd, .. cod], token, amcsd.Length), token);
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
        var c2 = r.Child ? Result.Finder.Get(c.Index) : null;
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
        return $"{author}{(authors.Length > 1 ? T.EtAl : "")}{(year.Success ? $" ({year.Groups[1].Value})" : "")}";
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
        selectedText = c == null ? "" : Result.Finder.Get(c.Index) is var entry && EntrySource(entry) is { Length: > 0 } source ? $"{c.Name}, {source}" : c.Name;
        (previewLines, previewClassified) = ([], false);
        var version = ++previewVersion;
        if (c == null)
        {
            if (draw) formMain.Draw();
            return;
        }
        var search = Result.Finder;
        var c2 = search.Get(c.Index);
        previewLines = [.. c2.GetStrongLines().Select(d => ((double)d, 0.2, LineState.Undecided))]; // 先に登録の強い 16 本を出し、計算できたら強度つきの線に替える
        if (draw) formMain.Draw();
        double dMin = Peaks.DefaultIfEmpty(0.1).Min() * 0.9 / c.Scale, wave = formMain.WaveLength;
        var (waveSource, color) = (formMain.WaveSource, formMain.WaveColor);
        try
        {
            if (Result is { Verifier: { } verifier } r && r.Signature == Signature())
            {// 照合した候補は、線ごとに「ある・判定できない・無い」を描き分ける
                var classified = await Task.Run(() => verifier.Classify(search.Lines(c.Index, verifier.Wave, r.Source, verifier.MinD / (1 + r.Request.Stretch)) ?? [], c.Factor));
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
        var cry = Crystal2.GetCrystal(Result.Finder.Get(c.Index));
        foreach (var gone in addedCrystals.Where(a => !formMain.dataSet.DataTableCrystal.Items.Any(x => ReferenceEquals(x, a.Value))).Select(a => a.Key).ToArray()) addedCrystals.Remove(gone); // リストから消したもの
        addedCrystals[(Result.Finder.Data(c.Index), c.Scale)] = cry;
        cry.SaveInitialCellConstants();
        if (c.Scale != 1)
        {
            cry.A *= c.Scale; cry.B *= c.Scale; cry.C *= c.Scale;
            cry.SetAxis();
        }
        Select(null, false);
        formMain.formCrystal.AddCrystal(cry);
        if (!knownTouched) // 追加した相のピークを除いて、次の相を探せるように
        {
            skipEvent = true;
            checkBoxKnown.Checked = true;
            skipEvent = false;
        }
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
        => c != null && Result is { } r && r.Signature == Signature() && r.Phases.Any(p => p.Members.Contains(c)) && searching == null && periodicTable is not { Visible: true } && !IsAdded(c);

    private bool IsAdded(FindCandidate c) => Result is { } r && (addedCrystals.TryGetValue((r.Finder.Data(c.Index), c.Scale), out var cry) && formMain.dataSet.DataTableCrystal.Items.Any(x => ReferenceEquals(x, cry)));

    private void SetNext(Button b, bool next)
    {// 次に押すボタンだけを強調する
        b.UseVisualStyleBackColor = !next;
        b.BackColor = next ? Color.SteelBlue : SystemColors.Control;
        b.ForeColor = next ? SystemColors.ControlLightLight : SystemColors.ControlText;
    }

    /// <summary>表に出している結果 (同じなら、表を作り直さない)</summary>
    private FindResult tableResult;
    private bool tableValid;
    private int? tableLimit;
    private bool? tableMinor;

    private void UpdateView(bool rows = true)
    {
        if (formMain == null || IsDisposed) return;
        var (s, r, peaks, busy) = (State, Result, Peaks, searching != null);
        bool radial = s != null && target.Mode != DiffractionProfileMode.Concentric; // 横軸が方位角のプロファイルでは検索できない
        bool has = s != null && !radial, stale = r != null && r.Signature != Signature(), editing = periodicTable is { Visible: true };
        busy &= !updating;
        if (updating && r != null && !stale) Cancel(); // 条件が、いま出している結果のものに戻った
        // 条件が変わっていれば、少し待って自動で検索し直す
        var request = RequestKey();
        if (LiveReady && !busy && (r == null || stale) && request != (s.Manual ? s.HandStopped : s.AutoStopped))
        {
            if (scheduled != request)
            {
                scheduled = request;
                timerLive.Stop();
                timerLive.Start();
            }
        }
        else
        {
            timerLive.Stop();
            scheduled = null;
        }
        bool waiting = Waiting && (r == null || stale);
        bool valid = has && r != null && !busy && !editing && (!stale || waiting);
        bool zero = valid && r.Phases.Count == 0;
        (knownShown, knownCount) = (KnownState(), has ? CheckedCrystals.Length : 0);
        if (selected != null && (!valid || !r.Phases.Any(p => p.Members.Contains(selected))))
        {// 表から消えた候補は、仮表示も追加もできない
            Select(null, false);
            if (!syncing) formMain.Draw();
        }
        replacing &= has && s.Manual && AutoUsed.Length > 0 && s.Hand.Count > 0;
        shown = has && formMain.IsProfileShown(target);

        SuspendLayout();
        tableLayoutPanelRoot.SuspendLayout();
        skipEvent = true;
        labelTarget.Text = has || radial ? target.Name : T.NoProfile;
        labelAxis.Text = AxisText;
        groupBoxPeaks.Enabled = has;
        radioButtonAuto.Checked = !has || !s.Manual;
        radioButtonManual.Checked = has && s.Manual;
        labelAutoCount.Text = s?.Auto == null ? "" : T.Count(s.Auto.Length);
        labelManualCount.Text = s == null || s.Hand.Count == 0 && !s.Manual ? "" : T.Count(s.Hand.Count);
        buttonCopy.Visible = has && s.Manual && AutoUsed.Length > 0 && !replacing && !Picking;
        buttonCopy.Enabled = !busy;
        tableLayoutPanelReplace.Visible = replacing;
        labelReplace.Text = replacing ? T.AskReplace(s.Hand.Count, AutoUsed.Length) : "";
        tableLayoutPanelPick.Visible = has && s.Manual;
        buttonPick.Visible = !Picking;
        buttonFinishPick.Visible = Picking;
        buttonClearManual.Visible = has && s.Hand.Count > 0 && !Picking;
        buttonPick.Enabled = !busy && shown && !editing;
        buttonClearManual.Enabled = !busy;
        int known = has ? CheckedCrystals.Length : 0;
        checkBoxKnown.Visible = known > 0;
        checkBoxKnown.Enabled = !busy;
        checkBoxKnown.Text = T.Known(known);

        buttonElements.Enabled = has && !busy && !Picking;
        labelElements.Text = ElementSummary();
        buttonFind.Enabled = has && !busy && !editing && (!s.Manual || s.Hand.Count > 0);
        buttonStop.Visible = busy;
        buttonDetails.Enabled = has && !busy && !Picking;
        buttonDetails.Text = (detailsOpen ? "▾ " : "▸ ") + T.Options;
        tableLayoutPanelDetailItems.Visible = detailsOpen;
        tableLayoutPanelDetailItems.Enabled = buttonDetails.Enabled;
        labelSensitivity.Visible = comboBoxSensitivity.Visible = !has || !s.Manual;
        var differ = new List<string>();
        if (comboBoxTolerance.SelectedIndex != 1) differ.Add(T.ToleranceIs(comboBoxTolerance.Text));
        if (comboBoxStretch.SelectedIndex != 0) differ.Add(T.ScalingIs(comboBoxStretch.Text));
        if (comboBoxSensitivity.SelectedIndex != 1) differ.Add(T.SensitivityIs(comboBoxSensitivity.Text));
        if (!checkBoxVerify.Checked) differ.Add(T.NoVerify);
        if (!checkBoxLive.Checked) differ.Add(T.NoLive);
        if (checkBoxCod.Checked) differ.Add(T.WithCod);
        labelDetails.Text = differ.Count == 0 ? T.Default : string.Join(T.Comma, differ);

        int n = r?.Phases.Count ?? 0, m = r?.Request.D.Length ?? 0;
        var list = r?.Shown ?? [];
        labelResult.Text = !has ? "" : busy ? (finder == null || checkBoxCod.Checked && !finder.HasCod ? T.Preparing : T.Searching) : r == null ? ""
            : waiting ? T.Updating
            : stale ? T.Changed
            : n == 0 ? T.NoCandidates(m)
            : list.Count > r.Limit ? T.Top(r.Limit, list.Count, m)
            : T.Phases(list.Count, m);
        int minor = valid ? n - r.Phases.Count(p => !p.Minor) : 0;
        linkLabelMinor.Visible = minor > 0;
        linkLabelMinor.Text = minor == 0 ? "" : r.ShowMinor ? T.HideMinor : T.ShowMinor(minor);
        linkLabelMore.Visible = valid && list.Count > r.Limit;
        progressBar.Visible = busy;
        if (rows && (r != tableResult || valid != tableValid || r?.Limit != tableLimit || r?.ShowMinor != tableMinor))
        {
            (tableResult, tableValid, tableLimit, tableMinor) = (r, valid, r?.Limit, r?.ShowMinor);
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
        else if (rows && selected == null && dataGridViewResult.SelectedRows.Count > 0) dataGridViewResult.ClearSelection();
        ColumnStretch.Visible = r != null && r.Request.Stretch > 0;
        ColumnAgreement.Visible = r?.Verifier != null;

        bool canRetry = zero && r.Passed > 0 && r.Request.D.Length >= 3 && Stretch == 0, back = valid && Stretch > 0;
        tableLayoutPanelRetry.Visible = canRetry || back;
        buttonRetry.Text = back ? T.RetryBack : T.Retry;
        labelRetry.Text = back ? T.RetryBackNote
            : T.RetryNote;
        labelPreview.Text = added != "" ? T.Added(added) : selected != null ? T.Selected(selectedText) : T.NoneSelected;
        buttonAdd.Enabled = CanAdd(selected);

        SetNext(buttonPick, has && s.Manual && s.Hand.Count == 0 && !busy);
        SetNext(buttonFind, buttonFind.Enabled && (r == null || stale) && !waiting);
        SetNext(buttonRetry, canRetry);
        SetNext(buttonAdd, buttonAdd.Enabled);

        var scaled = selected == null || selected.Scale == 1 ? "" : $"{(selected.Scale - 1) * 100:+0.0;-0.0} %";
        labelGuide.Text = radial ? T.GuideRadial
            : !has ? T.GuideRead
            : busy ? T.GuideSearching(target.Name)
            : editing ? T.GuideElements
            : message != "" ? message
            : Picking ? T.GuidePicking
            : replacing ? T.GuideReplace
            : added != "" ? (valid && r.Explained.Length > 0 ? T.GuideAddedNext(added) : T.GuideAdded(added))
            : !shown ? T.GuideHidden
            : s.Manual && s.Hand.Count == 0 ? T.GuideManual0
            : stale && !waiting ? T.GuideStale
            : selected != null && IsAdded(selected) ? T.GuideInList(selected.Name)
            : selected != null ? T.GuideSelected(selected.Name, scaled)
            : zero ? (m == 0 && r.Explained.Length > 0 ? T.GuideExplained
                : r.Passed == 0 ? T.GuideNoElements
                : T.GuideNoMatch)
            : r != null ? T.GuideSelect
            : s.Manual ? T.GuideManual
            : T.GuideAuto;
        skipEvent = false;
        tableLayoutPanelRoot.ResumeLayout();
        ResumeLayout();
    }
    #endregion
}
