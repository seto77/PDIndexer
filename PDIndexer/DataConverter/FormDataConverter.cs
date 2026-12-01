using Crystallography;
using Microsoft.Scripting.Utils;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace PDIndexer;

public partial class FormDataConverter : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
{
    public FormDataConverter()
    {
        //EGC = new[] { new[] { 0.0, 0.0, 0.0 } }; // 261201Cl 変更前 (2 行): InitializeComponent の前なので、どちらも効いていなかった (起動直後の xbm で EGC[0] が空になる)
        //EDXDetectorNumber = 1;

        InitializeComponent();
        EDXDetectorNumber = 1; // 261201Cl 変更: 欄を作ってから
        HelpPage = "2-pattern-profiles"; //260604Cl 追加: F1で該当オンラインマニュアルを開く
        buttonCalibrationHistory.Text = FormCalibrationHistory.Title; // 261201Cl 追加
        buttonCalibrationHistory.Visible = false; // 261201Cl 追加: nxs のときだけ出す (SetEdxSettings)
    }

    public HorizontalAxisProperty HorizontalAxisProperty
    {
        set
        {
            if (value != HorizontalAxisProperty)
                horizontalAxisUserControl.HorizontalAxisProperty = value;
        }
        get => horizontalAxisUserControl.HorizontalAxisProperty;
    }

    /// <summary>
    /// 露出時間　かならずゼロより大きい数値を返す. ゼロがnumericBoxがゼロの場合は1を返す
    /// </summary>
    public double ExposureTime { set => numericalTextBox1.Value = value; get => numericalTextBox1.Value > 0 ? numericalTextBox1.Value : 1; }


    public HorizontalAxis AxisMode
    {
        set
        {
            horizontalAxisUserControl.AxisMode = value;
            VisibleEDXSetting = HorizontalAxis.EnergyXray == value;
        }
        get => horizontalAxisUserControl.AxisMode;
    }

    public int XraySourceElementNumber { set => horizontalAxisUserControl.XrayNumber = value; get => horizontalAxisUserControl.XrayNumber; }

    public XrayLine XrayLine { set => horizontalAxisUserControl.XrayLine = value; get => horizontalAxisUserControl.XrayLine; }

    /// <summary>
    /// 電子線加速電圧(kV)を取得/設定
    /// </summary>
    public double ElectronAccVolatage { set => horizontalAxisUserControl.ElectronAccVol = value; get => horizontalAxisUserControl.ElectronAccVol; }

    public WaveSource WaveSource { set => horizontalAxisUserControl.WaveSource = value; get => horizontalAxisUserControl.WaveSource; }

    public WaveColor WaveColor { set => horizontalAxisUserControl.WaveColor = value; get => horizontalAxisUserControl.WaveColor; }
    /// <summary>
    /// nm単位の実数で取得/設定
    /// </summary>
    public double Wavelength { set => horizontalAxisUserControl.WaveLength = value; get => horizontalAxisUserControl.WaveLength; }
    /// <summary>
    /// EDXの取り出し角 ラジアン単位で取得/設定
    /// </summary>
    public double TakeoffAngle { set => horizontalAxisUserControl.TakeoffAngle = value; get => horizontalAxisUserControl.TakeoffAngle; }
    /// <summary>
    /// EDXの取り出し角のテキスト  度単位で取得/設定
    /// </summary>
    public string TakeoffAngleText { set => horizontalAxisUserControl.TakeoffAngleText = value; get => horizontalAxisUserControl.TakeoffAngleText; }


    /// <summary>
    /// TOFの取り出し角 ラジアン単位で取得/設定
    /// </summary>
    public double TofAngle { set => horizontalAxisUserControl.TofAngle = value; get => horizontalAxisUserControl.TofAngle; }
    /// <summary>
    /// TOFの取り出し角 度単位で取得/設定
    /// </summary>
    public string TofAngleText { set => horizontalAxisUserControl.TofAngleText = value; get => horizontalAxisUserControl.TofAngleText; }
    /// <summary>
    /// TOFの検出距離 mm単位で取得/設定
    /// </summary>
    public double TofLength { set => horizontalAxisUserControl.TofLength = value; get => horizontalAxisUserControl.TofLength; }

    public TimeUnitEnum TofTimeUnit { set => horizontalAxisUserControl.TofTimeUnit = value; get => horizontalAxisUserControl.TofTimeUnit; }
    public EnergyUnitEnum EnergyUnit { set => horizontalAxisUserControl.EnergyUnit = value; get => horizontalAxisUserControl.EnergyUnit; }
    public LengthUnitEnum DspacingUnit { set => horizontalAxisUserControl.DspacingUnit = value; get => horizontalAxisUserControl.DspacingUnit; }
    public AngleUnitEnum TwoThetaUnit { set => horizontalAxisUserControl.TwoThetaUnit = value; get => horizontalAxisUserControl.TwoThetaUnit; }
    public LengthUnitEnum WaveNumberUnit { set => horizontalAxisUserControl.WaveNumberUnit = value;get=> horizontalAxisUserControl.WaveNumberUnit; }


    public double[][] EGC
    {
        get => EDXControls.Select(c => c.EGC).ToArray();
        set
        {
            for (int i = 0; value != null && i < EDXControls.Count && i < value.Length; i++) // 261201Cl null の条件を追加
                EDXControls[i].EGC = value[i];
        }
    }

    public bool[] EDXDetectorValid
    {
        get => EDXControls.Select(c => c.Valid).ToArray();
        set
        {
            for (int i = 0; i < EDXControls.Count && i < value.Length; i++)
                EDXControls[i].Valid = value[i];
        }
    }

    public List<EDXControl> EDXControls = []; //260317Cl new List<EDXControl>() → []
    public int EDXDetectorNumber
    {
        get => EDXControls.Count;
        set
        {
            if (value > 0 && flowLayoutPanelEDX != null)
            {
                if (value < EDXControls.Count)
                {
                    //EDXControls.RemoveRange(value, EDXControls.Count - value); // 261201Cl 変更前: 画面の欄が残っていた
                    flowLayoutPanelEDX.SuspendLayout(); // 261201Cl 変更
                    for (int i = EDXControls.Count - 1; i >= value; i--)
                    {
                        var removed = EDXControls[i];
                        EDXControls.RemoveAt(i);
                        flowLayoutPanelEDX.Controls.Remove(removed);
                        removed.Dispose();
                    }
                    flowLayoutPanelEDX.ResumeLayout();
                }
                else if (value > EDXControls.Count)
                {
                    flowLayoutPanelEDX.SuspendLayout();
                    while (value != EDXControls.Count)
                    {
                        EDXControls.Add(new EDXControl() { DetectorName = $"#{EDXControls.Count}" });
                        flowLayoutPanelEDX.Controls.Add(EDXControls[^1]);
                    }
                    flowLayoutPanelEDX.ResumeLayout();
                }

                //if (value == 1) // 261201Cl 変更前: 1 台にした後で増やしても、チェックが隠れたままだった
                //{
                //    EDXControls[0].CheckBoxVisible = false;
                //    EDXControls[0].Valid = true;
                //}
                foreach (var c in EDXControls) // 261201Cl 変更
                    c.CheckBoxVisible = value > 1;
                if (value == 1)
                    EDXControls[0].Valid = true;
            }
        }
    }

    public double LowEnergyCutoffValue { set => numericBoxLowEnergyCutoff.Value = value; get => numericBoxLowEnergyCutoff.Value; }
    public bool LowEnergyCutoff { set => checkBoxLowEnergyCutoff.Checked = value; get => checkBoxLowEnergyCutoff.Checked; }

    public bool VisibleEDXSetting { set => groupBoxEDX.Visible = value; get => groupBoxEDX.Visible; }

    public bool VisibleTextBox { set => textBox.Visible = value; get => textBox.Visible; }

    //public bool RemoveKalpha2 { set => checkBoxRemoveKalpha2.Checked = value; get => checkBoxRemoveKalpha2.Checked; }

    private void horizontalAxisUserControl_AxisPropertyChanged()
    {
        
        groupBox1.Enabled = WaveSource == WaveSource.Xray && XrayLine == XrayLine.Ka;
        VisibleEDXSetting = WaveSource == WaveSource.Xray && WaveColor == WaveColor.FlatWhite;
    }

    /// <summary>261201Cl 追加: nxs の設定を欄に入れる。channels は、ファイルにある検出器の番号。保存された値が無い検出器には既定値を使う</summary>
    internal void SetEdxSettings(EdxSettings settings, int[] channels)
    {
        for (int i = 0; i < EDXControls.Count && i < channels.Length; i++)
        {
            var saved = settings.Detectors.FirstOrDefault(d => d.Channel == channels[i])
                ?? (channels[i] >= EdxReader.Unnumbered ? settings.Detectors.FirstOrDefault(d => d.Channel == EdxReader.Unnumbered + i) : null); // 261201Cl 追加: 番号の無い検出器を初めて読むときは、旧い設定 (並びの順) の値から始める
            EDXControls[i].DetectorName = channels[i] < EdxReader.Unnumbered ? $"#{channels[i]}" : $"({i + 1})";
            EDXControls[i].EGC = EdxReader.RepairEGC(saved?.EGC);
            EDXControls[i].Valid = channels.Length == 1 || (saved?.Valid ?? true);
        }
        LowEnergyCutoff = settings.CutoffEnabled;
        LowEnergyCutoffValue = settings.Cutoff;
        (edxChannels, calibrationPath, calibrationHeading) = (channels, settings.CalibrationPath ?? "", settings.CalibrationHeading ?? "");
        historyNumbers = settings.Detectors.Where(d => d.HistoryNumber > 0).ToDictionary(d => d.Channel, d => d.HistoryNumber);
        buttonCalibrationHistory.Visible = channels.All(c => c < EdxReader.Unnumbered); // 履歴は検出器の番号で対応させるので、番号の無いファイルでは出さない
    }

    /// <summary>261201Cl 追加: いま欄に出している検出器の番号と、較正履歴のファイル・見出し (確定するまでの控え)</summary>
    private int[] edxChannels = [];
    private string calibrationPath = "", calibrationHeading = "";
    /// <summary>261201Cl 追加: 検出器の番号と、較正履歴での番号 (dN の N) の対応</summary>
    private Dictionary<int, int> historyNumbers = [];

    /// <summary>261201Cl 追加: 較正履歴のボタンは nxs のときだけ出す</summary>
    internal bool VisibleCalibrationHistory { set => buttonCalibrationHistory.Visible = value; }

    /// <summary>261201Cl 追加: 較正履歴のファイルから係数を選ぶ。履歴の検出器 (dN) を対応させた行だけに入れる (この画面で OK を押すまで確定しない)</summary>
    private void buttonCalibrationHistory_Click(object sender, System.EventArgs e)
    {
        var valid = edxChannels.Where((_, i) => edxChannels.Length == 1 || EDXControls[i].Valid).ToArray();
        using var f = new FormCalibrationHistory(calibrationPath, calibrationHeading, edxChannels, valid, historyNumbers);
        if (f.ShowDialog(this) == DialogResult.OK) ApplyCalibration(f.FilePath, f.Heading, f.Coefficients, f.Numbers);
    }

    /// <param name="coefficients">検出器の番号 (channelNN) から [a0, a1, a2]</param>
    /// <param name="numbers">検出器の番号 (channelNN) から、履歴での番号 (dN の N)</param>
    internal void ApplyCalibration(string path, string heading, IReadOnlyDictionary<int, double[]> coefficients, IReadOnlyDictionary<int, int> numbers)
    {
        (calibrationPath, calibrationHeading) = (path, heading);
        foreach (var (channel, number) in numbers)
            historyNumbers[channel] = number;
        for (int i = 0; i < EDXControls.Count && i < edxChannels.Length; i++)
            if (coefficients.TryGetValue(edxChannels[i], out var egc))
                EDXControls[i].EGC = egc;
    }

    /// <summary>261201Cl 追加: 欄の値を、検出器の番号ごとに settings に入れる。ファイルに無い検出器の値は残す。1 台のときは有効/無効の欄が無いので、保存された値を変えない</summary>
    internal void GetEdxSettings(EdxSettings settings, int[] channels)
    {
        var detectors = settings.Detectors.ToDictionary(d => d.Channel);
        for (int i = 0; i < EDXControls.Count && i < channels.Length; i++)
        {
            var valid = channels.Length > 1 ? EDXControls[i].Valid : !detectors.TryGetValue(channels[i], out var old) || old.Valid;
            detectors[channels[i]] = new EdxDetectorSetting { Channel = channels[i], Valid = valid, EGC = EDXControls[i].EGC, HistoryNumber = historyNumbers.GetValueOrDefault(channels[i]) };
            if (channels[i] >= EdxReader.Unnumbered) detectors.Remove(EdxReader.Unnumbered + i); // 261201Cl 追加: 旧い設定 (並びの順) の値は、最初に対応させた検出器だけに使う
        }
        settings.Detectors = [.. detectors.Values.OrderBy(d => d.Channel)];
        settings.CutoffEnabled = LowEnergyCutoff;
        settings.Cutoff = LowEnergyCutoffValue;
        (settings.CalibrationPath, settings.CalibrationHeading) = (calibrationPath, calibrationHeading); // 261201Cl 追加
    }

    public void SetProperty(FileProperty property)
    {
        HorizontalAxisProperty = property.HorizontalAxisProperty;
        ExposureTime = property.ExposureTime;
        EGC = property.EGC;

    }
    public FileProperty GetProperty()
    {
        return new FileProperty()
        {
            Valid = true,
            ExposureTime = ExposureTime,
            HorizontalAxisProperty = HorizontalAxisProperty,
            EGC = EGC,
        };
    }
}
