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

namespace PDIndexer;

/// <summary>261201Cl 追加 (試作): 「結晶をさがす」。自動で検出した (または自分で選んだ) ピークの位置から、データベースの結晶を探す。
/// 文言は日本語だけ (画面が決まってから 11 言語にする)</summary>
public partial class FormFindCrystals : FormBase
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
        /// <summary>検出したときの、測定の条件 (変わったら検出し直す)</summary>
        public HorizontalAxisProperty Source;
        public int PointCount;
    }

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<DiffractionProfile2, ProfileState> states = [];
    private DiffractionProfile2 target;
    private ProfileState State => target == null ? null : states.GetOrCreateValue(target);
    private double[] Peaks => State == null ? [] : State.Manual ? [.. State.Hand] : State.Auto ?? [];
    private FindResult Result => State == null ? null : State.Manual ? State.HandResult : State.AutoResult;
    #endregion

    private CrystalFinder finder;
    private FormPeriodicTable periodicTable;
    private CancellationTokenSource searching;
    private bool skipEvent, replacing, detailsOpen;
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

    public FormFindCrystals()
    {
        InitializeComponent();
        skipEvent = true;
        comboBoxTolerance.SelectedIndex = 1;
        comboBoxStretch.SelectedIndex = 0;
        comboBoxSensitivity.SelectedIndex = 1;
        skipEvent = false;
    }

    #region 開く・閉じる
    private bool placed;
    private void FormFindCrystals_VisibleChanged(object sender, EventArgs e)
    {
        if (formMain == null) return;
        if (Visible)
        {
            if (!placed)
            {// 主画面の右、入らなければ左、それも無ければ主画面の右端に重ねる
                placed = true;
                var m = formMain.Bounds;
                var area = Screen.FromControl(formMain).WorkingArea;
                int x = m.Right + Width + 8 <= area.Right ? m.Right + 8 : m.Left - Width - 8 >= area.Left ? m.Left - Width - 8 : Math.Max(area.Left, area.Right - Width - 8);
                Location = new Point(x, Math.Max(area.Top, Math.Min(m.Top, area.Bottom - Height)));
            }
            target = formMain.CurrentProfile;
            UpdateView();
        }
        else
        {
            Cancel();
            Picking = false;
            Select(null);
            if (periodicTable is { Visible: true }) periodicTable.Visible = false;
        }
        formMain.Draw();
    }

    private void FormFindCrystals_FormClosing(object sender, FormClosingEventArgs e)
    {
        e.Cancel = true;
        formMain.toolStripButtonFindCrystals.Checked = false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            if (!EscapePressed()) formMain.toolStripButtonFindCrystals.Checked = false;
            return true;
        }
        if (keyData == (Keys.Alt | Keys.R) && dataGridViewResult.Rows.Count > 0)
        {
            dataGridViewResult.Focus();
            return true;
        }
        if (keyData == (Keys.Control | Keys.Shift | Keys.K))
        {
            formMain.toolStripButtonFindCrystals.Checked = false;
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

    #region 主画面からの呼び出し
    /// <summary>主画面の描画の前に呼ばれる。対象のプロファイルや測定の条件が変わっていれば、状態を切り替える</summary>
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
        if (State is { } s && (s.Source != target.SrcProperty || s.PointCount != target.SourceProfile.Pt.Count))
        {
            if (s.PointCount != 0)
            {
                s.Auto = null;
                s.AutoResult = s.HandResult = null;
                for (int i = 0; i < s.Hand.Count; i++) // 拾った点は、測った横軸の位置を保つ
                    s.Hand[i] = HorizontalAxisConverter.ConvertToD(HorizontalAxisConverter.ConvertFromD(s.Hand[i], s.Source), target.SrcProperty);
            }
            (s.Source, s.PointCount) = (target.SrcProperty, target.SourceProfile.Pt.Count);
            changed = true;
        }
        if (changed) UpdateView();
    }

    /// <summary>拾っている間のグラフのクリック。処理したら true (主画面の普段の操作をしない)</summary>
    internal bool GraphMouseDown(MouseEventArgs e, PointD pt)
    {
        if (!Picking || State is not { } s) return false;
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
            var x = (ModifierKeys & Keys.Alt) != 0 ? pt.X : PeakDetector.Snap(LinearPoints(), pt.X, range);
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
            return false; // 右ドラッグの拡大・中ドラッグの移動は普段どおり
        Select(null, false);
        added = message = "";
        UpdateView();
        formMain.Draw();
        return true;
    }

    /// <summary>グラフの上の旗 (使うピーク)・仮表示の線・案内の 1 行</summary>
    internal void DrawOverlay(Graphics g, Size size, int bottom)
    {
        if (!Visible || target == null) return;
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
                float y = bottom - 24 - (float)(60 * Math.Sqrt(intensity));
                g.DrawLine(dash, px, bottom, px, y + 4);
                PointF[] diamond = [new(px, y - 4), new(px + 4, y), new(px, y + 4), new(px - 4, y)];
                g.FillPolygon(Brushes.White, diamond);
                g.DrawPolygon(pen, diamond);
            }
            g.DrawString($"仮表示  {selected.Name}", font, Brushes.DarkOrange, 48, bottom - 104);
        }

        // 旗
        var pt = target.Profile.Pt;
        var offset = formMain.ProfileOffset(target);
        var manual = State.Manual;
        var peaks = Peaks;
        float lastX = -99;
        int up = 0, no = 0;
        foreach (var (d, i) in peaks.Select((d, i) => (d, i)).OrderBy(t => HorizontalAxisConverter.ConvertFromD(t.d, axis)))
        {
            no++;
            var x = HorizontalAxisConverter.ConvertFromD(d, axis);
            if (!double.IsFinite(x) || x <= formMain.LowerX || x >= formMain.UpperX || pt.Count == 0) continue;
            int k = pt.FindIndex(p => p.X >= x); // 横軸は昇順
            var y = k < 0 ? pt[^1].Y : k == 0 ? pt[0].Y : Math.Max(pt[k].Y, pt[k - 1].Y);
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
            g.DrawString(no.ToString(), font, Brushes.Firebrick, p.X + 0.5F, cy + 0.5F, center);
        }

        if (Picking)
        {
            using var brush = new SolidBrush(Color.FromArgb(235, SystemColors.Info));
            g.FillRectangle(brush, 0, 0, size.Width, 22);
            g.DrawString($"{target.Name} のピークを選んでいます。  Ctrl+クリック (ダブルクリック) で追加、クリックで選択、Ctrl+右クリックで削除、Esc で終了。", font, SystemBrushes.InfoText, 6, 3);
        }
    }
    #endregion

    #region 使うピーク
    private void radioButtonSource_CheckedChanged(object sender, EventArgs e)
    {
        if (skipEvent || State == null) return;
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
        State.Hand = [.. State.Auto];
        State.HandSelected = -1;
        radioButtonManual.Checked = true; // → radioButtonSource_CheckedChanged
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
        static string join(IEnumerable<byte> z) => string.Join("・", z.Select(n => AtomStatic.AtomicName(n)));
        if (inc.Length == 0 && exc.Length == 0) return "制限なし";
        if (exc.Length > 55)
        {
            var allowed = Enumerable.Range(1, 111).Select(z => (byte)z).Where(z => !exc.Contains(z)).ToArray();
            if (allowed.Length == 0) return "許可する元素がありません";
            var must = inc.Length > 0 ? $"{join(inc)} 必須" : "必須なし";
            return allowed.Length <= 6 ? $"{join(allowed)} だけ許可 ({must})" : $"許可 {allowed.Length} 元素 ({must}、ほか {allowed.Length - inc.Length} 元素は任意)";
        }
        var t = new List<string>();
        if (inc.Length > 0) t.Add($"{join(inc)} 必須" + (exc.Length == 0 ? "、ほかの元素も可" : ""));
        if (exc.Length > 0) t.Add(exc.Length <= 6 ? $"{join(exc)} を除く" : $"{join(exc.Take(3))} など {exc.Length} 元素を除く");
        return string.Join("、", t);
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
        if (!s.Manual && s.Auto == null)
        {
            var (max, sigma) = sensitivities[comboBoxSensitivity.SelectedIndex];
            s.Auto = [.. PeakDetector.Detect(LinearPoints(), max, sigma).Select(x => HorizontalAxisConverter.ConvertToD(x, formMain.HorizontalAxisProperty)).Where(d => double.IsFinite(d) && d > 0)];
        }
        if (Peaks.Length == 0)
        {
            message = s.Manual ? "" : "ピークが見つかりません。感度を上げるか、[自分で選ぶ] で拾ってください。";
            UpdateView();
            formMain.Draw();
            return;
        }

        var cts = searching = new CancellationTokenSource();
        var request = new FindRequest(Peaks, Tolerance, Stretch, Required, Excluded);
        string signature = Signature();
        bool manual = s.Manual;
        progressBar.Style = ProgressBarStyle.Marquee;
        UpdateView();
        formMain.Draw();
        try
        {
            finder ??= await PrepareFinder(cts.Token);
            var progress = new Progress<double>(v => { if (searching == cts) { progressBar.Style = ProgressBarStyle.Continuous; progressBar.Value = Math.Clamp((int)(v * 100), 0, 100); } });
            var (rows, passed) = await Task.Run(() => finder.Find(request, 200, progress, cts.Token));
            if (cts.IsCancellationRequested) return;
            var result = new FindResult { Signature = signature, Request = request, Rows = rows, Passed = passed };
            if (manual) s.HandResult = result; else s.AutoResult = result;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { message = ex.Message; }
        finally
        {
            if (searching == cts) searching = null;
            UpdateView();
        }
    }

    /// <summary>AMCSD を読み込み (まだなら)、検索用の索引を作る。AMCSD は「結晶パラメーター」の画面と共用する</summary>
    private async Task<CrystalFinder> PrepareFinder(CancellationToken token)
    {
        var db = formMain.formCrystal.crystalDatabaseControl;
        if (!db.AMCSD_Checked) db.AMCSD_Checked = true; // 読み込みが始まる
        for (int last = -1; ; last = db.Table.Count) // 読み込みの完了 (結晶の数が増えなくなる) を待つ
        {
            await Task.Delay(300, token);
            if (db.Table.Count > 0 && db.Table.Count == last && db.Enabled) break;
        }
        int n = db.Table.Count;
        return await Task.Run(() => new CrystalFinder(n, i => db.Table.Get(i), i => db.Table.GetDataType(i) == (byte)Crystal2.DataType.AMCSD), token);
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
        if (selected is not { } c) return;
        var cry = Crystal2.GetCrystal(finder.Get(c.Index));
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
        bool valid = r != null && !stale && !busy;
        bool zero = valid && r.Rows.Count == 0;

        SuspendLayout();
        tableLayoutPanelRoot.SuspendLayout();
        skipEvent = true;
        labelTarget.Text = has ? target.Name : "対象なし";
        labelAxis.Text = has ? formMain.AxisCaption + "    照合: ピークの位置" : "";
        groupBoxPeaks.Enabled = has;
        radioButtonAuto.Checked = !has || !s.Manual;
        radioButtonManual.Checked = has && s.Manual;
        labelAutoCount.Text = s?.Auto == null ? "未検出" : $"{s.Auto.Length} 本";
        labelManualCount.Text = $"{s?.Hand.Count ?? 0} 本";
        buttonCopy.Visible = has && !s.Manual && s.Auto is { Length: > 0 } && !replacing;
        buttonCopy.Enabled = !busy;
        tableLayoutPanelReplace.Visible = replacing;
        labelReplace.Text = replacing ? $"自分で選んだ {s.Hand.Count} 本を、自動の {s.Auto.Length} 本で置き換えます。" : "";
        tableLayoutPanelPick.Visible = has && s.Manual;
        buttonPick.Visible = !Picking;
        buttonFinishPick.Visible = Picking;
        buttonClearManual.Visible = has && s.Hand.Count > 0;
        buttonPick.Enabled = buttonClearManual.Enabled = !busy;

        buttonElements.Enabled = has && !busy && !Picking;
        labelElements.Text = ElementSummary();
        buttonFind.Enabled = has && !busy && !editing && (!s.Manual || s.Hand.Count > 0);
        buttonStop.Visible = busy;
        buttonDetails.Enabled = has && !busy && !Picking;
        buttonDetails.Text = (detailsOpen ? "▾" : "▸") + " 詳しい設定";
        tableLayoutPanelDetailItems.Visible = detailsOpen;
        var differ = new List<string>();
        if (comboBoxTolerance.SelectedIndex != 1) differ.Add($"許容差 {comboBoxTolerance.Text}");
        if (comboBoxStretch.SelectedIndex != 0) differ.Add($"d の伸縮 {comboBoxStretch.Text}");
        if (comboBoxSensitivity.SelectedIndex != 1) differ.Add($"感度 {comboBoxSensitivity.Text}");
        labelDetails.Text = differ.Count == 0 ? "標準" : string.Join("、", differ);

        var set = has && s.Manual ? "自分で選んだ" : "自動の";
        labelResult.Text = !has ? "" : busy ? (finder == null ? "データベースを準備中" : "検索中") : r == null ? "結果: まだ探していません" : stale ? "結果: 条件が変わりました" : $"結果: {set} {r.Request.D.Length} 本を使用 ({r.Rows.Count}{(r.Rows.Count >= 200 ? " 件以上" : " 件")})";
        progressBar.Visible = busy;
        if (rows)
        {
            dataGridViewResult.Rows.Clear();
            if (valid)
                foreach (var c in r.Rows)
                {
                    var row = dataGridViewResult.Rows[dataGridViewResult.Rows.Add(
                        c.Members > 1 ? $"{c.Name} ({c.Members})" : c.Name, $"{c.Matched} / {c.Used}", c.Scale == 1 ? $"{c.Deviation * 100:f2} %" : $"{(c.Scale - 1) * 100:+0.0;-0.0} %")];
                    row.Tag = c;
                }
            dataGridViewResult.ClearSelection();
        }
        ColumnDeviation.HeaderText = valid && r.Request.Stretch > 0 ? "伸縮" : "ずれ";

        bool canRetry = zero && r.Passed > 0 && r.Request.D.Length >= 3 && Stretch == 0, back = valid && r.Rows.Count > 0 && Stretch > 0;
        tableLayoutPanelRetry.Visible = canRetry || back;
        buttonRetry.Text = back ? "伸縮なしで再検索" : "d の伸縮 ±5 % で再検索";
        labelRetry.Text = back ? "すべての d を同じ割合で伸縮しています。偶然合う候補も増えています。" : "候補のすべての d を同じ割合で伸縮します。偶然合う候補も増えます。";
        labelPreview.Text = added != "" ? $"{added} を追加済み" : selected != null ? $"仮表示中: {selected.Name}" : "仮表示なし";
        buttonAdd.Enabled = selected != null;

        SetNext(buttonPick, has && s.Manual && s.Hand.Count == 0 && !busy);
        SetNext(buttonFind, buttonFind.Enabled && (r == null || stale));
        SetNext(buttonRetry, canRetry);
        SetNext(buttonAdd, buttonAdd.Enabled);

        labelGuide.Text = !has ? "主画面でプロファイルを読み込んでください。"
            : busy ? $"{target.Name} の候補を探しています。"
            : editing ? "周期表で元素の条件を決めて、OK を押してください。"
            : message != "" ? message
            : Picking ? "グラフの山を Ctrl+クリック (またはダブルクリック) で追加します。Esc で終わります。"
            : replacing ? "自分で選んだ組を、自動の組で置き換えますか。"
            : added != "" ? $"{added} を結晶リストに追加しました。"
            : s.Manual && s.Hand.Count == 0 ? "[グラフで拾う] を押すか、[自動で検出] を選んでください。"
            : stale ? "条件が変わりました。もう一度 [候補を探す] を押してください。"
            : selected != null ? $"{selected.Name} を仮表示しています。残すには [結晶リストに追加] を押します。"
            : zero ? (r.Passed > 0 ? $"使った {r.Request.D.Length} 本の位置に合う候補がありません。" : "元素の条件に合う結晶がありません。元素の条件を見直してください。")
            : r != null ? "行を選ぶと、主画面に回折線を仮表示します。"
            : s.Manual ? "[候補を探す] で、選んだピークの位置を比べます。" : "[候補を探す] でピークを検出し、位置を比べます。";
        skipEvent = false;
        tableLayoutPanelRoot.ResumeLayout();
        ResumeLayout();
    }
    #endregion
}
