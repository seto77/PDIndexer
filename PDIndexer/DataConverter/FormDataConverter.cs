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
            for (int i = 0; i < EDXControls.Count && i < value.Length; i++)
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

    /// <summary>261201Cl 追加: nxs の設定を欄に入れる。channels は、ファイルにある検出器の番号。保存された値が無い検出器には、旧い設定 (legacy、並びの順) か既定値を使う</summary>
    internal void SetEdxSettings(EdxSettings settings, int[] channels, double[][] legacy)
    {
        for (int i = 0; i < EDXControls.Count && i < channels.Length; i++)
        {
            var saved = settings.Detectors.FirstOrDefault(d => d.Channel == channels[i]);
            EDXControls[i].DetectorName = $"#{channels[i]}";
            EDXControls[i].EGC = EdxReader.RepairEGC(saved?.EGC ?? (legacy != null && i < legacy.Length ? legacy[i] : null));
            EDXControls[i].Valid = channels.Length == 1 || (saved?.Valid ?? true);
        }
        LowEnergyCutoff = settings.CutoffEnabled;
        LowEnergyCutoffValue = settings.Cutoff;
    }

    /// <summary>261201Cl 追加: 欄の値を、検出器の番号ごとに settings に入れる。ファイルに無い検出器の値は残す。1 台のときは有効/無効の欄が無いので、保存された値を変えない</summary>
    internal void GetEdxSettings(EdxSettings settings, int[] channels)
    {
        var detectors = settings.Detectors.ToDictionary(d => d.Channel);
        for (int i = 0; i < EDXControls.Count && i < channels.Length; i++)
        {
            var valid = channels.Length > 1 ? EDXControls[i].Valid : !detectors.TryGetValue(channels[i], out var old) || old.Valid;
            detectors[channels[i]] = new EdxDetectorSetting { Channel = channels[i], Valid = valid, EGC = EDXControls[i].EGC };
        }
        settings.Detectors = [.. detectors.Values.OrderBy(d => d.Channel)];
        settings.CutoffEnabled = LowEnergyCutoff;
        settings.Cutoff = LowEnergyCutoffValue;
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
