#region using

using System;
using System.Drawing;
using System.ComponentModel;
using System.Windows.Forms;
using System.Data;
using System.IO;
using System.Text;
using System.Drawing.Drawing2D;
using Crystallography;
using Crystallography.Controls;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Reflection;
using System.Drawing.Printing;
using System.Drawing.Imaging;
using System.Threading;
using System.Diagnostics;
using System.Linq;
using IronPython.Hosting;
using System.Net;
using System.Threading.Tasks;
using MemoryPack;
#endregion

namespace PDIndexer;

#region FilePropertyクラス
[MemoryPackable]
public partial record struct FileProperty
{
    public bool Valid = false;
    public HorizontalAxisProperty HorizontalAxisProperty;

    public double ExposureTime=1;

    /// <summary>
    /// EDX detector用の変換係数 E  = (a₀ + a₁ n + a₂ n²) * 10³　多チャンネルを考慮して配列として用意しておく
    /// </summary>
    public double[][] EGC = [[0.0, 0.0, 0.0]];
    [MemoryPackConstructor]
    public FileProperty()
    { }

    /// <summary>261201Cl 追加: 横軸の種類・線源と、その横軸で使う単位が、決められた値のどれかであるか (壊れた設定の値を使わないため。使っていない単位は問わない)</summary>
    public static bool IsDefined(HorizontalAxisProperty p)
        => Enum.IsDefined(p.AxisMode) && Enum.IsDefined(p.WaveSource) && Enum.IsDefined(p.WaveColor) && p.AxisMode switch
        {
            HorizontalAxis.Angle => Enum.IsDefined(p.TwoThetaUnit),
            HorizontalAxis.d => p.DspacingUnit is LengthUnitEnum.Angstrom or LengthUnitEnum.NanoMeter,
            HorizontalAxis.WaveNumber => p.WaveNumberUnit is LengthUnitEnum.AngstromInverse or LengthUnitEnum.NanoMeterInverse,
            HorizontalAxis.EnergyXray or HorizontalAxis.EnergyElectron or HorizontalAxis.EnergyNeutron => p.EnergyUnit is EnergyUnitEnum.eV or EnergyUnitEnum.KeV or EnergyUnitEnum.MeV,
            HorizontalAxis.NeutronTOF => Enum.IsDefined(p.TofTimeUnit),
            _ => true
        };
}
#endregion

public partial class FormMain : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
{
    #region enum
    public enum FileType
    {
        CSV = 0,
        RAS = 1,
        NXS = 2,
        CHI = 3,
        XBM = 4,
        RPT = 5,
        NPD = 6,
        TOF = 7,
        XY = 8,
        OTHRES = 9,
        GSA = 10,
    }
    #endregion

    #region プロパティ

    public FormCrystal formCrystal;
    public FormEOS formEOS;
    public FormFitting formFitting;
    public FormProfileSetting formProfile;
    public FormLPO formLPO;
    public FormCellFinder formCellFinder;
    public FormAtomicPositionFinder formAtomicPositionFinder;
    public FormSequentialAnalysis formSequentialAnalysis;
    public FormMacro FormMacro;
    public FormTwoThetaCalibration formTwoThetaCalibration;
    public FormPhaseFinder formPhaseFinder; // 261201Cl 追加 (試作)


    Crystallography.Controls.CommonDialog initialDialog;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public FileProperty[] FileProperties { get; set; } = new FileProperty[Enum.GetValues<FileType>().Length];

    /// <summary>261201Cl 追加: nxs の検出器ごとの係数・有効/無効・低エネルギー側の閾値・較正履歴</summary>
    public EdxSettings EdxSettings { get; set; } = new();

    public bool BackGroundPointSelectMode { get; set; } = false;
    public int[] SelectedMaskingBoundaryIndex { set; get; } = [-1, -1];

    public bool MaskingMode { get; set; } = false;

    private Point mouseRangeStart, mouseRangeEnd;

    public bool MouseRangingMode { set; get; } = false;

    private PointD mouseMovingStartPt;
    public bool MouseMovingMode { set; get; } = false;

    public bool ShowBackgroundProfile = false;


    public FormDataConverter formDataConverter;

    public bool IsSkipCheckedListBoxEvent = false;

    public int SelectedCrystalIndex { set; get; } = -1;

    public int SelectedPlaneIndex { set; get; } = -1;

    public bool IsPlaneSelected { get; set; } = false;

    public DiffractionProfile2 defaultDP = new();
    public int FilterIndex { get; set; }
    public string InitialDirectory { get; set; } = "";

    public double LowerX
    {
        set
        {
            numericBoxLowerX.Value = value;
            if (UpperX <= LowerX)
                UpperX++;
        }
        get => numericBoxLowerX.Value; //260712Cl 式本体化
    }
    public double UpperX { set { numericBoxUpperX.Value = value; if (UpperX <= LowerX) LowerX++; } get => numericBoxUpperX.Value; }
    public double LowerY { set { numericBoxLowerY.Value = value; if (UpperY <= LowerY) UpperY++; } get => numericBoxLowerY.Value; }
    public double UpperY { set { numericBoxUpperY.Value = value; if (UpperY <= LowerY) LowerY--; } get => numericBoxUpperY.Value; } //260712Cl 式本体化

    public double MaximalX
    {
        set
        {
            if (numericBoxUpperX.Minimum > value)
                numericBoxUpperX.Minimum = numericBoxLowerX.Minimum = value - 1;

            numericBoxUpperX.Maximum = numericBoxLowerX.Maximum = value;
        }
        get => numericBoxUpperX.Maximum;
    }
    public double MinimalX
    {
        set
        {
            if (numericBoxUpperX.Maximum < value)
                numericBoxUpperX.Maximum = numericBoxLowerX.Maximum = value + 1;

            numericBoxUpperX.Minimum = numericBoxLowerX.Minimum = value;
        }
        get => numericBoxLowerX.Minimum;
    }
    public double MaximalY
    {
        set
        {
            if (numericBoxUpperY.Minimum > value)
                numericBoxUpperY.Minimum = numericBoxLowerY.Minimum = value - 1;

            numericBoxUpperY.Maximum = numericBoxLowerY.Maximum = value;
        }
        get => numericBoxUpperY.Maximum;
    }
    public double MinimalY
    {
        set
        {
            if (numericBoxUpperY.Maximum < value)
                numericBoxUpperY.Maximum = numericBoxLowerY.Maximum = value + 1;

            numericBoxUpperY.Minimum = numericBoxLowerY.Minimum = value;
        }
        get => numericBoxLowerY.Minimum;
    }

    public Bitmap BmpMain, BmpIntensity, BmpAngle;
    public Graphics gMain, gAngle, gIntensity;
    public HorizontalAxisProperty HorizontalAxisProperty
    {
        set
        {
            if (!FileProperty.IsDefined(value)) return; // 261201Cl 追加: 壊れた設定などで範囲外の値が来たら、いまの値を保つ
            if (value != HorizontalAxisProperty)
                horizontalAxisUserControl.HorizontalAxisProperty = value;
        }
        get => horizontalAxisUserControl.HorizontalAxisProperty;
    }

    /// <summary>
    /// 入射線の種類
    /// </summary>
    public WaveSource WaveSource
    {
        set
        {
            if (horizontalAxisUserControl.WaveSource != value)
                horizontalAxisUserControl.WaveSource = value;
        }
        get => horizontalAxisUserControl.WaveSource;
    }
    /// <summary>
    /// 入射線の色
    /// </summary>
    public WaveColor WaveColor
    {
        set
        {
            if (horizontalAxisUserControl.WaveColor != value)
                horizontalAxisUserControl.WaveColor = value;
        }
        get => horizontalAxisUserControl.WaveColor;
    }

    /// <summary>
    /// 入射線の波長
    /// </summary>
    public double WaveLength
    {
        set
        {
            if (horizontalAxisUserControl.WaveLength != value)
                horizontalAxisUserControl.WaveLength = value;
        }
        get => horizontalAxisUserControl.WaveLength;
    }
    //X線の元素
    public int XraySourceElementNumber
    {
        set
        {
            if (horizontalAxisUserControl.XrayNumber != value)
                horizontalAxisUserControl.XrayNumber = value;
        }
        get => horizontalAxisUserControl.XrayNumber;
    }
    //X線の元素
    public XrayLine XraySourceLine
    {
        set
        {
            if (horizontalAxisUserControl.XrayLine != value)
                horizontalAxisUserControl.XrayLine = value;
        }
        get => horizontalAxisUserControl.XrayLine;
    }

    //EDX取り出し角
    public double TakeoffAngle
    {
        set
        {
            if (horizontalAxisUserControl.TakeoffAngle != value)
                horizontalAxisUserControl.TakeoffAngle = value;
        }
        get => horizontalAxisUserControl.TakeoffAngle;
    }

    //TOF取り出し角
    public double TofAngle
    {
        set
        {
            if (horizontalAxisUserControl.TofAngle != value)
                horizontalAxisUserControl.TofAngle = value;
        }
        get => horizontalAxisUserControl.TofAngle;
    }

    //TOF取り出し距離
    public double TofLength
    {
        set
        {
            if (horizontalAxisUserControl.TofLength != value)
                horizontalAxisUserControl.TofLength = value;
        }
        get => horizontalAxisUserControl.TofLength;
    }

    //横軸の種類
    public HorizontalAxis AxisMode
    {
        set
        {
            if (horizontalAxisUserControl.AxisMode != value)
                horizontalAxisUserControl.AxisMode = value;
        }
        get => horizontalAxisUserControl.AxisMode;
    }

    //横軸の状態
    public HorizontalAxisProperty AxisProperty
    {
        set
        {
            if (horizontalAxisUserControl.HorizontalAxisProperty != value)
                horizontalAxisUserControl.HorizontalAxisProperty = value;
        }
        get => horizontalAxisUserControl.HorizontalAxisProperty;
    }


    private Stopwatch stopwatch { get; set; } = new(); //260712Cl target-typed new


    #endregion

    #region Macro 用 公開 API  // 260414Cl 追加: Macro.cs が生 Control を叩けるように public 昇格していたのをやめ、
    // ここで宣言した高レベルな public プロパティ/メソッド経由のみで扱うようにする。
    // サブフォームの Control 参照は同一アセンブリ内なので、Designer.cs 側は internal で十分アクセスできる。
    // (姉妹プロジェクト ReciPro と同じパターン)

    // ---- ウィンドウ可視化フラグ ----
    public bool CrystalListVisible { get => checkBoxCrystalParameter.Checked; set => checkBoxCrystalParameter.Checked = value; }
    public bool ProfileListVisible { get => checkBoxProfileParameter.Checked; set => checkBoxProfileParameter.Checked = value; }
    public bool AllProfilesChecked { get => checkBoxAll.Checked; set => checkBoxAll.Checked = value; }
    public bool FittingWindowVisible { get => toolStripButtonFittingParameter.Checked; set => toolStripButtonFittingParameter.Checked = value; }
    public bool SequentialWindowVisible { get => toolStripButtonSequentialAnalysis.Checked; set => toolStripButtonSequentialAnalysis.Checked = value; }

    // ---- Crystal リスト (bindingSourceCrystal ラッパ) ----
    public int CrystalCount => bindingSourceCrystal.Count;
    public int CrystalListPosition
    {
        get => bindingSourceCrystal.Position;
        set { if (value >= 0 && value < bindingSourceCrystal.Count) bindingSourceCrystal.Position = value; }
    }
    public Crystal CurrentCrystal =>
        bindingSourceCrystal.Current is DataRowView v ? (Crystal)v.Row[1] : null;
    public void SetCrystalChecked(int index, bool checkState)
    {
        if (index < 0 || index >= bindingSourceCrystal.Count) return;
        ((DataRowView)bindingSourceCrystal[index]).Row[0] = checkState;
        dataGridViewCrystals_CellMouseClick(new object(),
            new DataGridViewCellMouseEventArgs(-1, -1, 0, 0, new MouseEventArgs(MouseButtons.None, 0, 0, 0, 0)));
    }

    // ---- Profile リスト (bindingSourceProfile ラッパ) ----
    public int ProfileCount => bindingSourceProfile.Count;
    public int ProfileListPosition
    {
        get => bindingSourceProfile.Position;
        set { if (value >= 0 && value < bindingSourceProfile.Count) bindingSourceProfile.Position = value; }
    }
    public DiffractionProfile2 CurrentProfile =>
        bindingSourceProfile.Current is DataRowView v ? (DiffractionProfile2)v.Row[1] : null;
    /// <summary>261202Cl 追加: 選んでいるプロファイルが Radial (横軸が方位角 χ) か。グラフには、選んでいるプロファイルと同じ種類 (Radial か同心円積分か) のプロファイルだけを描く
    /// (χ と 2θ・d などを同じ横軸に並べない。ReciPro の便り r12 §3)</summary>
    internal bool ShowsAzimuth => CurrentProfile?.Mode == DiffractionProfileMode.Radial;
    /// <summary>261202Cl 追加: グラフに描く種類 (選んでいるプロファイルと同じ種類) か</summary>
    private bool IsShownKind(DiffractionProfile2 dp) => (dp.Mode == DiffractionProfileMode.Radial) == ShowsAzimuth;
    private bool azimuthShown; // 261202Cl 追加: 直前の描画が χ の表示だったか
    public void SetProfileChecked(int index, bool checkState)
    {
        if (index < 0 || index >= bindingSourceProfile.Count) return;
        ((DataRowView)bindingSourceProfile[index]).Row[0] = checkState;
        dataGridViewProfiles_CellClick(new object(), new DataGridViewCellEventArgs(-1, -1));
    }
    public void DeleteAllProfilesFromMacro(bool alert) => formProfile.DeleteAllProfiles(alert);
    public void DeleteProfileFromMacro(int index) => formProfile.DeleteProfiles(index);

    // ---- Profile 属性 ----
    public string SelectedProfileComment
    {
        get => formProfile.textBoxComment.Text;
        set => formProfile.textBoxComment.Text = value;
    }
    public string SelectedProfileDisplayName
    {
        get => formProfile.textBoxProfileName.Text;
        set => formProfile.textBoxProfileName.Text = value;
    }

    // ---- Crystal 表示名 (formCrystal.crystalControl.Name ラッパ) ----
    public string SelectedCrystalDisplayName
    {
        // 261124Cl 変更前: WinForms コントロールの識別子 Control.Name を読み書きしていた (マクロの PDI.Crystal.Name = "x" が結晶名を変えず、
        //   コントロール名だけが変わっていた)
        //get => formCrystal.crystalControl.Name;
        //set => formCrystal.crystalControl.Name = value;
        get => CurrentCrystal?.Name ?? ""; // 261124Cl 変更
        set // 261124Cl 変更: 選択中の結晶の名前を変え、編集欄と一覧に反映する
        {
            if (CurrentCrystal is not { } c) return;
            if (c.Reserved) return; // 261124Cl 追加: 予約結晶 (Flexible Crystal・圧力標準) は GUI と同じく改名させない (名前で予約結晶を照合しているため)
            c.Name = value;
            SetFormCrystal();
            dataGridViewCrystals.Invalidate();
        }
    }

    // ---- 260601Cl 追加: GUI 一括キャプチャ (GuiCapture / --capture) 用ヘルパー ----
    /// <summary>
    /// 260601Cl 追加: --capture (GuiCapture) 用。Main window をマニュアル代表状態にする。
    /// 起動直後の初期ダイアログを閉じ、代表プロファイル (references/FE01-03.pdi) があれば読み込み、
    /// 結晶リストから Fe2SiO4 (fayalite) を選んで回折線を描く (FE01-03 は fayalite 試料なので線がパターンと一致する)。
    /// 260626Cl 変更: 旧は「サンプルプロファイル同梱なしでグラフは空 (軸のみ)・標準物質 Au/MgO/Si をチェック」だったが、
    /// 作者指定で代表プロファイルを読み込み実測パターンで撮り、重ねる結晶も fayalite 一つだけにした。
    /// <paramref name="representativeProfilePath"/> が null/不在 (references/ は git 管理外) のときはプロファイルなし
    /// (軸のみ) で fayalite の回折線だけを描く。
    /// </summary>
    // 旧シグネチャ: internal bool PrepareCaptureRepresentativeState()  // 260626Cl: 代表プロファイルパスを default 引数で追加
    internal bool PrepareCaptureRepresentativeState(string representativeProfilePath = null)
    {
        // 起動直後の初期ダイアログ (CommonDialog) は (0,0) に出るため、--capture で (0,0) へ置いた FormMain の
        // メニュー/ツールバー左上を覆う。閉じて破棄したうえで、その下の領域を確実に再描画する (Invalidate+Update)。
        try { initialDialog?.Close(); initialDialog?.Dispose(); initialDialog = null; } catch { /* 初期ダイアログのクローズ失敗は無視 */ }
        Application.DoEvents();

        // 260626Cl 追加: 作者指定の代表プロファイル (references/FE01-03.pdi) があれば読み込み、空グラフでなく実測パターンで撮る。
        //   references/ は git 管理外のため、存在しない環境 (CI・他マシン) では path=null でプロファイルなし (軸のみ)。
        //   .pdi はプロファイルのみ復元する (結晶は含まない) ので、回折線は下の fayalite 選択で重ねる。
        if (!string.IsNullOrEmpty(representativeProfilePath))
        {
            try { readProfile(representativeProfilePath, showFormDataConverter: false); }
            catch { /* 代表プロファイル読み込み失敗は無視 (撮影は最善努力、回折線のみで撮る) */ }
        }

        // 260626Cl 変更: 作者指定で「Fe2SiO4 (fayalite) ひとつだけ」を選ぶ (FE01-03.pdi が fayalite 試料のため線がパターンと一致)。
        //   既定リストに含まれる結晶名で探すのでインデックス固定に依存しない。見つからなければ何も選ばない (撮影は最善努力)。
        //   旧 (Au/MgO/Si を複数チェック):
        //     var representative = -1;
        //     foreach (var i in new[] { 1, 5, 11 }) // 既定リストの Au, MgO, Si 付近
        //         if (i < CrystalCount) { SetCrystalChecked(i, true); if (representative < 0) representative = i; }
        //     if (representative >= 0) CrystalListPosition = representative;
        var representative = -1;
        for (int i = 0; i < CrystalCount; i++)
        {
            var name = (((DataRowView)bindingSourceCrystal[i]).Row[1] as Crystal)?.Name ?? "";
            if (name.Contains("fayalite", StringComparison.OrdinalIgnoreCase))
            {
                SetCrystalChecked(i, true);
                representative = i;
                break;
            }
        }
        if (representative >= 0)
            CrystalListPosition = representative;

        // 260726Cl 追加 (作者指定): 複数プロファイルを撮るときの見え方をキャプチャの基底として固定する。
        //   ・プロファイル間に下駄を履かせて重なりを解く。numericUpDownIncreasingPixels は指数指定
        //     (既定 10 = 2^10 = 1024) なので 9 = 2^9 = 512 にする。ValueChanged が
        //     numeriBoxIncreasingPixels → IntervalOfProfiles まで伝播させる。
        //   ・目盛線を表示して、強度・2θ が読み取れる図にする。
        try
        {
            if (numericUpDownIncreasingPixels.Value != 9m)
                numericUpDownIncreasingPixels.Value = 9m;   // 2^9 = 512
            checkBoxShowScaleLine.Checked = true;
        }
        catch { /* 撮影用の見た目調整なので失敗は無視 (撮影は最善努力) */ }

        Invalidate(true); // メニュー・ツールバーを含む全子コントロールを再描画対象にする
        Update();
        try { Draw(); } catch { /* 代表描画の失敗は無視 (撮影は最善努力) */ }
        Application.DoEvents();
        return representative >= 0;
    }

    /// <summary>
    /// 260601Cl 追加: --capture (GuiCapture) 用。FormMain が ctor 経由 (formMain) で配線して保持している
    /// 子フォーム (toolbar のツール窓 + FormMacro) を返す。これらは reflection 単独生成では formMain=null で
    /// 正しく描画されないため、配線済みインスタンスを GuiCapture へ渡して撮る。
    /// </summary>
    internal IEnumerable<Form> EnumerateCaptureDependentForms()
    {
        if (formCrystal != null) yield return formCrystal;
        if (formProfile != null) yield return formProfile;
        if (formEOS != null) yield return formEOS;
        if (formFitting != null) yield return formFitting;
        if (formSequentialAnalysis != null) yield return formSequentialAnalysis;
        if (formCellFinder != null) yield return formCellFinder;
        if (formAtomicPositionFinder != null) yield return formAtomicPositionFinder;
        if (formLPO != null) yield return formLPO;
        if (formTwoThetaCalibration != null) yield return formTwoThetaCalibration;
        if (formDataConverter != null) yield return formDataConverter;
        if (FormMacro != null) yield return FormMacro;
    }

    // ---- Profile 演算 ----
    public int ProfileOperandCount => formProfile.listBoxTwoProfiles1.Items.Count;

    public void RunProfileAverage(int[] indices, string outputName)
    {
        formProfile.radioButtonAverage.Checked = true;
        foreach (int i in indices)
            if (i >= 0 && i < formProfile.listBoxTwoProfiles1.Items.Count)
                formProfile.listBoxTwoProfiles1.SelectedIndex = i;
        if (outputName != "") formProfile.textBoxOutputFilename.Text = outputName;
        formProfile.buttonCalculate_Click(new object(), new EventArgs());
    }
    public void RunProfileAddition(int i1, int i2, string outputName)
    { formProfile.radioButtonAddition.Checked = true; runProfileArithmetic(i1, i2, outputName); }
    public void RunProfileSubtraction(int i1, int i2, string outputName)
    { formProfile.radioButtonSubtraction.Checked = true; runProfileArithmetic(i1, i2, outputName); }
    public void RunProfileMultiplication(int i1, int i2, string outputName)
    { formProfile.radioButtonMutiplication.Checked = true; runProfileArithmetic(i1, i2, outputName); }
    public void RunProfileDivision(int i1, int i2, string outputName)
    { formProfile.radioButtonDivision.Checked = true; runProfileArithmetic(i1, i2, outputName); }
    private void runProfileArithmetic(int i1, int i2, string outputName)
    {
        formProfile.radioButtonTwoProfiles.Checked = true;
        if (Math.Min(i1, i2) >= 0 && Math.Max(i1, i2) < formProfile.listBoxTwoProfiles1.Items.Count)
        {
            formProfile.listBoxTwoProfiles1.SelectedIndex = i1;
            formProfile.listBoxTwoProfiles2.SelectedIndex = i2;
            if (outputName != "") formProfile.textBoxOutputFilename.Text = outputName;
            formProfile.buttonCalculate_Click(new object(), new EventArgs());
        }
    }

    // ---- Fitting ウィンドウ ----
    public int FittingPlaneCount => formFitting.bindingSourcePlanes.Count;
    public int SelectedFittingPlaneIndex
    {
        get => formFitting.bindingSourcePlanes.Position;
        set { if (value >= 0 && value < formFitting.bindingSourcePlanes.Count) formFitting.bindingSourcePlanes.Position = value; }
    }
    public double FittingSearchRange
    {
        get => formFitting.numericBoxSearchRange.Value;
        set => formFitting.numericBoxSearchRange.Value = value;
    }
    public void ConfirmFitting(bool copyFlag) => formFitting.Confirm(copyFlag);
    public void SetFittingPlaneChecked(int index, bool checkState)
    {
        if (index < 0 || index >= formFitting.bindingSourcePlanes.Count) return;
        formFitting.TargetCrystal.Plane[index].IsFittingChecked = checkState;
        ((DataRowView)formFitting.bindingSourcePlanes[index]).Row[0] = checkState;
        formFitting.dataGridViewPlaneList_SelectionChanged(new object(), new EventArgs());
    }

    // ---- Sequential Analysis ----
    public string SequentialDirectory
    {
        get => formSequentialAnalysis.textBoxDirectory.Text;
        set => formSequentialAnalysis.textBoxDirectory.Text = value;
    }
    //public void RunSequentialAnalysis() => formSequentialAnalysis.buttonExecute.PerformClick(); // 261201Cl 変更前: 実行できなかったときも、前回の表が今回の結果として読めた
    public void RunSequentialAnalysis() // 261201Cl 変更: 実行できなかったときは、マクロをそこで止める
    {
        formSequentialAnalysis.Completed = false;
        formSequentialAnalysis.buttonExecute.PerformClick();
        if (!formSequentialAnalysis.Completed)
            throw new InvalidOperationException("The sequential analysis was not completed.");
    }
    public string GetSequentialCsv(int index) => formSequentialAnalysis.GetText(true, index);

    public bool SeqAutoSaveTwoTheta      { get => formSequentialAnalysis.checkBoxAutoSaveTwoTheta.Checked; set => formSequentialAnalysis.checkBoxAutoSaveTwoTheta.Checked = value; }
    public bool SeqAutoSaveD             { get => formSequentialAnalysis.checkBoxAutoSaveD.Checked;        set => formSequentialAnalysis.checkBoxAutoSaveD.Checked        = value; }
    public bool SeqAutoSaveFWHM          { get => formSequentialAnalysis.checkBoxAutoSaveFWHM.Checked;     set => formSequentialAnalysis.checkBoxAutoSaveFWHM.Checked     = value; }
    public bool SeqAutoSaveIntensity     { get => formSequentialAnalysis.checkBoxAutoSaveInt.Checked;      set => formSequentialAnalysis.checkBoxAutoSaveInt.Checked      = value; }
    public bool SeqAutoSaveCellConstants { get => formSequentialAnalysis.checkBoxAutoSaveCell.Checked;     set => formSequentialAnalysis.checkBoxAutoSaveCell.Checked     = value; }
    public bool SeqAutoSavePressure      { get => formSequentialAnalysis.checkBoxAutoSavePressure.Checked; set => formSequentialAnalysis.checkBoxAutoSavePressure.Checked = value; }
    public bool SeqAutoSaveSingh         { get => formSequentialAnalysis.checkBoxAutoSaveSingh.Checked;    set => formSequentialAnalysis.checkBoxAutoSaveSingh.Checked    = value; }

    #endregion

    #region フィールド
    public bool IsBgPtSelected = false;
    public int SelectedBgPtIndex = -1;
    public int SelectedProfileIndex = -1;

    public bool IsSkipTextBoxChange = false;

    Point OriginPos = new(40, 24); //原点の位置
    public float IntervalOfProfiles = 0;
    public float HeightOfBottomPeaks = 0;
    public float BottomMargin = 0;

    public DataGridViewCellStyle cellStyle1 = new();
    public DataGridViewCellStyle cellStyle2 = new();
    public DataGridViewCellStyle cellStyleBlink = new();

    public bool IsLoaded = false;
    private IntPtr NextHandle;
    private const int WM_DRAWCLIPBOARD = 0x0308;

    private const int WM_CHANGECBCHAIN = 0x030D;
    [DllImport("user32")]
    public static extern IntPtr SetClipboardViewer(IntPtr hWndNewViewer);
    [DllImport("user32")]
    public static extern bool ChangeClipboardChain(IntPtr hWndRemove, IntPtr hWndNewNext);
    [DllImport("user32", CharSet = CharSet.Auto)]
    public extern static int SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

    private PrintDocument printDocument;
    private PrintPreviewDialog printPreviewDialog;

    private Macro macro;
    readonly IProgress<(long, long, long, string)> ip;//IReport

    public string UserAppDataPath = new DirectoryInfo(Application.UserAppDataPath).Parent.FullName + @"\";


    #endregion

    #region クリップボードおよびディレクトリの監視
    /// <summary>261201Cl 追加: 逐次解析の間に届いたもの (解析の対象が途中で入れ替わらないように、終わってから処理する)</summary>
    private readonly Queue<(byte[] Bytes, byte[] MacroTrigger)> clipboardQueue = new();

    private bool receiving; // 261201Cl 追加: 届いたものを処理している途中か (途中で次が届いても、混ざらないように順に処理する)

    /// <summary>261201Cl 追加: 届いたものを、届いた順に 1 つずつ処理する。逐次解析の間は処理しない (解析が終わったときに呼ばれる)</summary>
    internal void ProcessClipboardQueue()
    {
        while (clipboardQueue.Count > 0 && !receiving && formSequentialAnalysis is not { Running: true } && !IsDisposed)
        {
            var (bytes, macroTrigger) = clipboardQueue.Dequeue();
            receiving = macroTrigger == null; // マクロは長く動くことがあるので、その間に届いたものも受け取る
            try { ApplyClipboard(bytes, macroTrigger); }
            catch { MessageBox.Show(PdiText.ClipboardFail); }
            finally { receiving = false; }
        }
    }

    /// <summary>261201Cl 追加 (WndProc から分けた): クリップボードで届いた、プロファイル・結晶 (bytes) かマクロの実行の指示 (macroTrigger) を処理する</summary>
    private void ReceiveClipboard(byte[] bytes, byte[] macroTrigger)
    {
        clipboardQueue.Enqueue((bytes, macroTrigger));
        ProcessClipboardQueue();
    }

    private void ApplyClipboard(byte[] bytes, byte[] macroTrigger)
    {
        if (bytes != null)
        {
            //先頭バイトで判定
            //DiffractionProfile2[]配列の時
            if (bytes[0] == DiffractionProfile2.ID)
            {
                var dp = MemoryPackEx.Deserialize<DiffractionProfile2[]>(bytes[1..]);

                if (dp != null && dp.Length >= 1)
                {
                    if (dp[0].Name != null && dp[0].Name.EndsWith("whole"))
                    {
                        radioButtonMultiProfileMode.Checked = false;
                        radioButtonMultiProfileMode_CheckChanged(new object(), new EventArgs());
                        AddProfileToCheckedListBox(dp[0], true, true);
                        radioButtonMultiProfileMode.Checked = true;
                        radioButtonMultiProfileMode_CheckChanged(new object(), new EventArgs());
                        for (int i = 1; i < dp.Length; i++)
                            AddProfileToCheckedListBox(dp[i], false, true);
                        bindingSourceProfile.Position = 0;
                    }
                    else
                    {
                        if (dp.Length == 1)
                            AddProfileToCheckedListBox(dp[0], true, true);
                        else
                        {
                            skipAxisPropertyChangedEvent = true;
                            try // 261201Cl 追加: 途中で例外になっても、軸の変更のイベントを止めたままにしない
                            {
                                for (int i = 0; i < dp.Length - 1; i++)
                                    AddProfileToCheckedListBox(dp[i], false, false);
                            }
                            finally { skipAxisPropertyChangedEvent = false; }
                            AddProfileToCheckedListBox(dp[^1], false, true);
                            horizontalAxisUserControl_AxisPropertyChanged();
                        }
                    }
                }

            }
            //Crystal2クラスの時
            //else if (bytes[0] == Crystal2.ID && formCrystal.Visible)
            // 261111Cl 変更: 自分 (CrystalControl の「他のソフトへ送る」/原子位置検索) が送った結晶を受け取って置き換えない (ReciPro の 261105Cl 監査 #23 と同じ)
            else if (bytes[0] == Crystal2.ID && formCrystal.Visible
                && !(CrystalControl.LastSentToClipboard is { } sentByControl && bytes.AsSpan().SequenceEqual(sentByControl))
                && !(FormAtomicPositionFinder.LastSentToClipboard is { } sentByFinder && bytes.AsSpan().SequenceEqual(sentByFinder)))
            {
                //var c2 = Crystal2.Deserialize(bytes[1..]); // 261202Cl 変更前
                //formCrystal.crystalControl.Crystal = Crystal2.GetCrystal(c2);
                if (Crystal2.Deserialize(bytes[1..]) is { } c2 && Crystal2.GetCrystal(c2) is { } received) // 261202Cl 変更: 版の違う相手が送った結晶は読めない (null)
                    formCrystal.crystalControl.Crystal = received;
            }
        }
        else
        {
            var trigger = macroTrigger != null ? MacroTrigger.Deserialize(macroTrigger) : null;

            if (trigger != null && trigger.Target == "PDI")
            {
                macro.Obj = trigger.Obj;
                FormMacro.Visible = true;
                if (string.IsNullOrEmpty(trigger.MacroName))
                    FormMacro.RunMacro(trigger.Debug);
                else
                    FormMacro.RunMacroName(trigger.MacroName, trigger.Debug);
            }
        }
    }

    protected override void WndProc(ref Message msg)
    {
        switch (msg.Msg)
        {
            case WM_DRAWCLIPBOARD:

                using (var mutex = new Mutex(false, "PDIndexer"))
                {
                    if (mutex.WaitOne(5000, false))
                    {
                        try
                        {
                            // 261201Cl 変更: 受け取ったものの処理を ReceiveClipboard に分けた (逐次解析の間に届いたものは、終わってから処理する)
                            var data = Clipboard.GetDataObject();
                            if (data.GetDataPresent(typeof(byte[])))
                                ReceiveClipboard((byte[])data.GetData(typeof(byte[])), null);
                            // 260414Cl MacroTrigger 受信
                            // 旧版: (MacroTrigger)Clipboard.GetData(typeof(MacroTrigger)) で
                            //       直接インスタンスを受け取っていたが、.NET 9 以降は
                            //       BinaryFormatter 廃止によりサイレント失敗していた。
                            // 新版: MacroTrigger は DataObject 派生になり、コンストラクタ内で
                            //       自身を JSON シリアライズして byte[] として登録する。
                            //       受信側は byte[] を取り出して Deserialize で復元する。
                            //       IPAnalyzer 側の送信コードは無変更のまま動作する。
                            else if (data.GetDataPresent(typeof(MacroTrigger)))
                                ReceiveClipboard(null, data.GetData(typeof(MacroTrigger)) as byte[]);
                            else if ((Clipboard.GetDataObject()).GetDataPresent(typeof(string)))
                            {
                                if ((string)Clipboard.GetDataObject().GetData(typeof(string)) == "IPAnalyzer")
                                    resetClipboardViewer();
                            }
                        }
                        catch { MessageBox.Show(PdiText.ClipboardFail); } //260625Cl 多言語化: 旧 "Failed to read clipboard information. Sorry."
                        finally { mutex.ReleaseMutex(); }

                        if (NextHandle != IntPtr.Zero) //260712Cl IntPtr.Zero 比較
                            SendMessage(NextHandle, msg.Msg, msg.WParam, msg.LParam);
                    }
                    else//mutexを取るのに失敗していたら
                    {
                        resetClipboardViewer();
                    }
                    mutex.Close();
                }
                break;

            case WM_CHANGECBCHAIN:
                if (msg.WParam == NextHandle)
                    NextHandle = (IntPtr)msg.LParam;
                else if (NextHandle != IntPtr.Zero) //260712Cl IntPtr.Zero 比較
                    SendMessage(NextHandle, msg.Msg, msg.WParam, msg.LParam);
                break;
        }
        base.WndProc(ref msg);
    }

    //ファイル更新監視ウォッチャー
    FileSystemWatcher watcher;
    // 261124Cl 変更前: 1 つ目のファイルを読む間 (ロック解除待ち最大 30 秒 + 読み込み) 監視を止めていたので、その間に届いたファイルを取りこぼしていた。
    //   また、イベントはスレッドプールで発火するのに、そのまま readProfile (UI 操作) を呼んでいた。監視を OFF にしても最後に true へ戻していた
    //void watcher_Created(object sender, System.IO.FileSystemEventArgs e)
    //{
    //    //if (e.FullPath.EndsWith("pdi"))
    //    // 261111Cl 変更: IPAnalyzer の現行の出力 .pdi2 を無視していた → .pdi と .pdi2 の両方 (大文字小文字は区別しない)
    //    if (e.FullPath.EndsWith(".pdi", StringComparison.OrdinalIgnoreCase) || e.FullPath.EndsWith(".pdi2", StringComparison.OrdinalIgnoreCase))
    //    {
    //        watcher.EnableRaisingEvents = false;
    //        //do
    //        //{
    //        //    try
    //        //    {
    //        //        var fs = File.Open(e.FullPath, FileMode.Open);
    //        //        fs.Close();
    //        //        break;
    //        //    }
    //        //    catch { Thread.Sleep(100); }
    //        //}
    //        //while (true);
    //        // 261111Cl 変更: 書き込み側のロック解除待ちが無限ポーリングだった → 上限 30 秒。開けなければ読み込まずに監視へ戻る
    //        var unlocked = false;
    //        var waitWatch = Stopwatch.StartNew();
    //        while (!unlocked && waitWatch.ElapsedMilliseconds < 30000)
    //        {
    //            try
    //            {
    //                using (File.Open(e.FullPath, FileMode.Open)) { }
    //                unlocked = true;
    //            }
    //            catch { Thread.Sleep(100); }
    //        }

    //        //readProfile(e.FullPath);
    //        if (unlocked) // 261111Cl
    //            readProfile(e.FullPath);
    //        watcher.EnableRaisingEvents = true;
    //    }
    //}

    // 261124Cl 変更: 監視は止めずに、新しいファイルのパスを重複なしのキューに積み、UI スレッドで 1 つずつ読む
    readonly Queue<string> watchQueue = new();
    readonly HashSet<string> watchPending = new(StringComparer.OrdinalIgnoreCase);
    bool watchProcessing;

    void watcher_Created(object sender, System.IO.FileSystemEventArgs e)
    {
        if (!e.FullPath.EndsWith(".pdi", StringComparison.OrdinalIgnoreCase) && !e.FullPath.EndsWith(".pdi2", StringComparison.OrdinalIgnoreCase))
            return;
        lock (watchQueue)
        {
            if (!watchPending.Add(e.FullPath)) return;
            watchQueue.Enqueue(e.FullPath);
            if (watchProcessing) return;
            watchProcessing = true;
        }
        BeginInvoke(new Action(ProcessWatchQueue));
    }

    // 261124Cl 追加: キューのファイルを順に読む (UI スレッド)。書き込み側のロックが外れるのを最大 30 秒待つ (待つ間も UI は止めない)
    async void ProcessWatchQueue()
    {
        while (true)
        {
            string path;
            lock (watchQueue)
            {
                if (watchQueue.Count == 0) { watchProcessing = false; return; }
                path = watchQueue.Dequeue();
            }
            var unlocked = false;
            var waitWatch = Stopwatch.StartNew();
            while (!unlocked && waitWatch.ElapsedMilliseconds < 30000)
            {
                try
                {
                    using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)) { } // 読み取りで開く (読み取り専用のファイルでも待たない)
                    unlocked = true;
                }
                catch (FileNotFoundException) { break; }
                catch (DirectoryNotFoundException) { break; }
                catch { await Task.Delay(100); }
            }
            while (formSequentialAnalysis is { Running: true }) await Task.Delay(200); // 261201Cl 追加: 逐次解析の間は一覧を変えない (終わってから読む)
            lock (watchQueue) watchPending.Remove(path);
            if (unlocked && watchReadANewProfileToolStripMenuItem.Checked)
            {
                try { readProfile(path); }
                catch { }
            }
        }
    }
    #endregion

    #region コンストラクタ、ロード、クローズ
    public FormMain()
    {
        //var x = "10,25/5,5/9".ToDouble(); // 261111Cl コメントアウト: デバッグの残骸 (結果は未使用)

        //カルチャーを決めるため、レジストリ読込
        if (!DesignMode)
        {
            var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey("Software\\Crystallography\\PDIndexer");
            //try // 261201Cl 変更前: 版が無い・読めないだけで、マクロや装置の係数も含めて設定をすべて消していた
            //{
            //    if (4440 > Convert.ToInt32(key.GetValue("Version", "0"))) //260712Cl no-op Replace 除去
            //        ClearRegistry();
            //}
            //catch { ClearRegistry(); }
            // 261201Cl 変更: 消すのは、4440 より前の版と分かるときだけ。消す前に写しを PDIndexer_backup に残す。版が無い・読めないときは、読める値をそのまま使う
            // 写しを取れなかったときは消さない
            object savedVersion = null;
            try { savedVersion = key?.GetValue("Version"); } catch { }
            if (int.TryParse(savedVersion?.ToString(), out var version) && version < 4440)
            {
                if (BackupRegistry()) ClearRegistry();
                else suppressRegistrySave = true; // 終了時にも上書きせず、次の起動でもう一度写しを取る
            }
            Registry(Reg.Mode.Read);
        }

        InitializeComponent();
        HelpPage = "1-main-window"; //260604Cl 追加: F1で該当オンラインマニュアルを開く

        //260604Cl 追加: F1オンラインヘルプのURL解決ロジックを登録 (起動時に1回)。Controls側フォームはPDIndexer固有のURLを知らないため、ここで組み立てる (ReciProと同方針)。
        FormBase.HelpUrlResolver = f =>
        {
            // 260625Cl 変更: ja/en 二値から、マニュアル整備済み言語の gating (HelpCulture()) 経由の多言語対応へ (Phase 0)。
            //   260625Cl: Pages を mkdocs-static-i18n 化し default locale (en) をサイトルートへ出したため、en だけ接頭辞なし。
            //     旧 /en/<page>/ は docs/hooks/legacy_en_redirects.py の stub でルートへ転送される。ja は /ja/、将来言語は /<lang>/。
            //   現状 manualReadyCultures={en,ja} なので他言語は当面 en マニュアル(ルート)へ落ちる (261124Cl 注: 11 言語すべてに更新済み)
            //   (各言語 Pages を整備したら manualReadyCultures に追加するだけで点灯する)。
            //   旧: var lang = Thread.CurrentThread.CurrentUICulture.Name == "ja" ? "ja" : "en";
            var lang = HelpCulture();
            var prefix = lang == "en" ? "" : lang + "/";   // en はルート出力なので接頭辞なし
            return string.IsNullOrEmpty(f.HelpPage)
                ? $"https://seto77.github.io/PDIndexer/{prefix}"
                : $"https://seto77.github.io/PDIndexer/{prefix}{f.HelpPage}/";
        };

        if (DesignMode) return;

        //MainWindowの場所を読み込むため (InitializeComponentの後にに読み込む)
        Registry(Reg.Mode.Read);

        stopwatch.Start();

        ip = new Progress<(long, long, long, string)>(o => reportProgress(o));//IReport

        setScale();

        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dataGridViewCrystals, true, null);
        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dataGridViewProfiles, true, null);
    }

    //メインがロードされたときに実行
    /// <summary>261201Cl 追加: 起動時に結晶リスト (default.xml) を読めず、写しも残せなかったとき true。終了時の自動保存で元のファイルを上書きしない</summary>
    private bool suppressCrystalListAutoSave;

    private void FormMain_Load(object sender, System.EventArgs e)
    {
        if (DesignMode) return;

        // 260625Cl 変更: en/ja 二択固定のチェックから、SupportedCultures.All 駆動の動的メニュー生成へ (多言語化 Phase 0、ReciPro と同方式)。
        //   旧: englishToolStripMenuItem.Checked = ...!= "ja"; japaneseToolStripMenuItem.Checked = ...== "ja";
        PopulateLanguageMenu();
        UpdateLanguageMenuChecks(Crystallography.SupportedCultures.Current.Name);

        //260602Cl 追加 Portable-Zip版は実行フォルダに README-PORTABLE.txt を同梱する (MSI版には無い)。
        //この場合インストーラ(MSI)による更新が成立しないため、Updateメニューを非表示にする。
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "README-PORTABLE.txt")))
            programUpdatesToolStripMenuItem.Visible = false;

        initialDialog = new Crystallography.Controls.CommonDialog()
        {
            Owner = this,
            DialogMode = Crystallography.Controls.CommonDialog.DialogModeEnum.Initialize,
            VersionAndDate = Version.VersionAndDate,
            Hint = Version.HintEn,
            Software = Version.Software,
            History = Version.History,

            Location = new Point(this.Location.X, this.Location.Y),
            Width = 580,
        };

        if (!GuiCapture.IsCapturing) // 260601Cl: --capture 中は初期ダイアログを表示しない (FormMain 左上のメニュー/ツールバーを覆わないため)
            initialDialog.Show();
        Application.DoEvents();

        initialDialog.Text = "Now Loading... Initializing 'Profile Parameter' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.1);
        formProfile = new FormProfileSetting { formMain = this, Visible = false, Owner = this };


        initialDialog.Text = "Now Loading... Initializing 'Crystal Parameter' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.25);
        formCrystal = new FormCrystal { formMain = this, Visible = false, Owner = this };


        initialDialog.Text = "Now Loading... Initializing 'Equation of States' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.4);

        formEOS = new FormEOS { formMain = this, Visible = false, Owner = this };
        formEOS.numericalTextBox_ValueChanged(new object(), new EventArgs());

        initialDialog.Text = "Now Loading... Initializing 'Peak Fitting' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.45);

        formFitting = new FormFitting { formMain = this, Opacity = 0, Visible = true, Owner = this };
        formFitting.Visible = false;
        formFitting.Opacity = 1;

        initialDialog.Text = "Now Loading... Initializing 'LPO' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.55);
        formLPO = new FormLPO { formMain = this, Visible = false, Owner = this };

        initialDialog.Text = "Now Loading... Initializing 'Cell Finder' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.65);
        formCellFinder = new FormCellFinder { formMain = this, Visible = false, Owner = this };

        initialDialog.Text = "Now Loading... Initializing 'Atomic Position Finder' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.75);
        formAtomicPositionFinder = new FormAtomicPositionFinder { formMain = this, Visible = false, Owner = this };

        initialDialog.Text = "Now Loading... Initializing 'Sequential Analysis' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.85);
        formSequentialAnalysis = new FormSequentialAnalysis { formMain = this, Visible = false, Owner = this };

        initialDialog.Text = "Now Loading... Initializing '2θ calibration' form.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.87);
        formTwoThetaCalibration = new FormTwoThetaCalibration { formMain = this, Visible = false, Owner = this };

        toolStripButtonPhaseFinder.Text = PhaseFinderText.ToolStrip; // 261201Cl 追加
        toolStripButtonPhaseFinder.ToolTipText = PhaseFinderText.ToolStripTip;
        formPhaseFinder = new FormPhaseFinder { formMain = this, Visible = false, Owner = this }; // 261201Cl 追加 (試作)


        initialDialog.Text = "Now Loading... Initializing 'Data Converter' form.";
        formDataConverter = new FormDataConverter();

        initialDialog.Text = "Now Loading... Initializing macro functions.";
        macro = new Macro(this);
        FormMacro = new FormMacro(Python.CreateEngine(), macro) { Visible = false };
        FormMacro.HelpPage = "8-macro"; //260604Cl 追加: Controls側マクロフォームにヘルプを設定

        this.Text = $"PDIndexer   {Version.VersionAndDate}"; //260712Cl 文字列補間
#if DEBUG
        this.Text += "(debug)";
#endif

        initialDialog.Text = "Now Loading... Reading default crystal lists.";
        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 0.90);

        //ユーザーパスにxmlファイルをコピー
        var appPath = Path.GetDirectoryName(Assembly.GetEntryAssembly().Location) + @"\";
        try // 261201Cl 追加: 置き換えられなくても起動は続ける
        {
            if (File.Exists(appPath + "default.xml"))
                File.Copy(appPath + "default.xml", UserAppDataPath + "initial.xml", true);
        }
        catch { }
        // 261201Cl 追加: 読めない default.xml を初期の一覧で置き換える (下の Copy・終了時の自動保存) 前に、写しを残す。残せたら (残す中身が無いときも) true
        string unreadableListBackup = null;
        bool backupDefaultXml()
        {
            if (unreadableListBackup != null) return true; // 1 回の起動で残すのは、最初の中身だけ
            try
            {
                var info = new FileInfo(UserAppDataPath + "default.xml");
                if (!info.Exists || info.Length == 0) return true;
                if (info.Length <= 10_000_000) // 同じ中身の写しがあれば、増やさない
                {
                    var bytes = File.ReadAllBytes(info.FullName);
                    foreach (var f in Directory.GetFiles(UserAppDataPath, "default_unreadable_*.xml"))
                        if (new FileInfo(f).Length == bytes.Length && File.ReadAllBytes(f).AsSpan().SequenceEqual(bytes))
                        {
                            unreadableListBackup = f;
                            return true;
                        }
                }
                var name = $"{UserAppDataPath}default_unreadable_{DateTime.Now:yyyyMMddHHmmss}";
                var backup = name + ".xml";
                for (int n = 2; File.Exists(backup); n++)
                    backup = $"{name}_{n}.xml";
                if (info.Length > 10_000_000) // 大きすぎるもの (読み込みの上限を超えるもの) は、写さずに名前を変える (毎回写して容量を使わない)
                    File.Move(info.FullName, backup);
                else
                    File.Copy(info.FullName, backup, false);
                unreadableListBackup = backup;
                return true;
            }
            catch { return false; }
        }
        bool isShort() => !File.Exists(UserAppDataPath + "default.xml") || new FileInfo(UserAppDataPath + "default.xml").Length < 200; // 261201Cl 追加
        if (isShort())
        {
            //File.Copy(appPath + "default.xml", UserAppDataPath + "default.xml", true); // 261201Cl 変更前: 短いファイルを、写しの有無にかかわらず上書きしていた
            // 261201Cl 変更: 写しを残せないときは、元のファイルに触らない (終了時の自動保存もしない)
            try
            {
                if (backupDefaultXml())
                    File.Copy(appPath + "default.xml", UserAppDataPath + "default.xml", true);
                else
                    suppressCrystalListAutoSave = true;
            }
            catch { } // 読み取り専用などで置き換えられなくても、起動は続ける (下で初期の一覧を読む)
        }

        if (File.Exists(UserAppDataPath + "PDIndexerSetup.msi")) //260712Cl バグ修正: 旧 !File.Exists (条件反転で「存在しない時だけ削除」=デッドコード。残留インストーラが削除されなかった)
            File.Delete(UserAppDataPath + "PDIndexerSetup.msi");

        //StdDbをコピー
        //try { File.Copy(appPath + "AMCSD.cdb3", UserAppDataPath + "AMCSD.cdb3", true); } // 261201Cl try を追加: 写せなくても起動は続ける // 261202Cl 変更前
        try { File.Copy(appPath + "AMCSD.cdb4", UserAppDataPath + "AMCSD.cdb4", true); } // 261202Cl 変更 (cdb4)
        catch { }

        //UserAppDataPathに空フォルダがあったら削除
        foreach (var dir in Directory.GetDirectories(UserAppDataPath))
            if (!Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);


        //結晶ファイル読み込み
        // 261201Cl 追加: 自動保存の設定は Registry(Read) (この後) で復元されるので、どちらのファイルを読むかを決める前に、この値だけ先に復元する
        using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey("Software\\Crystallography\\PDIndexer"))
            if (key != null)
                Reg.RW(key, Reg.Mode.Read, () => automaticallySaveTheCrystalListToolStripMenuItem.Checked);
        bool autoSave = automaticallySaveTheCrystalListToolStripMenuItem.Checked; // 261201Cl 追加
        //try // 261201Cl 変更前
        //{
        //    if (autoSave)
        //        readCrystal(UserAppDataPath + "default.Xml", false, true);
        //    else
        //        readCrystal(UserAppDataPath + "initial.Xml", false, true);
        //
        //    if (bindingSourceCrystal.Count is 0) //260317Cl == 0 → is 0
        //        readCrystal(UserAppDataPath + "initial.Xml", false, true);
        //}
        //catch
        //{
        //    readCrystal(UserAppDataPath + "initial.Xml", false, true);
        //}
        // 261201Cl 変更: 保存された一覧を読めないときは、写しを残してから初期の一覧を読む。写しを残せなければ、終了時の自動保存で元のファイルを上書きしない
        bool tryRead(string name)
        {
            try { readCrystal(UserAppDataPath + name, false, true); return bindingSourceCrystal.Count > 0; }
            catch { return false; }
        }
        var listRead = tryRead(autoSave ? "default.Xml" : "initial.Xml");
        if (!listRead && autoSave)
        {
            if (!backupDefaultXml()) suppressCrystalListAutoSave = true;
            tryRead("initial.Xml");
        }
        if ((unreadableListBackup != null || suppressCrystalListAutoSave || bindingSourceCrystal.Count == 0) && !GuiCapture.IsCapturing)
            MessageBox.Show((bindingSourceCrystal.Count > 0
                ? Crystallography.Localization.Loc(en: "The saved crystal list could not be read, so the initial list was loaded.", ja: "保存された結晶リストを読めなかったので、初期の結晶リストを読み込みました。",
                    de: "Die gespeicherte Kristallliste konnte nicht gelesen werden, daher wurde die Anfangsliste geladen.", fr: "La liste des cristaux enregistrée n'a pas pu être lue ; la liste initiale a été chargée.", es: "No se pudo leer la lista de cristales guardada, por lo que se cargó la lista inicial.",
                    pt: "Não foi possível ler a lista de cristais salva, portanto a lista inicial foi carregada.", it: "Impossibile leggere l'elenco dei cristalli salvato: è stato caricato l'elenco iniziale.", ru: "Не удалось прочитать сохранённый список кристаллов, поэтому загружен исходный список.",
                    zhHans: "无法读取已保存的晶体列表，已加载初始列表。", zhHant: "無法讀取已儲存的結晶清單，已載入初始清單。", ko: "저장된 결정 목록을 읽을 수 없어 초기 목록을 불러왔습니다.")
                : Crystallography.Localization.Loc(en: "The saved crystal list could not be read, and the initial list could not be read either.", ja: "保存された結晶リストを読めなかったので、初期の結晶リストを読み込もうとしましたが、それも読めませんでした。",
                    de: "Weder die gespeicherte Kristallliste noch die Anfangsliste konnte gelesen werden.", fr: "Ni la liste des cristaux enregistrée ni la liste initiale n'ont pu être lues.", es: "No se pudo leer la lista de cristales guardada ni la lista inicial.",
                    pt: "Não foi possível ler a lista de cristais salva nem a lista inicial.", it: "Impossibile leggere sia l'elenco dei cristalli salvato sia l'elenco iniziale.", ru: "Не удалось прочитать ни сохранённый список кристаллов, ни исходный список.",
                    zhHans: "已保存的晶体列表和初始列表均无法读取。", zhHant: "已儲存的結晶清單與初始清單均無法讀取。", ko: "저장된 결정 목록과 초기 목록을 모두 읽을 수 없습니다."))
                + "\n" + (unreadableListBackup != null
                ? Crystallography.Localization.Loc(en: "The original file was kept as:", ja: "元のファイルは、次の名前で残してあります。",
                    de: "Die ursprüngliche Datei wurde aufbewahrt als:", fr: "Le fichier d'origine a été conservé sous :", es: "El archivo original se conservó como:",
                    pt: "O arquivo original foi mantido como:", it: "Il file originale è stato conservato come:", ru: "Исходный файл сохранён как:",
                    zhHans: "原文件已保留为:", zhHant: "原檔案已保留為:", ko: "원래 파일은 다음 이름으로 남겨 두었습니다:") + "\n" + unreadableListBackup
                : !suppressCrystalListAutoSave ? ""
                : Crystallography.Localization.Loc(en: "The original file could not be copied, so it is left as it is, and the crystal list will not be saved automatically when PDIndexer is closed.", ja: "元のファイルの写しを残せなかったので、元のファイルはそのままにし、終了時の結晶リストの自動保存は行いません。",
                    de: "Die ursprüngliche Datei konnte nicht kopiert werden und bleibt unverändert; die Kristallliste wird beim Schließen nicht automatisch gespeichert.", fr: "Le fichier d'origine n'a pas pu être copié ; il est laissé tel quel et la liste des cristaux ne sera pas enregistrée automatiquement à la fermeture.", es: "No se pudo copiar el archivo original, por lo que se deja como está, y la lista de cristales no se guardará automáticamente al cerrar PDIndexer.",
                    pt: "Não foi possível copiar o arquivo original, portanto ele foi mantido, e a lista de cristais não será salva automaticamente ao fechar o PDIndexer.", it: "Non è stato possibile copiare il file originale, che resta invariato; l'elenco dei cristalli non verrà salvato automaticamente alla chiusura.", ru: "Исходный файл не удалось скопировать, поэтому он оставлен без изменений, и список кристаллов не будет сохраняться автоматически при закрытии.",
                    zhHans: "无法复制原文件，因此保持原样，关闭 PDIndexer 时不会自动保存晶体列表。", zhHant: "無法複製原檔案，因此保持原樣，關閉 PDIndexer 時不會自動儲存結晶清單。", ko: "원래 파일을 복사할 수 없어 그대로 두며, PDIndexer를 닫을 때 결정 목록을 자동으로 저장하지 않습니다.")),
                "PDIndexer", MessageBoxButtons.OK, MessageBoxIcon.Warning);


        initialDialog.Text = "Now Loading... Binding dataset between forms.";
        //formCrystalとの連携
        formCrystal.dataSet = this.dataSet;
        formCrystal.bindingSource = this.bindingSourceCrystal;
        formCrystal.bindingSource.DataSource = this.dataSet;
        formCrystal.bindingSource.DataMember = "DataTableCrystal";
        formCrystal.dataGridViewCrystal.DataSource = this.bindingSourceCrystal;

        //formProfileとの連携
        formProfile.dataSetProfile = this.dataSet;
        formProfile.bindingSourceProfile = this.bindingSourceProfile;
        formProfile.bindingSourceProfile.DataSource = this.dataSet;
        formProfile.bindingSourceProfile.DataMember = "DataTableProfile";
        formProfile.dataGridViewProfile.DataSource = this.bindingSourceProfile;
        formProfile.comboBoxBackgroundReferrence.DataSource = this.dataSet;
        formProfile.bindingSourceProfile.ListChanged += formProfile.bindingSource_ListChanged; //260317Cl new ListChangedEventHandler() → メソッドグループ
        formProfile.bindingSourceProfile.CurrentChanged += formProfile.bindingSource_CurrentChanged; //260317Cl new EventHandler() → メソッドグループ

        //formFittingとの連携
        formFitting.dataSet = this.dataSet;
        formFitting.bindingSourceCrystals = this.bindingSourceCrystal;
        formFitting.bindingSourceCrystals.DataSource = this.dataSet;
        formFitting.bindingSourceCrystals.DataMember = "DataTableCrystal";
        formFitting.dataGridViewCrystals.DataSource = this.bindingSourceCrystal;

        formFitting.bindingSourcePlanes.DataSource = this.dataSet;
        formFitting.bindingSourcePlanes.DataMember = "DataTablePeakFitting";
        formFitting.dataGridViewPlaneList.DataSource = formFitting.bindingSourcePlanes;


        //dataGridViewの色の設定
        cellStyle1.BackColor = Color.LightBlue;
        cellStyle2.BackColor = Color.LightPink;
        cellStyleBlink.BackColor = Color.White;


        initialDialog.Text = "Now Loading... Initializing file system watcher.";
        //ファイル更新監視
        watcher = new FileSystemWatcher { IncludeSubdirectories = true };
        watcher.Created += watcher_Created; //260712Cl メソッドグループ
        watcher.Path = "";
        watcher.EnableRaisingEvents = false;

        initialDialog.progressBar.Value = (int)(initialDialog.progressBar.Maximum * 1.0);

        //SetRangeTextBox();

        initialDialog.Text = "Now Loading... Generating 'ReadMe.txt'.";

        initialDialog.Text = "Now Loading... Initializing print function.";
        //プリント関係  
        printDocument = new PrintDocument(); //260712Cl フル修飾除去
        printDocument.PrintPage += pd_PrintPage; //260712Cl メソッドグループ

        // PrintPreviewDialogオブジェクトの生成
        printPreviewDialog = new PrintPreviewDialog { Document = printDocument };

        initialDialog.Text = "Now Loading... Starting clipboard wather.";
        //クリップボード監視
        NextHandle = SetClipboardViewer(this.Handle);

        initialDialog.Text = "Now Loading... Bringing the main form to front.";
        pictureBoxMain.BringToFront();

        initialDialog.Text = "Now Loading... Reading registry.";
        Registry(Reg.Mode.Read);

        numericBoxUpperX.Value = 30;

        initialDialog.Text = "Now Loading... Reading registry.";
        if (dataGridViewCrystals.Columns.Count > 0)
        {
            //dataGridViewCrystals_CellMouseClick(new object(), 
            //    new DataGridViewCellMouseEventArgs(1, 2, 0, 0,new MouseEventArgs(MouseButtons.Left,1,0,0,0)));
            //dataGridViewCrystals_CellContentClick(new object(), new DataGridViewCellEventArgs(1, 2));
        }

        //unrolled image関連
        comboBoxGradient.SelectedIndex = 1;
        comboBoxScale1.SelectedIndex = 1;
        comboBoxScale2.SelectedIndex = 0;

        initialDialog.Text = "Now Loading... Trying dummy mouse operation.";
        initialDialog.Text = PdiText.InitFinished; //260625Cl 多言語化(永続表示する完了メッセージ)
        if (initialDialog.AutomaticallyClose)
            initialDialog.Visible = false;

        toolStripStatusLabelCalcTime.Text = string.Format(PdiText.InitLoadTime, stopwatch.ElapsedMilliseconds); //260625Cl 多言語化

        if ((suppressRegistrySave || suppressMacroSave) && !GuiCapture.IsCapturing) // 261201Cl 追加
            MessageBox.Show(suppressRegistrySave
                ? Crystallography.Localization.Loc(
                    en: "The settings of the older version could not be backed up, so they are left as they are. The settings will not be saved when PDIndexer is closed.",
                    ja: "古い版の設定の写しを残せなかったので、元の設定をそのままにします。終了時に設定は保存されません。",
                    de: "Die Einstellungen der älteren Version konnten nicht gesichert werden und bleiben unverändert. Beim Schließen von PDIndexer werden keine Einstellungen gespeichert.", fr: "Les réglages de l'ancienne version n'ont pas pu être sauvegardés ; ils sont laissés tels quels. Les réglages ne seront pas enregistrés à la fermeture de PDIndexer.", es: "No se pudo hacer copia de la configuración de la versión anterior, por lo que se deja como está. La configuración no se guardará al cerrar PDIndexer.",
                    pt: "Não foi possível fazer cópia das configurações da versão anterior, portanto elas foram mantidas. As configurações não serão salvas ao fechar o PDIndexer.", it: "Non è stato possibile salvare una copia delle impostazioni della versione precedente, che restano invariate. Le impostazioni non verranno salvate alla chiusura di PDIndexer.", ru: "Не удалось сохранить копию настроек старой версии, поэтому они оставлены без изменений. При закрытии PDIndexer настройки не сохранятся.",
                    zhHans: "无法备份旧版本的设置，因此保持原样。关闭 PDIndexer 时不会保存设置。", zhHant: "無法備份舊版本的設定，因此保持原樣。關閉 PDIndexer 時不會儲存設定。", ko: "이전 버전의 설정을 백업할 수 없어 그대로 둡니다. PDIndexer를 닫을 때 설정은 저장되지 않습니다.")
                : Crystallography.Localization.Loc(
                    en: "The saved macros could not be read or backed up, so they are left as they are. Macros will not be saved when PDIndexer is closed.",
                    ja: "保存されたマクロを読めず、写しも残せなかったので、元のマクロをそのままにします。終了時にマクロは保存されません。",
                    de: "Die gespeicherten Makros konnten weder gelesen noch gesichert werden und bleiben unverändert. Beim Schließen von PDIndexer werden keine Makros gespeichert.", fr: "Les macros enregistrées n'ont pu être ni lues ni sauvegardées ; elles sont laissées telles quelles. Les macros ne seront pas enregistrées à la fermeture de PDIndexer.", es: "No se pudieron leer ni copiar las macros guardadas, por lo que se dejan como están. Las macros no se guardarán al cerrar PDIndexer.",
                    pt: "As macros salvas não puderam ser lidas nem copiadas, portanto foram mantidas. As macros não serão salvas ao fechar o PDIndexer.", it: "Le macro salvate non sono state né lette né copiate e restano invariate. Le macro non verranno salvate alla chiusura di PDIndexer.", ru: "Сохранённые макросы не удалось ни прочитать, ни скопировать, поэтому они оставлены без изменений. При закрытии PDIndexer макросы не сохранятся.",
                    zhHans: "无法读取也无法备份已保存的宏，因此保持原样。关闭 PDIndexer 时不会保存宏。", zhHant: "無法讀取也無法備份已儲存的巨集，因此保持原樣。關閉 PDIndexer 時不會儲存巨集。", ko: "저장된 매크로를 읽거나 백업할 수 없어 그대로 둡니다. PDIndexer를 닫을 때 매크로는 저장되지 않습니다."),
                "PDIndexer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
    {
        // 261201Cl 追加: 逐次解析の途中では閉じない (途中の格子が結晶リストに保存される)。Windows の終了のときは、格子を開始時のものに戻してから続ける
        if (formSequentialAnalysis is { Running: true })
        {
            if (e.CloseReason is not (CloseReason.WindowsShutDown or CloseReason.TaskManagerClosing))
            {
                e.Cancel = true;
                ShowStatus(Crystallography.Localization.Loc(en: "PDIndexer cannot be closed during the sequential analysis.", ja: "連続分析の途中では、終了できません。",
                    de: "PDIndexer kann während der seriellen Analyse nicht geschlossen werden.", fr: "PDIndexer ne peut pas être fermé pendant l'analyse séquentielle.", es: "PDIndexer no se puede cerrar durante el análisis secuencial.",
                    pt: "O PDIndexer não pode ser fechado durante a análise sequencial.", it: "PDIndexer non può essere chiuso durante l'analisi sequenziale.", ru: "PDIndexer нельзя закрыть во время серийного анализа.",
                    zhHans: "连续分析过程中无法关闭 PDIndexer。", zhHant: "連續解析過程中無法關閉 PDIndexer。", ko: "연속 해석 중에는 PDIndexer를 닫을 수 없습니다."));
                return;
            }
            formSequentialAnalysis.RestoreCell?.Invoke();
        }

        // 261124Cl 追加: 結晶リストの自動保存を先頭に移し、失敗したら利用者に選ばせる (従来は失敗しても黙って終了し、編集した結晶リストを失った)。
        //   プロファイルを消す前でないと終了を取り消せないので、ここで行う
        if (automaticallySaveTheCrystalListToolStripMenuItem.Checked
            //&& !ConvertCrystalData.SaveCrystalListXml([.. dataSet.DataTableCrystal.Items], UserAppDataPath + "default.xml")) // 261201Cl 変更前
            && (suppressCrystalListAutoSave || !ConvertCrystalData.SaveCrystalListXml([.. dataSet.DataTableCrystal.Items], UserAppDataPath + "default.xml"))) // 261201Cl 変更: 元のファイルを守るために自動保存をしないときも、別のファイルに残せるようにする
        {
            var answer = MessageBox.Show(this, (suppressCrystalListAutoSave
                    ? Crystallography.Localization.Loc(en: "The crystal list is not saved automatically, to keep the original file that could not be read.", ja: "読めなかった元のファイルを残すために、結晶リストを自動保存していません。",
                        de: "Die Kristallliste wird nicht automatisch gespeichert, um die nicht lesbare Originaldatei zu erhalten.", fr: "La liste des cristaux n'est pas enregistrée automatiquement, afin de conserver le fichier d'origine qui n'a pas pu être lu.", es: "La lista de cristales no se guarda automáticamente, para conservar el archivo original que no se pudo leer.",
                        pt: "A lista de cristais não é salva automaticamente, para preservar o arquivo original que não pôde ser lido.", it: "L'elenco dei cristalli non viene salvato automaticamente, per conservare il file originale che non è stato possibile leggere.", ru: "Список кристаллов не сохраняется автоматически, чтобы сохранить исходный файл, который не удалось прочитать.",
                        zhHans: "为保留无法读取的原文件，晶体列表没有自动保存。", zhHant: "為保留無法讀取的原檔案，結晶清單沒有自動儲存。", ko: "읽을 수 없었던 원래 파일을 남기기 위해 결정 목록을 자동으로 저장하지 않습니다.")
                    : Crystallography.Localization.Loc(en: "The crystal list could not be saved automatically.", ja: "結晶リストを自動保存できませんでした。",
                        de: "Die Kristallliste konnte nicht automatisch gespeichert werden.", fr: "La liste des cristaux n'a pas pu être enregistrée automatiquement.", es: "No se pudo guardar automáticamente la lista de cristales.",
                        pt: "Não foi possível salvar automaticamente a lista de cristais.", it: "Impossibile salvare automaticamente l'elenco dei cristalli.", ru: "Не удалось автоматически сохранить список кристаллов.",
                        zhHans: "无法自动保存晶体列表。", zhHant: "無法自動儲存結晶清單。", ko: "결정 목록을 자동으로 저장할 수 없습니다."))
                    + "\n" + Crystallography.Localization.Loc(en: "Yes: save it to another file.  No: quit without saving.  Cancel: do not quit.", ja: "はい: 別のファイルに保存する  いいえ: 保存せずに終了する  キャンセル: 終了しない",
                        de: "Ja: in eine andere Datei speichern.  Nein: ohne Speichern beenden.  Abbrechen: nicht beenden.", fr: "Oui : enregistrer dans un autre fichier.  Non : quitter sans enregistrer.  Annuler : ne pas quitter.", es: "Sí: guardar en otro archivo.  No: salir sin guardar.  Cancelar: no salir.",
                        pt: "Sim: salvar em outro arquivo.  Não: sair sem salvar.  Cancelar: não sair.", it: "Sì: salva in un altro file.  No: esci senza salvare.  Annulla: non uscire.", ru: "Да: сохранить в другой файл.  Нет: выйти без сохранения.  Отмена: не выходить.",
                        zhHans: "是: 保存到其他文件。  否: 不保存并退出。  取消: 不退出。", zhHant: "是: 儲存到其他檔案。  否: 不儲存並結束。  取消: 不結束。", ko: "예: 다른 파일에 저장합니다.  아니요: 저장하지 않고 종료합니다.  취소: 종료하지 않습니다."),
                "PDIndexer", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            if (answer == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }
            if (answer == DialogResult.Yes)
            {
                using var dlg = new SaveFileDialog { Filter = "xml|*.xml" };
                if (dlg.ShowDialog(this) != DialogResult.OK || !ConvertCrystalData.SaveCrystalListXml([.. dataSet.DataTableCrystal.Items], dlg.FileName))
                {
                    e.Cancel = true;
                    return;
                }
            }
        }

        // 261201Cl 変更: 画像の切り離し・タイマーの停止・プロファイルの削除は、閉じることが決まった後 (FormClosed) に移した。
        //   Windows の終了の問い合わせで FormClosing が呼ばれた後、他のアプリが終了を中止すると、この画面は開いたまま、測定だけが消えていた
        //SkipDrawing = true; // (260624Ch) 終了処理中の再描画で破棄済み画像を PictureBox に戻さない
        //foreach (var form in EnumerateCaptureDependentForms().Prepend(this)) // (260624Ch)
        //    DetachPictureBoxImagesForClosing(form); // (260624Ch)
        //
        //timerBlinkDiffraction.Stop();
        ////formFitting.Close();
        ////formCrystal.Close();
        ////formProfile.Close();
        ////formEOS.Close();
        //dataSet.DataTableProfile.Clear();

        e.Cancel = false;

        // 261124Cl 変更: 自動保存は上 (メソッドの先頭) へ移した。旧コード:
        //if (automaticallySaveTheCrystalListToolStripMenuItem.Checked)
        //{
        //    List<Crystal> cry = dataSet.DataTableCrystal.Items; // 261111Cl 変更: Items は呼ぶたびに全行から List を作るので、ループで Items[i] を呼ぶと O(n²)。Items 自体が新しい List
        //    ConvertCrystalData.SaveCrystalListXml([.. cry], UserAppDataPath + "default.xml");
        //}
    }

    private static void DetachPictureBoxImagesForClosing(Control root) // (260624Ch)
    {
        if (root?.IsDisposed != false)
            return;

        if (root is PictureBox pictureBox)
            pictureBox.Image = null;

        foreach (Control child in root.Controls)
            DetachPictureBoxImagesForClosing(child);
    }

    //フォームクローズ時
    private void FormMain_FormClosed(object sender, FormClosedEventArgs e)
    {
        // 261201Cl 追加: FormClosing から移した
        SkipDrawing = true; // (260624Ch) 終了処理中の再描画で破棄済み画像を PictureBox に戻さない
        foreach (var form in EnumerateCaptureDependentForms().Prepend(this)) // (260624Ch)
            DetachPictureBoxImagesForClosing(form); // (260624Ch)
        timerBlinkDiffraction.Stop();
        dataSet.DataTableProfile.Clear();

        //クリップボードを切る
        ChangeClipboardChain(this.Handle, NextHandle);
        if (!clearRegistryToolStripMenuItem.Checked)//Flagが立っていなければレジストリに書き込み
            Registry(Reg.Mode.Write);
        else
        {
            ClearRegistry();
            if (RestartRequested) // 261201Cl 追加: 設定を消す印があっても、いま選んだ言語だけは次の起動に渡す
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey("Software\\Crystallography\\PDIndexer"))
                    Reg.RW(key, Reg.Mode.Write, () => Thread.CurrentThread.CurrentUICulture.Name);
        }
    }
    #endregion

    #region レジストリ操作

    /// <summary>261201Cl 追加: 設定のキーの値 (only を指定したときはその値だけ) を、PDIndexer_backup の下に日時の名前で写す (前の控えは上書きしない)。すべて写せたら true</summary>
    private static bool BackupRegistry(string only = null)
    {
        try
        {
            using var src = Microsoft.Win32.Registry.CurrentUser.OpenSubKey("Software\\Crystallography\\PDIndexer");
            var names = src.GetValueNames().Where(n => only == null || n.Equals(only, StringComparison.OrdinalIgnoreCase)).ToArray(); // 値の名前は大文字と小文字を区別しない
            using var dst = Microsoft.Win32.Registry.CurrentUser.CreateSubKey($"Software\\Crystallography\\PDIndexer_backup\\{DateTime.Now:yyyyMMddHHmmssfff}_{Environment.ProcessId}");
            foreach (var name in names)
                dst.SetValue(name, src.GetValue(name, null, Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames), src.GetValueKind(name));
            return only == null || names.Length > 0;
        }
        catch { return false; }
    }

    /// <summary>261201Cl 追加: nxs の設定の値があるのに読めなかったとき true。旧い設定からの移行をしない (検出器の番号が違うかもしれないため)</summary>
    private bool edxUnreadable;

    /// <summary>261201Cl 追加: 古い版の設定の写しを残せなかったとき true。終了時に設定を書き込まない</summary>
    private bool suppressRegistrySave;

    /// <summary>261201Cl 追加: レジストリのマクロを読めず、写しも残せなかったとき true。終了時に元の値を上書きしない</summary>
    private bool suppressMacroSave;

    /// <summary>261201Cl 追加: レジストリの nxs の設定を読めず、写しも残せなかったとき true。終了時に元の値を上書きしない</summary>
    private bool suppressEdxSave;

    private static void ClearRegistry()
    {
        try { Microsoft.Win32.Registry.CurrentUser.DeleteSubKey("Software\\Crystallography\\PDIndexer"); }
        catch { }

    }

    //260415Cl Reg.RW のラムダ式オーバーロードで記述を短縮
    private void Registry(Reg.Mode mode)
    {
        var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey("Software\\Crystallography\\PDIndexer");
        if (key == null) return;
        if (mode == Reg.Mode.Write && suppressRegistrySave) // 261201Cl 追加
        {
            if (RestartRequested) Reg.RW(key, mode, () => Thread.CurrentThread.CurrentUICulture.Name); // いま選んだ言語だけは次の起動に渡す
            return;
        }

        if (mode == Reg.Mode.Write)
            key.SetValue("Version", Version.VersionValue);

        // 260601Cl: --capture (GuiCapture.ForcedUICulture 設定時) はレジストリ保存値でカルチャを上書きせず、
        // Program.cs / GuiCapture が強制した en/ja を保つ (上書きすると --capture en でも保存言語=ja の UI で撮られてしまう)。
        if (GuiCapture.ForcedUICulture == null || mode != Reg.Mode.Read)
            Reg.RW(key, mode, () => Thread.CurrentThread.CurrentUICulture.Name);

        Reg.RW(key, mode, () => Bounds);
        WindowLocation.Adjust(this);

        if (initialDialog == null)
            return;

        Reg.RW(key, mode, () => initialDialog.AutomaticallyClose);

        if (formEOS == null) return;

        Reg.RW(key, mode, () => formEOS.Bounds);
        Reg.RW(key, mode, () => formCrystal.Bounds);
        Reg.RW(key, mode, () => formFitting.Bounds);
        Reg.RW(key, mode, () => formProfile.Bounds);

        #region FormMain
        Reg.RW(key, mode, () => HorizontalAxisProperty);
        Reg.RW(key, mode, () => numeriBoxIncreasingPixels.Text);
        Reg.RW(key, mode, () => automaticallySaveTheCrystalListToolStripMenuItem.Checked);
        Reg.RW(key, mode, () => InitialDirectory);
        Reg.RW(key, mode, () => FilterIndex);
        #endregion

        #region FormCrystal
        Reg.RW(key, mode, () => formCrystal.checkBoxShowPeakOverProfiles.Checked);
        Reg.RW(key, mode, () => formCrystal.checkBoxCalculateIntensity.Checked);
        Reg.RW(key, mode, () => formCrystal.checkBoxVariableRatioOfIntensity.Checked);
        Reg.RW(key, mode, () => formCrystal.checkBoxShowPeakUnderProfile.Checked);
        Reg.RW(key, mode, () => formCrystal.radioButtonAllCheckedCrystals.Checked);
        Reg.RW(key, mode, () => formCrystal.numericBoxHeightOfBottomPeak.Value);
        var threshold = formCrystal.numericBoxThresholdIntesity.Value; // 261201Cl 追加
        Reg.RW(key, mode, () => formCrystal.numericBoxThresholdIntesity.Value); // 261201Cl 追加 (作者の決定): 弱いピークを隠す設定も保存する
        if (!double.IsFinite((double)formCrystal.numericBoxThresholdIntesity.Value)) // 261201Cl 追加: 有限でない値だと、すべての回折線が隠れてしまう
            formCrystal.numericBoxThresholdIntesity.Value = threshold;
        Reg.RW(key, mode, () => formCrystal.checkBoxInvisibleWeakPeak.Checked); // 261201Cl 追加
        Reg.RW(key, mode, () => formCrystal.checkBoxCombineIdenticalDspacingPeaks.Checked); // 261202Cl 追加 (値が無ければ既定のオンのまま)
        #endregion

        #region マクロ
        if (mode == Reg.Mode.Read)
            //FormMacro.ZippedMacros = (byte[])key.GetValue("Macro", Array.Empty<byte>()); // 261201Cl 変更前: 読めない値があると起動が止まった
            try // 261201Cl 変更
            {
                var zipped = key.GetValue("Macro");
                if (zipped is not (null or byte[])) throw new InvalidDataException(); // 型の違う値も、読めない値として写しを残す
                FormMacro.ZippedMacros = (byte[])zipped ?? [];
            }
            catch { suppressMacroSave = !BackupRegistry("Macro"); } // 261201Cl 追加: 終了時の書き込みで元の値が失われる前に、写しを残す
        else if (!suppressMacroSave) // 261201Cl 条件を追加
            key.SetValue("Macro", FormMacro.ZippedMacros);
        #endregion

        #region ファイルタイプごとのパラメータ
        Reg.RW(key, mode, () => FileProperties);
        var edxBefore = EdxSettings; // 261201Cl 追加
        if (mode == Reg.Mode.Read || !suppressEdxSave) // 261201Cl 条件を追加
            Reg.RW(key, mode, () => EdxSettings); // 261201Cl 追加
        if (mode == Reg.Mode.Read && ReferenceEquals(edxBefore, EdxSettings) && key.GetValue($"{Name}.{nameof(EdxSettings)}") != null) // 261201Cl 追加: 値はあるのに読めないときは、終了時に上書きする前に写しを残す
        {
            edxUnreadable = true;
            suppressEdxSave = !BackupRegistry($"{Name}.{nameof(EdxSettings)}");
        }
        EdxSettings ??= new(); // 261201Cl 追加
        EdxSettings.Detectors = [.. (EdxSettings.Detectors ?? []).Where(d => d != null).DistinctBy(d => d.Channel)]; // 261201Cl 追加
        // 261201Cl 追加: 旧い設定は、並びの順 = 検出器の番号として、全部を最初に 1 回だけ移す (開いたファイルの行の順で補うと、別の検出器の係数が入る)
        if (mode == Reg.Mode.Read && EdxSettings.Detectors.Length == 0 && !edxUnreadable && FileProperties?.ElementAtOrDefault((int)FileType.NXS) is { Valid: true, EGC: { Length: > 0 } legacyEgc })
            EdxSettings.Detectors = [.. new[] { 0, EdxReader.Unnumbered }.SelectMany(first => legacyEgc.Select((egc, i) => new EdxDetectorSetting { Channel = first + i, EGC = EdxReader.RepairEGC(egc) }))]; // 番号の無い検出器にも

        if (FileProperties == null)
        {
            FileProperties = new FileProperty[Enum.GetValues<FileType>().Length];
        }
        else if (FileProperties.Length != Enum.GetValues<FileType>().Length)
        {
            var temp = new FileProperty[Enum.GetValues<FileType>().Length];
            for (int i = 0; i < Math.Min(temp.Length, FileProperties.Length); i++)
                temp[i] = FileProperties[i];
            FileProperties = temp;
        }

        #region  レジストリが無効な場合には、初期化
        if (mode == Reg.Mode.Read)
        {
            for (int i = 0; i < FileProperties.Length; i++) // 261201Cl 追加: 範囲外の単位などを含むものは、使わずに初期値に戻す
                if (FileProperties[i] is { Valid: true } q && !FileProperty.IsDefined(q.HorizontalAxisProperty))
                    FileProperties[i] = default;
            //RAS
            if (!FileProperties[(int)FileType.RAS].Valid)

                FileProperties[(int)FileType.RAS] = new FileProperty
                {
                    Valid = true,
                    HorizontalAxisProperty = new HorizontalAxisProperty(29, XrayLine.Ka1, AngleUnitEnum.Degree)
                };

            //CSVの場合
            if (!FileProperties[(int)FileType.CSV].Valid)
                FileProperties[(int)FileType.CSV] = new FileProperty
                {
                    Valid = true,
                    HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 0.4, AngleUnitEnum.Degree)
                };

            //NXS
            if (!FileProperties[(int)FileType.NXS].Valid)
                FileProperties[(int)FileType.NXS] = new FileProperty
                {
                    Valid = true,
                    HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 4.95 / 180 * Math.PI, EnergyUnitEnum.KeV),
                    //EGC = [[0, 0, 66.6, 0.0]] // 261201Cl 変更前: 4 要素なので EDXControl が受け取らず、係数の欄の初期値 (0, 1, 0) が使われていた
                    EGC = [[0, 66.6, 0]] // 261201Cl 変更 (eV/channel)
                };

            //CHI
            if (!FileProperties[(int)FileType.CHI].Valid)
                FileProperties[(int)FileType.CHI] = new FileProperty
                {
                    Valid = true,
                    HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 0.4, AngleUnitEnum.Degree)
                };

            //XBM
            if (!FileProperties[(int)FileType.XBM].Valid)
                FileProperties[(int)FileType.XBM] = new FileProperty
                {
                    Valid = true,
                    //HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 5 / 180 * Math.PI, EnergyUnitEnum.KeV),
                    HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 5.0 / 180 * Math.PI, EnergyUnitEnum.KeV), // 261105Cl 5 / 180 が整数除算で 0 になり、既定の取り出し角が 0 rad だった
                };
            //RPT
            if (!FileProperties[(int)FileType.RPT].Valid)
                FileProperties[(int)FileType.RPT] = new FileProperty
                {
                    Valid = true,
                    //HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 5 / 180 * Math.PI, EnergyUnitEnum.KeV),
                    HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 5.0 / 180 * Math.PI, EnergyUnitEnum.KeV), // 261105Cl 5 / 180 が整数除算で 0 になり、既定の取り出し角が 0 rad だった
                };

            //NPD
            if (!FileProperties[(int)FileType.NPD].Valid)
                FileProperties[(int)FileType.NPD] = new FileProperty
                {
                    Valid = true,
                    //HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 5 / 180 * Math.PI, EnergyUnitEnum.KeV),
                    HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 5.0 / 180 * Math.PI, EnergyUnitEnum.KeV), // 261105Cl 5 / 180 が整数除算で 0 になり、既定の取り出し角が 0 rad だった
                };

            //TOF
            if (!FileProperties[(int)FileType.TOF].Valid)
                FileProperties[(int)FileType.TOF] = new FileProperty
                {
                    Valid = true,
                    HorizontalAxisProperty = new HorizontalAxisProperty(90.0 / 180.0 * Math.PI, 26.5, TimeUnitEnum.MicroSecond)
                };

            //Others
            if (!FileProperties[(int)FileType.OTHRES].Valid)
                FileProperties[(int)FileType.OTHRES] = new FileProperty
                {
                    Valid = true,
                    HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 0.4, AngleUnitEnum.Degree)
                };

            //GSA
            if (!FileProperties[(int)FileType.GSA].Valid)
                FileProperties[(int)FileType.GSA] = new FileProperty
                {
                    Valid = true,
                    HorizontalAxisProperty = new HorizontalAxisProperty(WaveSource.Xray, 0.4, AngleUnitEnum.CentiDegree)
                };
        }
        #endregion

        #endregion

        #region FormEOS
        Reg.RW(key, mode, () => formEOS.Ar_a0);
        Reg.RW(key, mode, () => formEOS.Al2O3_v0);
        Reg.RW(key, mode, () => formEOS.Au_a0);
        Reg.RW(key, mode, () => formEOS.MgO_a0);
        Reg.RW(key, mode, () => formEOS.NaCl_a0);
        Reg.RW(key, mode, () => formEOS.Pt_a0);
        Reg.RW(key, mode, () => formEOS.Mo_v0);
        Reg.RW(key, mode, () => formEOS.Re_v0);
        Reg.RW(key, mode, () => formEOS.Pb_a0);
        Reg.RW(key, mode, () => formEOS.Temperature0);
        Reg.RW(key, mode, () => formEOS.Temperature);
        #endregion
        key.Close();
    }

    #endregion

    #region 描画範囲の設定をする関数

    /// <summary>
    /// 現在のプロファイルから描画範囲の上限、下限値を設定　描画範囲は変更しない
    /// </summary>
    public void SetDrawRangeLimit()
    {
        //if (dataSet.DataTableProfile.Items.Count is 0) return; //260317Cl == 0 → is 0
        var profiles = dataSet.DataTableProfile.Items; // 261111Cl 変更: Items (毎回全行から List を作る) をループ前に 1 回だけ取得
        if (profiles.Count is 0) return; // 261111Cl
        double minimalX = double.PositiveInfinity;
        double maximalX = double.NegativeInfinity;
        double minimalY = double.PositiveInfinity;
        double maximalY = double.NegativeInfinity;
        //for (int n = 0; n < dataSet.DataTableProfile.Items.Count; n++)
        for (int n = 0; n < profiles.Count; n++) // 261111Cl
        {
            //var diffProf = (DiffractionProfile2)dataSet.DataTableProfile.Items[n];
            var diffProf = profiles[n]; // 261111Cl
            if (!IsShownKind(diffProf)) continue; // 261202Cl 追加: 描かない種類 (選んでいるのと違う Radial・同心円積分) は範囲に入れない
            //if (diffProf.Profile.Pt.Count > 2) // 261124Cl 変更前: 2 点以下のプロファイルを範囲の計算から外していた
            if (diffProf.Profile.Pt.Count > 0) // 261124Cl 変更
            {
                if (minimalX > diffProf.Profile.Pt[0].X)
                    minimalX = diffProf.Profile.Pt[0].X;
                if (maximalX < diffProf.Profile.Pt[^1].X)
                    maximalX = diffProf.Profile.Pt[^1].X;
                for (int i = 0; i < diffProf.Profile.Pt.Count; i++)
                {
                    minimalY = Math.Min(minimalY, diffProf.Profile.Pt[i].Y + n * IntervalOfProfiles);
                    maximalY = Math.Max(maximalY, diffProf.Profile.Pt[i].Y + n * IntervalOfProfiles);
                }
            }
        }
        //if (double.IsInfinity(MinimalX)) return; // 261124Cl 変更前: 計算中のローカル変数 minimalX ではなく、前回の値 (プロパティ MinimalX) を見ていた
        if (double.IsInfinity(minimalX) || double.IsInfinity(maximalX)) return; // 261124Cl 変更
        if (maximalX <= minimalX) // 261124Cl 追加: 1 点だけ (または全点が同じ X) のときは幅を持たせる
        {
            var half = Math.Max(Math.Abs(minimalX) * 0.05, 1);
            minimalX -= half;
            maximalX += half;
        }
        if (maximalY <= minimalY) // 261124Cl 追加: 全点が同じ強度のときも同様
            maximalY = minimalY + Math.Max(Math.Abs(minimalY) * 0.1, 1);

        if (minimalX < 0)
            minimalX = 0;

        MinimalX = minimalX;//MinimalXが直近のMaximalXより大きかった場合、正常に更新できない。そのため、2行下でもう一回更新。
        MaximalX = maximalX;
        MinimalX = minimalX;//2行上のコメント参照
        MinimalY = Math.Min(0, minimalY);
        //MaximalY = maximalY * 1.1; // 261201Cl 変更前: 全部が負のとき、上限がデータより下になった
        MaximalY = maximalY > 0 ? maximalY * 1.1 : maximalY + 0.1 * (maximalY - minimalY); // 261201Cl 変更
    }

    /// <summary>
    /// 描画範囲をMaximal,Minimalに設定する
    /// </summary>
    public void ResetDrawRange()
    {
        IsSkipTextBoxChange = true;
        numericBoxLowerX.Value = numericBoxLowerX.Minimum;
        numericBoxLowerY.Value = numericBoxLowerY.Minimum;
        numericBoxUpperX.Value = numericBoxUpperX.Maximum;
        numericBoxUpperY.Value = numericBoxUpperY.Maximum;
        IsSkipTextBoxChange = false;
    }


    /// <summary>
    /// numetricUpDownによって描画範囲が変更されたときに呼ばれる
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void numericBox_ValueChanged(object sender, EventArgs e)
    {
        if (IsSkipTextBoxChange) return;

        if (numericBoxLowerX.Value >= numericBoxUpperX.Value || numericBoxLowerY.Value >= numericBoxUpperY.Value)
        {
            string name = ((NumericBox)sender).Name;
            if (name.Contains("LowerX") && numericBoxLowerX.Value >= numericBoxUpperX.Value)
                numericBoxLowerX.Value = Math.Max(numericBoxLowerX.Minimum, numericBoxUpperX.Value - numericBoxUpperX.MinimalStep);

            if (name.Contains("UpperX") && numericBoxLowerX.Value >= numericBoxUpperX.Value)
                numericBoxUpperX.Value = Math.Min(numericBoxUpperX.Maximum, numericBoxLowerX.Value + numericBoxLowerX.MinimalStep);

            if (name.Contains("LowerY") && numericBoxLowerY.Value >= numericBoxUpperY.Value)
                numericBoxLowerY.Value = Math.Max(numericBoxLowerY.Minimum, numericBoxUpperY.Value - numericBoxUpperY.MinimalStep);

            if (name.Contains("UpperY") && numericBoxLowerY.Value >= numericBoxUpperY.Value)
                numericBoxUpperY.Value = Math.Min(numericBoxUpperY.Maximum, numericBoxLowerY.Value + numericBoxLowerY.MinimalStep);

            return;
        }

        Draw();
    }

    /// <summary>
    /// numetricUpDownの上限/下限値が手動で変更(contextMenu)したとき、呼ばれる
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void numericBoxUpperX_LimitChanged(object sender, EventArgs e)
    {
        InitializeCrystalPlane();
    }
    #endregion

    #region 描画関係の関数
    //メインウィンドウ全体の描画

    public void Draw(object sender, System.EventArgs e)
    {
        Draw();
    }

    public bool SkipDrawing = false;

    public void Draw()
    {
        if (SkipDrawing)
            return;
        if (pictureBoxMain.Width <= 0 || pictureBoxMain.Height <= 0) return;
        if (ShowsAzimuth != azimuthShown) // 261202Cl 追加: 選んだプロファイルの種類 (Radial・同心円積分) が変わったら、横軸の名前・描画の範囲・回折線を作り直す
        {
            azimuthShown = ShowsAzimuth;
            SkipDrawing = true;
            try { horizontalAxisUserControl_AxisPropertyChanged(); }
            finally { SkipDrawing = false; }
        }
        formPhaseFinder?.SyncTarget(); // 261201Cl 追加
        var previousBmpMain = BmpMain; // (260624Ch)
        pictureBoxMain.Image = null; // (260624Ch) 旧 Bitmap を破棄する前に PictureBox から外す
        //BmpMain = new Bitmap(pictureBoxMain.Width, pictureBoxMain.Height); // (260624Ch) 旧: 旧 Bitmap と Graphics を残したまま差し替えていた
        BmpMain = new Bitmap(pictureBoxMain.Width, pictureBoxMain.Height); // (260624Ch)
        using (var graphics = Graphics.FromImage(BmpMain)) // (260624Ch)
        {
            gMain = graphics;
            try
            {
                gMain.Clear(colorControlBack.Color);
                gMain.SmoothingMode = SmoothingMode.AntiAlias;
                this.DoubleBuffered = true;

                DrawPictureBoxes();
                formPhaseFinder?.DrawOverlay(gMain, pictureBoxMain.Size, pictureBoxMain.Height - OriginPos.Y); // 261201Cl 追加: 画面だけ (印刷・メタファイルには出さない)
            }
            finally
            {
                gMain = null;
            }
        }
        pictureBoxMain.Image = BmpMain; // (260624Ch) Graphics 解放後に PictureBox へ渡す
        previousBmpMain?.Dispose(); // (260624Ch)
    }

    //プリント描画
    public void DrawPrint(ref System.Drawing.Printing.PrintPageEventArgs e)
    {
        if (pictureBoxMain.Width <= 0 || pictureBoxMain.Height <= 0)
        {
            e.Cancel = true;
            return;
        }

        //var formPrintOption = new FormPrintOption(); // (260624Ch) 旧: Dialog が未破棄
        using var formPrintOption = new FormPrintOption(); // (260624Ch)

        if (formPrintOption.ShowDialog() == DialogResult.OK)
        {
            gMain = e.Graphics;
            gMain.Clear(colorControlBack.Color);

            DrawGradiation();
            if (formPrintOption.checkBoxPrintProfile.Checked)
            {
                DrawProfile();
                DrawProfile_Bg();
                if (formPrintOption.checkBoxPrintProfileName.Checked)
                {
                    //var font = new Font("Tahoma", 8); // (260624Ch) 旧: Font が未破棄
                    using var font = new Font("Tahoma", 8); // (260624Ch)
                    //まず字の最大長さ(pixel)を求める
                    var maxSizeF = new SizeF(0, 0);
                    var checkedProfiles = dataSet.DataTableProfile.CheckedItems; // 261111Cl 追加: CheckedItems (毎回全行から List を作る) をループ前に 1 回だけ取得
                    //for (int i = dataSet.DataTableProfile.CheckedItems.Count - 1; i >= 0; i--)
                    //{
                    //    maxSizeF.Width = Math.Max(maxSizeF.Width, gMain.MeasureString(dataSet.DataTableProfile.CheckedItems[i].ToString(), font).Width);
                    //    maxSizeF.Height = Math.Max(maxSizeF.Height, gMain.MeasureString(dataSet.DataTableProfile.CheckedItems[i].ToString(), font).Height);
                    //}
                    for (int i = checkedProfiles.Count - 1; i >= 0; i--) // 261111Cl 変更
                    {
                        maxSizeF.Width = Math.Max(maxSizeF.Width, gMain.MeasureString(checkedProfiles[i].ToString(), font).Width);
                        maxSizeF.Height = Math.Max(maxSizeF.Height, gMain.MeasureString(checkedProfiles[i].ToString(), font).Height);
                    }
                    var startPosition = new PointF(0, 0);
                    if (formPrintOption.radioButtonLowerLeft.Checked)
                        //startPosition = new PointF(5 + OriginPos.X, BmpMain.Height - OriginPos.Y - maxSizeF.Height * dataSet.DataTableProfile.CheckedItems.Count);
                        startPosition = new PointF(5 + OriginPos.X, BmpMain.Height - OriginPos.Y - maxSizeF.Height * checkedProfiles.Count); // 261111Cl
                    else if (formPrintOption.radioButtonLowerRight.Checked)
                        //startPosition = new PointF(BmpMain.Width - maxSizeF.Width - 1, BmpMain.Height - OriginPos.Y - maxSizeF.Height * dataSet.DataTableProfile.CheckedItems.Count);
                        startPosition = new PointF(BmpMain.Width - maxSizeF.Width - 1, BmpMain.Height - OriginPos.Y - maxSizeF.Height * checkedProfiles.Count); // 261111Cl

                    else if (formPrintOption.radioButtonUpperLeft.Checked)
                        startPosition = new PointF(5 + OriginPos.X, 5);

                    else if (formPrintOption.radioButtonUpperRight.Checked)
                        startPosition = new PointF(BmpMain.Width - maxSizeF.Width - 1, 5);

                    //for (int i = dataSet.DataTableProfile.CheckedItems.Count - 1; i >= 0; i--)
                    //{
                    //    using var brush = new SolidBrush(Color.FromArgb(((DiffractionProfile2)dataSet.DataTableProfile.CheckedItems[i]).ColorARGB.Value)); // (260624Ch)
                    //    gMain.DrawString(dataSet.DataTableProfile.CheckedItems[i].ToString(),
                    //        //font, new SolidBrush(Color.FromArgb(((DiffractionProfile2)dataSet.DataTableProfile.CheckedItems[i]).ColorARGB.Value)), // (260624Ch) 旧: Brush が未破棄
                    //        font, brush, // (260624Ch)
                    //        new PointF(startPosition.X, startPosition.Y + (dataSet.DataTableProfile.CheckedItems.Count - 1 - i) * maxSizeF.Height));
                    //}
                    for (int i = checkedProfiles.Count - 1; i >= 0; i--) // 261111Cl 変更: 上で取得した checkedProfiles を使い回す
                    {
                        using var brush = new SolidBrush(Color.FromArgb(checkedProfiles[i].ColorARGB.Value));
                        gMain.DrawString(checkedProfiles[i].ToString(), font, brush,
                            new PointF(startPosition.X, startPosition.Y + (checkedProfiles.Count - 1 - i) * maxSizeF.Height));
                    }
                }
            }
            if (formPrintOption.checkBoxPrintDiffractionPeak.Checked)
            {
                DrawProfile_diffraction();//各種ピーク位置描画
                DrawProfile_Fitting();//フィッティング
            }
        }
        else
        {
            e.Cancel = true;
            return;
        }
    }

    //MetaFileに描画
    public void DrawMetafile(Metafile mf)
    {
        if (pictureBoxMain.Width <= 0 || pictureBoxMain.Height <= 0) return;
        //gMain = Graphics.FromImage(mf); // (260624Ch) 旧: 例外時に Graphics/Brush が未破棄
        using var graphics = Graphics.FromImage(mf); // (260624Ch)
        using var backBrush = new SolidBrush(colorControlBack.Color); // (260624Ch)
        gMain = graphics; // (260624Ch)
        try // (260624Ch)
        {
            //gMain.Clear(colorControlBack.Color);
            //gMain.SmoothingMode = SmoothingMode.AntiAlias;
            //this.DoubleBuffered = true;
            gMain.FillRectangle(backBrush, new Rectangle(0, 0, pictureBoxMain.Width, pictureBoxMain.Height)); // (260624Ch)
            //gMain.Clear(colorControlBack.Color);
            DrawPictureBoxes();
        }
        finally // (260624Ch)
        {
            gMain = null;
        }
    }

    //ピクチャーボックスの描画
    private void DrawPictureBoxes()
    {

        DrawUnrolledImage();
        DrawGradiation();//目盛りの描画
        DrawMaskedRange();
        DrawProfile();//オリジナルプロファイル
        DrawProfile_Bg();//バックグラウンド描画
        DrawProfile_diffraction();//各種ピーク位置描画
        DrawProfile_Fitting();//フィッティング

        //pictureBoxMain.Image = BmpMain; // (260624Ch) 旧: 描画中の Bitmap を PictureBox へ渡していた
    }

    private unsafe void DrawUnrolledImage()
    {
        if (checkBoxShowUnrolledImage.Checked)
            if (bindingSourceProfile.Position > -1 && dataSet.DataTableProfile.GetItemChecked(bindingSourceProfile.Position))
            {
                DiffractionProfile2 dif = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
                if (dif.ImageArray != null)
                {
                    //var bmp = new Bitmap(pictureBoxMain.Width - OriginPos.X, pictureBoxMain.Height - OriginPos.Y, PixelFormat.Format24bppRgb); // (260624Ch) 旧: 一時 Bitmap が未破棄
                    using var bmp = new Bitmap(pictureBoxMain.Width - OriginPos.X, pictureBoxMain.Height - OriginPos.Y, PixelFormat.Format24bppRgb); // (260624Ch)

                    //bmpをロック
                    BitmapData bmpData;
                    try { bmpData = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb); }
                    catch { return; }
                    try // (260624Ch)
                    {
                        int width = bmp.Width;
                        int height = bmp.Height;
                        int stride = bmpData.Stride; //260712Cl 並列化: 行ごとに base ポインタを再計算するため stride を保持 (旧 nResidual は各行 base 復元で不要)
                        IntPtr scan0 = bmpData.Scan0; //260712Cl ポインタ変数はラムダにキャプチャ不可のため IntPtr で受け、各行内で byte* に復元

                        double endX = dif.Profile.Pt[^1].X;
                        double startX = dif.Profile.Pt[0].X;
                        bool negative = comboBoxGradient.SelectedIndex == 1;
                        double maxInt = (double)numericUpDownMaxInt.Value;
                        double minInt = (double)numericUpDownMinInt.Value;

                        // 260712Cl 安全な並列化: ピクセル二重ループは行 h ごとに出力メモリ領域(bitmap の1行)が完全に独立。
                        //   x は列 w のみに依存するので列マップを1回だけ事前計算し、UI 値(LowerX/UpperX)を並列前にスナップショットして、
                        //   行ループを Parallel.For 化する。ラムダ内に共有可変状態への書き込みも UI コントロールアクセスも無い。数値演算(除算/キャスト順)は原式のまま。
                        double lowerX = LowerX, upperX = UpperX; //UI(NumericBox)値を並列前にスナップショット
                        int imageWidth = dif.ImageWidth, imageHeight = dif.ImageHeight;
                        double[] imageArray = dif.ImageArray;
                        var xMap = new int[width];
                        for (int w = 0; w < width; w++)
                        {
                            double realX = lowerX + (double)w / (double)width * (upperX - lowerX);
                            //xMap[w] = (int)(imageWidth * (realX - startX) / (endX - startX) + 0.5); // 261124Cl 変更前: 最終点 (realX = endX) が列 imageWidth (範囲外) になり、右端の列が描かれなかった
                            xMap[w] = (int)((imageWidth - 1) * (realX - startX) / (endX - startX) + 0.5); // 261124Cl 変更: 最初の点を列 0、最後の点を列 imageWidth - 1 に対応させる
                        }

                        Parallel.For(0, height, h =>
                        {
                            int y = (int)((double)imageHeight * (double)h / (double)height);
                            int yOffset = y * imageWidth;
                            byte* p = (byte*)(void*)scan0 + (long)h * stride;
                            for (int w = 0; w < width; w++)
                            {
                                int x = xMap[w];
                                if (x >= 0 && x < imageWidth)
                                {
                                    int index =
                                    (int)((imageArray[x + yOffset] - minInt) / (maxInt - minInt) * 65535 + 0.5);
                                    if (index > 65535) index = 65535;
                                    if (index < 0) index = 0;
                                    if (negative) index = 65535 - index;

                                    (p[0], p[1], p[2]) = scale[index];
                                }
                                p += 3;
                            }
                        });
                    }
                    finally { bmp.UnlockBits(bmpData); } // (260624Ch)
                    gMain.DrawImage(bmp, OriginPos.X, 0);
                }
            }
    }

    private void DrawMaskedRange()
    {
        if (bindingSourceProfile.Position >= 0 && MaskingMode && formProfile.Visible && formProfile.checkBoxShowMaskedRange.Checked)
        {
            var ranges = formProfile.GetMaskRanges();
            if (ranges == null) return;
            int startIndex = 0, endIndex = 0;
            for (int i = 0; i < ranges.Length; i++)
            {
                //Brush b = formProfile.SelectedMaskIndex == i ? new SolidBrush(Color.FromArgb(224, Color.Pink)) : new SolidBrush(Color.FromArgb(128, Color.Pink)); // (260624Ch) 旧: Brush が未破棄
                using var b = formProfile.SelectedMaskIndex == i ? new SolidBrush(Color.FromArgb(224, Color.Pink)) : new SolidBrush(Color.FromArgb(128, Color.Pink)); // (260624Ch)
                //Pen pen = formProfile.SelectedMaskIndex == i ? new Pen(Color.Purple, 2) : pen = new Pen(Color.Purple, 1); // (260624Ch) 旧: Pen が未破棄
                using var pen = formProfile.SelectedMaskIndex == i ? new Pen(Color.Purple, 2) : new Pen(Color.Purple, 1); // (260624Ch)
                pen.LineJoin = LineJoin.Round;

                float zero;//描画範囲の最低強度位置のピクセル
                if (formCrystal.checkBoxShowPeakUnderProfile.Checked)
                    zero = pictureBoxMain.Height - OriginPos.Y - dataSet.DataTableCrystal.CheckedItems.Count * (HeightOfBottomPeaks + 4);
                else
                    zero = pictureBoxMain.Height - OriginPos.Y;

                float top = ConvToPicBoxCoord(0, UpperY).Y;

                double startX = ConvToPicBoxCoord(ranges[i].Minimum, 0).X;
                double endX = ConvToPicBoxCoord(ranges[i].Maximum, 0).X;
                if (startX > OriginPos.X)
                    gMain.DrawLine(pen, startX, top, startX, zero);
                if (endX > OriginPos.X)
                    gMain.DrawLine(pen, endX, top, endX, zero);
                gMain.FillRectangle(b, Math.Max(startX, OriginPos.X), top, endX - Math.Max(startX, OriginPos.X), zero - top);

                var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
                List<PointF> original = []; //260317Cl new List<T>() → []
                float basePosition = bindingSourceProfile.Position * IntervalOfProfiles;
                for (int j = endIndex; j < dp.ConvertedProfile.Pt.Count && dp.ConvertedProfile.Pt[j].X < ranges[i].Maximum; j++)
                {
                    startIndex = j;
                    if (dp.Profile.Pt[j].X > ranges[i].Minimum)
                        for (; j < dp.ConvertedProfile.Pt.Count && dp.ConvertedProfile.Pt[j].X < ranges[i].Maximum; j++)
                        {
                            original.Add(ConvToPicBoxCoord(dp.ConvertedProfile.Pt[j].X, dp.ConvertedProfile.Pt[j].Y + basePosition));
                            endIndex = j;
                        }
                }
                startIndex--; endIndex++;
                if (dp.Profile.Pt.Count == 0) continue; // 261202Cl 追加: 点が無い (2θ の補正で全部の点が範囲の外に出たときなど)
                (startIndex, endIndex) = (Math.Clamp(startIndex, 0, dp.Profile.Pt.Count - 1), Math.Clamp(endIndex, 0, dp.Profile.Pt.Count - 1)); // 261202Cl 追加: マスクの端が曲線の端か外にあると、添字が範囲を出て例外になっていた
                //b = formProfile.SelectedMaskIndex == i ? new SolidBrush(Color.FromArgb(128, Color.Pink)) : new SolidBrush(Color.FromArgb(64, Color.Pink)); // (260624Ch) 旧: Brush 再代入で前の Brush も未破棄
                using var edgeBrush = formProfile.SelectedMaskIndex == i ? new SolidBrush(Color.FromArgb(128, Color.Pink)) : new SolidBrush(Color.FromArgb(64, Color.Pink)); // (260624Ch)
                startX = ConvToPicBoxCoord(dp.Profile.Pt[Math.Max(startIndex - dp.InterpolationPoints, 0)].X, 0).X;
                endX = ConvToPicBoxCoord(dp.Profile.Pt[startIndex].X, 0).X;
                gMain.FillRectangle(edgeBrush, Math.Max(startX, OriginPos.X), top, endX - Math.Max(startX, OriginPos.X), zero - top); // (260624Ch)

                startX = ConvToPicBoxCoord(dp.Profile.Pt[endIndex].X, 0).X;
                endX = ConvToPicBoxCoord(dp.Profile.Pt[Math.Min(endIndex + dp.InterpolationPoints, dp.Profile.Pt.Count - 1)].X, 0).X;
                gMain.FillRectangle(edgeBrush, Math.Max(startX, OriginPos.X), top, endX - Math.Max(startX, OriginPos.X), zero - top); // (260624Ch)


                //pen = new Pen(Color.FromArgb(128, Color.FromArgb((int)dp.ColorARGB)), 1) { DashStyle = DashStyle.Dash }; // (260624Ch) 旧: Pen 再代入で前の Pen も未破棄
                using var originalPen = new Pen(Color.FromArgb(128, Color.FromArgb((int)dp.ColorARGB)), 1) { DashStyle = DashStyle.Dash }; // (260624Ch)
                if (original.Count > 1)
                    gMain.DrawLines(originalPen, CollectionsMarshal.AsSpan(original)); //260712Cl コピー除去
            }
        }

    }

    // readonly object lockObj = new(); // (261106Ch) Previous Monitor-backed drawing lock.
    private readonly System.Threading.Lock lockObj = new(); // (261106Ch) Dedicated C# 13 lock; all four critical sections retain the same scope.
    // 261111Cl 注: DrawProfile の lock は j ごとのスロット方式にして撤廃したので、lockObj は現在どこからも使われていない
    //プロファイルの描画
    private void DrawProfile()
    {
        var rect = new RectangleD(LowerX, LowerY, UpperX - LowerX, UpperY - LowerY);
        //List<(Pen pen, PointF[] points)> profiles = []; //260317Cl new List<T>() → []
        //List<Pen> profilePens = []; // (260624Ch)
        // 261111Cl 変更: 共有 List に lock して足していたため、描画の重なり順が再描画ごとに変わっていた → j (プロファイル) ごとのスロットに書き、lock をやめて j 順に描画
        List<(Pen pen, PointF[] points)>[] profileSlots = []; // 261111Cl 追加
        List<Pen>[] penSlots = []; // 261111Cl 追加: 後始末用 (finally から見えるよう try の外で宣言)

        try // (260624Ch)
        {
            var checkedItems = dataSet.DataTableProfile.CheckedItems; //260712Cl CheckedItems を1回だけスナップショット
            var showErrorBar = checkBoxErrorBar.Checked;              //260712Cl UI 状態もループ外で読む
            #region 261111Cl 変更前
            //Parallel.For(0, checkedItems.Count, j =>
            //{
            //    var dp = checkedItems[j];
            //    var srcPts = dp.Profile.Pt.Select(p => new PointD(p.X, p.Y + IntervalOfProfiles * j)).ToArray();
            //    if (srcPts.Length > 2)
            //    {
            //        var pen = new Pen(Color.FromArgb(dp.ColorARGB.Value), dp.LineWidth) { LineJoin = LineJoin.Round };
            //        lock (lockObj) profilePens.Add(pen); // (260624Ch)
            //
            //        foreach (var trimmedPts in Geometry.GetPointsWithinRectangle(srcPts, rect).Where(pts => pts.Length > 1))
            //        {
            //            var finalPts = ConvToPicBoxCoord(trimmedPts);
            //            lock (lockObj)
            //                profiles.Add((pen, finalPts));
            //        }
            //
            //        //エラーバー描画
            //        if (showErrorBar && dp.SourceProfile.Err != null && dp.SourceProfile.Err.Count == dp.Profile.Pt.Count)
            //        {
            //            var penErr = new Pen(Color.FromArgb((int)(pen.Color.R * 0.5), (int)(pen.Color.G * 0.5), (int)(pen.Color.B * 0.5)), pen.Width);
            //            lock (lockObj) profilePens.Add(penErr); // (260624Ch)
            //            var errbarWidth = Math.Abs(ConvToPicBoxCoord(srcPts[0]).X - ConvToPicBoxCoord(srcPts[1]).X) / 4;
            //            for (int i = 0; i < srcPts.Length; i++)
            //                if (!double.IsNaN(dp.SourceProfile.Err[i].Y) && rect.IsInside(srcPts[i]))
            //                {
            //                    var maxErr = ConvToPicBoxCoord(srcPts[i].X, srcPts[i].Y + dp.SourceProfile.Err[i].Y);
            //                    var minErr = ConvToPicBoxCoord(srcPts[i].X, srcPts[i].Y - dp.SourceProfile.Err[i].Y);
            //                    lock (lockObj)
            //                    {
            //                        profiles.Add((penErr, [maxErr, minErr])); //260712Cl コレクション式
            //                        profiles.Add((penErr, [new PointF(maxErr.X + errbarWidth, maxErr.Y), new PointF(maxErr.X - errbarWidth, maxErr.Y)]));
            //                        profiles.Add((penErr, [new PointF(minErr.X + errbarWidth, minErr.Y), new PointF(minErr.X - errbarWidth, minErr.Y)]));
            //                    }
            //                }
            //        }
            //    }
            //});
            //
            //profiles.ForEach(p =>
            //{
            //    if (p.points.Length > 1)
            //        gMain.DrawLines(p.pen, p.points);
            //});
            #endregion
            profileSlots = new List<(Pen pen, PointF[] points)>[checkedItems.Count]; // 261111Cl 追加
            penSlots = new List<Pen>[checkedItems.Count]; // 261111Cl 追加
            var azimuth = ShowsAzimuth; // 261202Cl 追加: 並列の中で BindingSource を見ないよう、先に読む
            Parallel.For(0, checkedItems.Count, j =>
            {
                List<(Pen pen, PointF[] points)> lines = profileSlots[j] = []; // 261111Cl このプロファイル専用 (lock 不要)
                List<Pen> pens = penSlots[j] = []; // 261111Cl
                var dp = checkedItems[j];
                if ((dp.Mode == DiffractionProfileMode.Radial) != azimuth) return; // 261202Cl 追加: 選んでいるのと違う種類は描かない (縦のずれ j はそのまま。ProfileOffset と合わせる)
                var srcPts = dp.Profile.Pt.Select(p => new PointD(p.X, p.Y + IntervalOfProfiles * j)).ToArray();
                //if (srcPts.Length > 2) // 261124Cl 変更前: 2 点以下のプロファイル (1 行だけの結合 CSV など) は何も描かなかった
                if (srcPts.Length > 0) // 261124Cl 変更
                {
                    var pen = new Pen(Color.FromArgb(dp.ColorARGB.Value), dp.LineWidth) { LineJoin = LineJoin.Round };
                    pens.Add(pen);

                    foreach (var trimmedPts in Geometry.GetPointsWithinRectangle(srcPts, rect).Where(pts => pts.Length > 1))
                        lines.Add((pen, ConvToPicBoxCoord(trimmedPts)));

                    if (srcPts.Length == 1 && rect.IsInside(srcPts[0])) // 261124Cl 追加: 1 点だけのときは小さな十字で示す
                    {
                        var c = ConvToPicBoxCoord(srcPts[0]);
                        lines.Add((pen, [new PointF(c.X - 4, c.Y), new PointF(c.X + 4, c.Y)]));
                        lines.Add((pen, [new PointF(c.X, c.Y - 4), new PointF(c.X, c.Y + 4)]));
                    }

                    //エラーバー描画
                    //if (showErrorBar && dp.SourceProfile.Err != null && dp.SourceProfile.Err.Count == dp.Profile.Pt.Count) // 261124Cl 変更前
                    // 261124Cl 変更: 変換後の点 (Profile.Pt) には、変換後の σ (Profile.Err。CPS・対数・並べ替えを点と組で済ませたもの) を使う。
                    //   旧は元データの σ (SourceProfile.Err) を足し引きしていたので、CPS や対数の表示でバーの長さが誤り、点数が変わると全部消えていた
                    var errs = dp.Profile.Err;
                    if (showErrorBar && errs != null && errs.Count == dp.Profile.Pt.Count)
                    {
                        var penErr = new Pen(Color.FromArgb((int)(pen.Color.R * 0.5), (int)(pen.Color.G * 0.5), (int)(pen.Color.B * 0.5)), pen.Width);
                        pens.Add(penErr);
                        //var errbarWidth = Math.Abs(ConvToPicBoxCoord(srcPts[0]).X - ConvToPicBoxCoord(srcPts[1]).X) / 4; // 261124Cl 変更前: 1 点だと範囲外
                        var errbarWidth = srcPts.Length > 1 ? Math.Abs(ConvToPicBoxCoord(srcPts[0]).X - ConvToPicBoxCoord(srcPts[1]).X) / 4 : 4; // 261124Cl 変更
                        for (int i = 0; i < srcPts.Length; i++)
                            //if (!double.IsNaN(dp.SourceProfile.Err[i].Y) && rect.IsInside(srcPts[i])) // 261124Cl 変更前
                            if (double.IsFinite(errs[i].Y) && rect.IsInside(srcPts[i])) // 261124Cl 変更
                            {
                                //var maxErr = ConvToPicBoxCoord(srcPts[i].X, srcPts[i].Y + dp.SourceProfile.Err[i].Y); // 261124Cl 変更前
                                //var minErr = ConvToPicBoxCoord(srcPts[i].X, srcPts[i].Y - dp.SourceProfile.Err[i].Y);
                                var maxErr = ConvToPicBoxCoord(srcPts[i].X, srcPts[i].Y + errs[i].Y); // 261124Cl 変更
                                var minErr = ConvToPicBoxCoord(srcPts[i].X, srcPts[i].Y - errs[i].Y);
                                lines.Add((penErr, [maxErr, minErr]));
                                lines.Add((penErr, [new PointF(maxErr.X + errbarWidth, maxErr.Y), new PointF(maxErr.X - errbarWidth, maxErr.Y)]));
                                lines.Add((penErr, [new PointF(minErr.X + errbarWidth, minErr.Y), new PointF(minErr.X - errbarWidth, minErr.Y)]));
                            }
                    }
                }
            });

            foreach (var lines in profileSlots) // 261111Cl j 順 (チェック一覧の順) に描画
                foreach (var p in lines)
                    if (p.points.Length > 1)
                        gMain.DrawLines(p.pen, p.points);
        }
        finally // (260624Ch)
        {
            //foreach (var pen in profilePens) //260712Cl Distinct 不要 (pen/penErr とも生成時に1回だけ Add)
            //    pen.Dispose();
            foreach (var pens in penSlots) // 261111Cl 変更: 例外で途中まででも、作った Pen は全部破棄
                if (pens != null)
                    foreach (var pen in pens)
                        pen.Dispose();
        }
    }


    //バックグラウンドとBgControl位置の描画
    private void DrawProfile_Bg()
    {
        float maxX = pictureBoxMain.Width;
        float minX = OriginPos.X;
        float maxY = pictureBoxMain.Height - OriginPos.Y;
        if (formCrystal != null && formCrystal.checkBoxShowPeakUnderProfile.Checked)
            maxY -= ((int)(formCrystal.numericBoxHeightOfBottomPeak.Value) + 4) * dataSet.DataTableCrystal.CheckedItems.Count;
        float minY = 0;

        if (!ShowBackgroundProfile) return;
        if (BackGroundPointSelectMode)
        {
            using var modeFont = new Font("Tahoma", 8); // (260624Ch)
            using var modeBrush = new SolidBrush(Color.Black); // (260624Ch)
            //gMain.DrawString("Background Control Points Select Mode", new Font("Tahoma", 8), new SolidBrush(Color.Black), new PointF(50, 0)); // (260624Ch) 旧: Font/Brush が未破棄
            gMain.DrawString("Background Control Points Select Mode", modeFont, modeBrush, new PointF(50, 0)); // (260624Ch)
        }
        if (bindingSourceProfile.Position >= 0 && dataSet.DataTableProfile.GetItemChecked(bindingSourceProfile.Position))
        {
            DiffractionProfile2 dp = (DiffractionProfile2)dataSet.DataTableProfile.Items[bindingSourceProfile.Position];
            if (dp.SubtractBackground && ShowBackgroundProfile)
            {
                var color = Color.FromArgb(dp.ColorARGB.Value);
                //var pen = new Pen(Color.FromArgb((255 - (int)((255 - color.R) * 0.5)), (255 - (int)((255 - color.G) * 0.5)), (255 - (int)((255 - color.B) * 0.5))), 1); // (260624Ch) 旧: Pen が未破棄
                using var pen = new Pen(Color.FromArgb((255 - (int)((255 - color.R) * 0.5)), (255 - (int)((255 - color.G) * 0.5)), (255 - (int)((255 - color.B) * 0.5))), 1); // (260624Ch)
                using var pointBrush = new SolidBrush(color); // (260624Ch)

                PointD[] pt;
                if (BackGroundPointSelectMode)
                {

                    pt = dp.ConvertSrcToDest(dp.BgPoints);
                    for (int i = 0; i < pt.Length; i++)
                    {
                        PointF p = ConvToPicBoxCoord(pt[i]);
                        if (p.X > minX - 0.1 && p.X < maxX + 0.1 && p.Y > minY - 0.1 && p.Y < maxY + 0.1)//範囲内であれば
                            //gMain.FillEllipse(new SolidBrush(color), p.X - 5, p.Y - 5, 10, 10); // (260624Ch) 旧: Brush が未破棄
                            gMain.FillEllipse(pointBrush, p.X - 5, p.Y - 5, 10, 10); // (260624Ch)
                    }
                }
                var bgPt = dp.BackgroundProfile.Pt; //260712Cl コピーせず List を直接参照
                //if (bgPt.Count > 2)
                //    for (int i = 0; i < bgPt.Count - 1; i++)
                //        gMain.DrawLine(pen, ConvToPicBoxCoord(bgPt[i]), ConvToPicBoxCoord(bgPt[i + 1]));
                //for (int i = 0; i < dp.BackgroundProfile.Pt.Count - 1; i++)
                //{
                //    gMain.DrawLine(pen, ConvToPicBoxCoord(dp.BackgroundProfile.Pt[i].X, dp.BackgroundProfile.Pt[i].Y + dp.Profile.Pt[i].Y),
                //        ConvToPicBoxCoord(dp.BackgroundProfile.Pt[i + 1].X, dp.BackgroundProfile.Pt[i + 1].Y + dp.Profile.Pt[i + 1].Y));
                //}
                // 261111Cl 変更: 点ごとの DrawLine を、点列を 1 回変換しての DrawLines に (継ぎ目は Pen の LineJoin で結ばれる)
                if (bgPt.Count > 2)
                {
                    var bgPoints = new PointF[bgPt.Count];
                    for (int i = 0; i < bgPoints.Length; i++)
                        bgPoints[i] = ConvToPicBoxCoord(bgPt[i]);
                    gMain.DrawLines(pen, bgPoints);
                }
                if (bgPt.Count > 1)
                {
                    var sumPoints = new PointF[bgPt.Count];
                    for (int i = 0; i < sumPoints.Length; i++)
                        sumPoints[i] = ConvToPicBoxCoord(bgPt[i].X, bgPt[i].Y + dp.Profile.Pt[i].Y);
                    gMain.DrawLines(pen, sumPoints);
                }
            }
        }
    }

    //結晶の計算上のピーク位置の描画
    private void DrawProfile_diffraction()
    {
        if (ShowsAzimuth) return; // 261202Cl 追加: 横軸が方位角 χ のときは、回折線を描かない (位置に意味が無い)
        //Pen pen; // (260624Ch) 旧: ループ内生成 Pen が未破棄

        int checkedCrystalCount = dataSet.DataTableCrystal.CheckedItems.Count; //260712Cl メモリ: 面ループ内の CheckedItems 再構築を回避
        //チェックしている結晶の描画位置を計算
        var crystals = dataSet.DataTableCrystal.Items; // 261111Cl 追加: Items (毎回全行から List を作る) をループ前に 1 回だけ取得
        foreach (int i in dataSet.DataTableCrystal.CheckedIndices)
        {
            //var cry = dataSet.DataTableCrystal.Items[i];
            var cry = crystals[i]; // 261111Cl
            if (!blinkFlag || !blinkingCrystals.Contains(i))
                if (cry.Plane != null)
                {
                    if (formCrystal.checkBoxVariableRatioOfIntensity.Checked && cry.DiffractionPeakIntensity == -1)//強度変化があって初期化されていないとき
                        cry.DiffractionPeakIntensity = UpperY;

                    //var font = new Font("Tahoma", 8); // (260624Ch) 旧: Font が未破棄
                    using var font = new Font("Tahoma", 8); // (260624Ch)
                    //var br = new SolidBrush(Color.FromArgb(cry.Argb)); // (260624Ch) 旧: Brush が未破棄
                    using var br = new SolidBrush(Color.FromArgb(cry.Argb)); // (260624Ch)
                    using var verticalFormat = new StringFormat(StringFormatFlags.DirectionVertical); // (260624Ch)
                    // 260712Cl メモリ: Pen を結晶ごとに最大2本へ巻き上げ (面ごとの生成を廃止)
                    using var basePen = new Pen(Color.FromArgb(cry.Argb), i == bindingSourceCrystal.Position ? 3f : 1f);
                    using var selectedPen = new Pen(Color.FromArgb(cry.Argb), 5f);
                    var JustBeforePt = new PointF(-10, -10);
                    int shiftY = 40;
                    for (int j = 0; j < cry.Plane.Count; j++)
                    {
                        cry.Plane[j].XCalc = HorizontalAxisConverter.ConvertFromD(cry.Plane[j].d, HorizontalAxisProperty);

                        if (cry.Plane[j].XCalc > LowerX && cry.Plane[j].XCalc < UpperX)
                        {
                            //ここから線の部分
                            //pen = i == bindingSourceCrystal.Position ? // (260624Ch) 旧: Pen が未破棄
                            //     new Pen(Color.FromArgb(cry.Argb), j == SelectedPlaneIndex ? 5f : 3f) :
                            //     new Pen(Color.FromArgb(cry.Argb), 1f);
                            var pen = (i == bindingSourceCrystal.Position && j == SelectedPlaneIndex) ? selectedPen : basePen; //260712Cl 巻き上げた basePen/selectedPen を選択

                            if (!double.IsNaN(cry.Plane[j].XCalc))
                            {
                                if (!formCrystal.checkBoxInvisibleWeakPeak.Checked || (double)formCrystal.numericBoxThresholdIntesity.Value * 0.01 < cry.Plane[j].Intensity)
                                {
                                    if (formCrystal.checkBoxShowPeakOverProfiles.Checked)
                                    {
                                        float zero = formCrystal.checkBoxShowPeakUnderProfile.Checked ?//描画範囲の最低強度位置のピクセル
                                            pictureBoxMain.Height - OriginPos.Y - checkedCrystalCount * (HeightOfBottomPeaks + 4) : //260712Cl 巻き上げた checkedCrystalCount を使用
                                            pictureBoxMain.Height - OriginPos.Y;

                                        float top = 0;
                                        float xPos = ConvToPicBoxCoord(cry.Plane[j].XCalc, 0).X;

                                        if (cry.FlexibleMode)//flexibleCrystal選択時
                                            top = ConvToPicBoxCoord(cry.Plane[j].XCalc, UpperY).Y;
                                        else if (formCrystal.checkBoxCalculateIntensity.Checked && cry.Plane[j].Intensity >= 0)
                                        {
                                            if (formCrystal.checkBoxVariableRatioOfIntensity.Checked)//強度変化があるとき
                                                top = ConvToPicBoxCoord(cry.Plane[j].XCalc, cry.Plane[j].Intensity * cry.DiffractionPeakIntensity).Y;
                                            else //強度変化がない時
                                                top = (float)((1 - cry.Plane[j].Intensity) * zero);
                                        }
                                        else //強度の計算がない時
                                            top = ConvToPicBoxCoord(cry.Plane[j].XCalc, UpperY).Y;

                                        if (top < zero)
                                            gMain.DrawLine(pen, xPos, zero, xPos, top);

                                        //字の部分
                                        if (bindingSourceCrystal.Position != 0 && formCrystal.checkBoxShowPeakIndices.Checked && (formCrystal.radioButtonAllCheckedCrystals.Checked || i == bindingSourceCrystal.Position))
                                        {
                                            if (!formCrystal.checkBoxInvisibleWeakPeak.Checked || (double)formCrystal.numericBoxThresholdIntesity.Value * 0.01 < cry.Plane[j].Intensity)
                                            {
                                                var pt = new PointF(xPos, top);
                                                if (pt.Y < 0)
                                                    pt.Y = 0;
                                                if (pt.X - JustBeforePt.X < 6 && pt.Y - JustBeforePt.Y < 20 && pt.Y - JustBeforePt.Y > -40)//字がかぶらないようにするための措置
                                                {
                                                    pt.Y += shiftY;
                                                    shiftY += 40;
                                                }
                                                else
                                                    shiftY = 40;
                                                if (cry.Plane[j].strHKL != null)
                                                {
                                                    if (pt.Y + cry.Plane[j].strHKL.Length * 5.5 > pictureBoxMain.Height - OriginPos.Y)
                                                        pt.Y = pictureBoxMain.Height - OriginPos.Y - cry.Plane[j].strHKL.Length * 5.5f;

                                                    //gMain.DrawString(cry.Plane[j].strHKL, font, br, pt, new StringFormat(StringFormatFlags.DirectionVertical)); // (260624Ch) 旧: StringFormat が未破棄
                                                    gMain.DrawString(cry.Plane[j].strHKL, font, br, pt, verticalFormat); // (260624Ch)
                                                }
                                                JustBeforePt = pt;
                                            }
                                        }
                                    }
                                }

                                if (formCrystal.checkBoxShowPeakUnderProfile.Checked)
                                {
                                    int n = dataSet.DataTableCrystal.ConvertRawIndexToCheckedIndex(i);
                                    gMain.DrawLine(pen,
                                        ConvToPicBoxCoord(cry.Plane[j].XCalc, 0).X, pictureBoxMain.Height - (HeightOfBottomPeaks + 4) * n - 1 - OriginPos.Y,
                                        ConvToPicBoxCoord(cry.Plane[j].XCalc, 0).X, pictureBoxMain.Height - (HeightOfBottomPeaks + 4) * (n + 1) + 3 - OriginPos.Y);
                                }
                            }
                        }
                    }
                }

        }
    }

    //フィッティング曲線の描画
    private void DrawProfile_Fitting()
    {
        if ((ShowBackgroundProfile && BackGroundPointSelectMode) || ShowsAzimuth // 261202Cl: χ の表示では当てはめの曲線を描かない
            || bindingSourceCrystal.Position < 0 || bindingSourceProfile.Position < 0
            || !dataSet.DataTableProfile.GetItemChecked(bindingSourceProfile.Position)
            || !toolStripButtonFittingParameter.Checked)
            return;
        double step = ConvToRealCoord(1, 0).X - ConvToRealCoord(0, 0).X;

        //現在のフィッティング対象のプロファイルを探して下駄を計算する
        float basePosition = dataSet.DataTableProfile.ConvertRawIndexToCheckedIndex(bindingSourceProfile.Position) * IntervalOfProfiles;
        if (basePosition < 0) return;

        var dp = (DiffractionProfile2)dataSet.DataTableProfile.Rows[bindingSourceProfile.Position][1];

        var color = Color.FromArgb(dp.ColorARGB.Value);
        //var penSubtraction = new Pen(Color.FromArgb((255 - (int)((255 - color.R) * 0.3)), (255 - (int)((255 - color.G) * 0.3)), (255 - (int)((255 - color.B) * 0.3))), dp.LineWidth); // (260624Ch) 旧: Pen が未破棄
        using var penSubtraction = new Pen(Color.FromArgb((255 - (int)((255 - color.R) * 0.3)), (255 - (int)((255 - color.G) * 0.3)), (255 - (int)((255 - color.B) * 0.3))), dp.LineWidth); // (260624Ch)
        penSubtraction.LineJoin = LineJoin.Round;


        List<Plane> planeList = []; //260317Cl new List<T>() → []

        //先ず、fittigチェックの結晶面を探す。
        foreach (var cry in dataSet.DataTableCrystal.CheckedItems) //260712Cl getter 1回化 + 中間 ToArray 削除
            planeList.AddRange(cry.Plane.Where(p => p.IsFittingChecked));

        //simpleモードのものだけ抜き出して、描画
        foreach (Plane p in planeList.Where(p => p.SerchOption == PeakFunctionForm.Simple && !p.simpleParameter.IsNaN && !double.IsNaN(p.simpleParameter.X)))
        {
            PointF pt = ConvToPicBoxCoord(p.simpleParameter.X, p.simpleParameter.Y + basePosition);
            using var brush = new SolidBrush(p.peakFunction.Color); // (260624Ch)
            //gMain.FillEllipse(new SolidBrush(p.peakFunction.Color), pt.X - 4, pt.Y - 8, 8, 8); // (260624Ch) 旧: Brush が未破棄
            gMain.FillEllipse(brush, pt.X - 4, pt.Y - 8, 8, 8); // (260624Ch)
        }

        //シンプルモードじゃないやつを抜き出す
        Plane[] planeList2 = planeList.Where(p => p.SerchOption != PeakFunctionForm.Simple).ToArray();
        if (planeList2.Length == 0)
            return;

        for (int i = 0; i < planeList2.Length; i++)
            planeList2[i].peakFunction.RenewParameter();

        try
        {
            //グループごとに描画
            int minGroup = planeList2.Min(p => p.peakFunction.GroupIndex); //260712Cl ループ外へ巻き上げ
            int maxGroup = planeList2.Max(p => p.peakFunction.GroupIndex);
            for (int i = minGroup; i <= maxGroup; i++)
            {
                //i番目のグループを抜き出す。
                Plane[] planeList3 = planeList.Where(p => p.peakFunction.GroupIndex == i).ToArray();

                if (planeList3.Length != 0)
                {
                    //まず、バックグラウンドと、減算プロファイルを描く
                    List<PointF> subtraction = []; //260317Cl new List<T>() → []
                    List<PointF> background = []; //260317Cl new List<T>() → []
                    double minX = Math.Max(planeList3.Min(p => p.XCalc - p.SerchRange * formFitting.SerchRangeFactor), ConvToRealCoord(OriginPos.X, 0).X);
                    double maxX = Math.Min(planeList3.Max(p => p.XCalc + p.SerchRange * formFitting.SerchRangeFactor), ConvToRealCoord(pictureBoxMain.Width, 0).X);

                    for (int k = 0; k < dp.Profile.Pt.Count && dp.Profile.Pt[k].X < maxX; k++)
                        if (dp.Profile.Pt[k].X > minX)
                        {
                            if (!double.IsNaN(planeList3[0].peakFunction.X))
                                background.Add(ConvToPicBoxCoord(dp.Profile.Pt[k].X, planeList3[0].peakFunction.B1 + planeList3[0].peakFunction.B2 * (dp.Profile.Pt[k].X - planeList3[0].peakFunction.X) + basePosition));

                            double y = 0;
                            for (int j = 0; j < planeList3.Length; j++)
                                y += planeList3[j].peakFunction.GetValue(dp.Profile.Pt[k].X, false);
                            if (!double.IsNaN(y))
                                subtraction.Add(ConvToPicBoxCoord(dp.Profile.Pt[k].X, dp.Profile.Pt[k].Y - y + basePosition));
                        }

                    if (subtraction.Count > 1)
                        gMain.DrawLines(penSubtraction, CollectionsMarshal.AsSpan(subtraction)); //260712Cl コピー除去 (ReadOnlySpan オーバーロード)

                    if (background.Count > 1)
                        gMain.DrawLines(penSubtraction, CollectionsMarshal.AsSpan(background));

                    //個々のフィッティングカーブを描く
                    foreach (Plane p in planeList3)
                    {
                        //var penPeak = new Pen(p.peakFunction.Color, 2f); // (260624Ch) 旧: Pen が未破棄
                        using var penPeak = new Pen(p.peakFunction.Color, 2f); // (260624Ch)
                        List<PointF> peaks = []; //260317Cl new List<T>() → []
                        var startTheta = Math.Max(p.XCalc - p.SerchRange * formFitting.SerchRangeFactor, ConvToRealCoord(OriginPos.X, 0).X);
                        var endTheta = Math.Min(p.XCalc + p.SerchRange * formFitting.SerchRangeFactor, ConvToRealCoord(pictureBoxMain.Width, 0).X);
                        if (ConvToPicBoxCoord(startTheta, 0).X < pictureBoxMain.Width || ConvToPicBoxCoord(endTheta, 0).X > 0)
                        {
                            if (p.peakFunction.Hk != 0 && !double.IsNaN(p.peakFunction.X))
                            {
                                for (double k = startTheta; k < endTheta; k += step)
                                    peaks.Add(ConvToPicBoxCoord(k, p.peakFunction.GetValue(k, false) + p.peakFunction.B1 + p.peakFunction.B2 * (k - p.peakFunction.X) + basePosition));
                                if (peaks.Count > 1)
                                    gMain.DrawLines(penPeak, CollectionsMarshal.AsSpan(peaks)); //260712Cl コピー除去
                            }
                        }
                    }
                }
            }
        }
        catch { }
    }

    // 260712Cl メモリ: 描画ホットパスで共有する不変 Font (アプリ寿命保持のため Dispose 不要)
    private static readonly Font tahoma8 = new("Tahoma", 8);

    //目盛りを描画する部分
    private void DrawGradiation()
    {
        if (UpperX - LowerX <= 0) return;

        double AngleGradiation = 1;//ここより角度目盛りの描画
        double d = (UpperX - LowerX);
        int maxDivisionNumber = (pictureBoxMain.Width) / (d > 0.1 ? 40 : 60) + 1;
        if (maxDivisionNumber < 1 || double.IsNaN(maxDivisionNumber)) return;
        double unit = Math.Pow(10, Math.Floor(Math.Log10(d / maxDivisionNumber)));

        if (d / unit < maxDivisionNumber) AngleGradiation = unit;
        else if (d / unit / 2 < maxDivisionNumber) AngleGradiation = unit * 2;
        else if (d / unit / 5 < maxDivisionNumber) AngleGradiation = unit * 5;
        else AngleGradiation = unit * 10;

        string format = "0.";
        int decimalPlaces = AngleGradiation >= 1 ? 0 : Math.Abs((int)Math.Floor((Math.Log10(AngleGradiation))));
        for (int i = 0; i < decimalPlaces; i++) format += "0";

        //var pen = new Pen(colorControlScaleLine.Color, 1); // (260624Ch) 旧: Pen 再代入で未破棄
        using var pen = new Pen(colorControlScaleLine.Color, 1); // (260624Ch)
        using var textBrush = new SolidBrush(colorControlScaleText.Color); // (260624Ch)

        gMain.DrawLine(pen, OriginPos.X, pictureBoxMain.Height - OriginPos.Y, pictureBoxMain.Width, pictureBoxMain.Height - OriginPos.Y);
        //using Font strFont = new(new FontFamily("tahoma"), 8); // (260624Ch) 旧: FontFamily が未破棄
        var strFont = tahoma8; //260712Cl 生成/破棄を廃し static キャッシュを参照
        for (int i = (int)(LowerX / AngleGradiation) + 1; i < UpperX / AngleGradiation; i++)
        {
            float x = ConvToPicBoxCoord(i * AngleGradiation, 0).X;
            if (x > pictureBoxMain.Width || x < 0) break;
            gMain.DrawLine(pen, x, pictureBoxMain.Height - OriginPos.Y, x, pictureBoxMain.Height - OriginPos.Y + 5);
            if (i * AngleGradiation > 1000)
                format = "#," + format;
            //gMain.DrawString(Math.Round(i * AngleGradiation, 5).ToString(format), strFont, new SolidBrush(colorControlScaleText.Color), x - 2, pictureBoxMain.Height - OriginPos.Y + 5); // (260624Ch) 旧: Brush が未破棄
            gMain.DrawString(Math.Round(i * AngleGradiation, 5).ToString(format), strFont, textBrush, x - 2, pictureBoxMain.Height - OriginPos.Y + 5); // (260624Ch)
            if (checkBoxShowScaleLine.Checked)
                gMain.DrawLine(pen, ConvToPicBoxCoord(i * AngleGradiation, 0).X, pictureBoxMain.Height - OriginPos.Y, x, 0);
        }

        double IntensityGradiation = 1;//ここより強度目盛りの描画

        d = (UpperY - LowerY);
        maxDivisionNumber = (pictureBoxMain.Height - 20) / 30 + 1;
        if (maxDivisionNumber < 1 || double.IsNaN(maxDivisionNumber)) return;
        unit = Math.Pow(10, Math.Floor(Math.Log10(d / maxDivisionNumber)));

        if (d / unit < maxDivisionNumber) IntensityGradiation = unit;
        else if (d / unit / 2 < maxDivisionNumber) IntensityGradiation = unit * 2;
        else if (d / unit / 5 < maxDivisionNumber) IntensityGradiation = unit * 5;
        else IntensityGradiation = unit * 10;

        if (double.IsInfinity(IntensityGradiation)) return;

        decimalPlaces = IntensityGradiation >= 1 ? 0 : Math.Abs((int)Math.Floor((Math.Log10(IntensityGradiation))));
        format = "0.";
        for (int i = 0; i < decimalPlaces; i++) format += "0";

        gMain.DrawLine(pen, OriginPos.X, 0, OriginPos.X, pictureBoxMain.Height - OriginPos.Y);

        for (int i = (int)(LowerY / IntensityGradiation) + 1; i < UpperY / IntensityGradiation; i++)
        {
            float y = ConvToPicBoxCoord(0, i * IntensityGradiation).Y;
            if (y > pictureBoxMain.Height || y < 0) break;
            gMain.DrawLine(pen, OriginPos.X - 8, y, OriginPos.X, y);
            if (i * IntensityGradiation > 1000)
                format = "#," + format;
            //gMain.DrawString((i * IntensityGradiation).ToString(format), strFont, new SolidBrush(colorControlScaleText.Color), 0, y - 6); // (260624Ch) 旧: Brush が未破棄
            gMain.DrawString((i * IntensityGradiation).ToString(format), strFont, textBrush, 0, y - 6); // (260624Ch)
            if (checkBoxShowScaleLine.Checked)
                gMain.DrawLine(pen, OriginPos.X - 8, y, pictureBoxMain.Width, y);
        }
    }
    #endregion

    #region 各結晶の描画範囲内の回折線の位置計算

    //各結晶の描画範囲内の回折線の位置計算
    public void InitializeCrystalPlane()
    {
        if (ShowsAzimuth) return; // 261202Cl 追加: 横軸が方位角 χ のときは回折線を作らない (χ を 2θ・d とみなした範囲で、数千本の面を作っていた)。同心円積分に戻すと作り直す
        //nm単位
        double dMin = 1, dMax = 1;

        var val1 = HorizontalAxisConverter.ConvertToD(MinimalX, HorizontalAxisProperty);
        var val2 = HorizontalAxisConverter.ConvertToD(MaximalX, HorizontalAxisProperty);

        dMin = Math.Min(val1, val2);
        dMin = Math.Max(dMin, 0.01);

        dMax = Math.Max(val1, val2);
        if (dMax < 0)
            dMax = 1000;

        var crystals = dataSet.DataTableCrystal.Items; // 261111Cl 追加: Items (毎回全行から List を作る) をループ前に 1 回だけ取得
        //for (int i = 1; i < dataSet.DataTableCrystal.Items.Count; i++)
        for (int i = 1; i < crystals.Count; i++) // 261111Cl
        {
            if (dataSet.DataTableCrystal.GetItemChecked(i))
            {
                //Crystal cry = dataSet.DataTableCrystal.Items[i];
                Crystal cry = crystals[i]; // 261111Cl

                //if (formCrystal.radioButtonAngleThreshold.Checked) // 261202Cl 変更前
                //    cry.SetPlanes(dMax, dMin, true, true, false, formCrystal.checkBoxCombineSameDspacingPeaks.Checked, HorizontalAxis.Angle,
                //        (double)formCrystal.numericBoxAngleThreshold.Value / 180 * Math.PI, horizontalAxisUserControl.WaveLength);
                //else if (formCrystal.radioButtonEnergyThreshold.Checked)
                //    cry.SetPlanes(dMax, dMin, true, true, false, formCrystal.checkBoxCombineSameDspacingPeaks.Checked, HorizontalAxis.EnergyXray,
                //       (double)formCrystal.numericBoxEnergyThreshold.Value, horizontalAxisUserControl.TakeoffAngle);
                // 261202Cl 変更 (作者の指示): 「近接するピークを結合」がしきい値 > 0 で働くときはそれで結合する (d 値の等しい反射も含む)。
                //   そうでなければ、「完全に d 値の等しいピークは結合」(既定でオン) のとき、d の差が丸めの誤差 (1e-10 nm) 以下の反射を 1 本にする。
                //   反射の一覧は点群で作るので、結晶学的に等価でない反射 (対称心の無い結晶の hkl と -h-k-l、点群 23 の 120 と 210 など) は別の反射として残り、結合しても指数は「1 1 1 + 1 1 -1」のように示される
                var adjacent = formCrystal.checkBoxCombineSameDspacingPeaks.Checked;
                if (adjacent && formCrystal.radioButtonAngleThreshold.Checked && formCrystal.numericBoxAngleThreshold.Value > 0)
                    cry.SetPlanes(dMax, dMin, true, true, false, true, HorizontalAxis.Angle,
                        (double)formCrystal.numericBoxAngleThreshold.Value / 180 * Math.PI, horizontalAxisUserControl.WaveLength);
                else if (adjacent && formCrystal.radioButtonEnergyThreshold.Checked && formCrystal.numericBoxEnergyThreshold.Value > 0)
                    cry.SetPlanes(dMax, dMin, true, true, false, true, HorizontalAxis.EnergyXray,
                       (double)formCrystal.numericBoxEnergyThreshold.Value, horizontalAxisUserControl.TakeoffAngle);
                else
                    cry.SetPlanes(dMax, dMin, true, true, false, formCrystal.checkBoxCombineIdenticalDspacingPeaks.Checked, HorizontalAxis.d, 1e-10, 0);

                if (formCrystal.checkBoxVariableRatioOfIntensity.Checked == false)
                    cry.DiffractionPeakIntensity = UpperY;
                cry.SetPeakIntensity(WaveSource, WaveColor, WaveLength, null);
            }
        }
    }

    #endregion

    #region 座標変換関数
    //private PointF ConvToPicBoxCoord(double x, double y) // 261201Cl 変更前
    internal PointF ConvToPicBoxCoord(double x, double y)
    {//プロファイル座標をピクチャーボックスの座標系に変換
        return new PointF(
            (float)((pictureBoxMain.Width - OriginPos.X) / (UpperX - LowerX) * (x - LowerX)) + OriginPos.X,
            (float)(pictureBoxMain.Height - OriginPos.Y - BottomMargin - (pictureBoxMain.Height - OriginPos.Y - BottomMargin) * (y - LowerY) / (UpperY - LowerY)));
    }
    private PointF ConvToPicBoxCoord(PointD p)
    {//プロファイル座標をピクチャーボックスの座標系に変換
        return new PointF(
            (float)((pictureBoxMain.Width - OriginPos.X) / (UpperX - LowerX) * (p.X - LowerX)) + OriginPos.X,
            (float)((pictureBoxMain.Height - OriginPos.Y - BottomMargin) * (1 - (p.Y - LowerY) / (UpperY - LowerY))));
    }
    private PointF[] ConvToPicBoxCoord(PointD[] p)
    {//プロファイル座標をピクチャーボックスの座標系に変換 (配列から配列へ)
        var coeffX1 = (pictureBoxMain.Width - OriginPos.X) / (UpperX - LowerX);
        var coeffX2 = -coeffX1 * LowerX + OriginPos.X;
        var coeffY1 = pictureBoxMain.Height - OriginPos.Y - BottomMargin;
        var coeffY2 = -coeffY1 / (UpperY - LowerY);
        var coeffY3 = coeffY1 - coeffY2 * LowerY;
        return p.Select(e => new PointF((float)(coeffX1 * e.X + coeffX2), (float)(coeffY3 + coeffY2 * e.Y))).ToArray();
    }


    //private PointD ConvToRealCoord(int x, int y) // 261201Cl 変更前
    internal PointD ConvToRealCoord(int x, int y)
    {//ピクチャーボックスの座標系をプロファイル座標に変換
        return new PointD(
            (double)(x - OriginPos.X) / (pictureBoxMain.Width - OriginPos.X) * (UpperX - LowerX) + LowerX,
            (double)(pictureBoxMain.Height - y - OriginPos.Y - BottomMargin) / (pictureBoxMain.Height - OriginPos.Y - BottomMargin) * (UpperY - LowerY) + LowerY);
    }
    /// <summary>
    /// プロファイル座標の横軸をd値(nm)に変換( 縦軸はそのまま)
    /// </summary>
    /// <param name="pt"></param>
    /// <returns></returns>
    public PointD ConvToDspacing(PointD pt)
    {
        //if (AxisMode == HorizontalAxis.Angle)
        //    pt.X = WaveLength / 2 / Math.Sin(pt.X / 360 * Math.PI);
        //else if (AxisMode == HorizontalAxis.EnergyXray)
        //    pt.X = HorizontalAxisConverter.XrayEnergyToD(pt.X, TakeoffAngle);
        //else if (AxisMode == HorizontalAxis.NeutronTOF)
        //    pt.X = HorizontalAxisConverter.NeutronTofToD(pt.X, TofAngle, TofLength);
        //else if (AxisMode == HorizontalAxis.d)
        //    pt.X = pt.X / 10;

        pt.X = HorizontalAxisConverter.ConvertToD(pt.X, HorizontalAxisProperty);
        return pt;
    }

    #endregion

    #region マウス操作
    //マウスボタンが押されたとき
    private void pictureBoxMain_MouseDown(object sender, System.Windows.Forms.MouseEventArgs e)
    {
        pictureBoxMain.Focus();
        var pt = ConvToRealCoord(e.X, e.Y);

        if (formPhaseFinder is { Picking: true }) // 261201Cl 追加: 「結晶相検索」でピークを拾っている間。背景点・回折線・マスクの編集には渡さず、拡大と移動だけを許す
        {
            if (formPhaseFinder.GraphMouseDown(e, pt)) return;
            if (e.Button == MouseButtons.Right)
            {
                MouseRangingMode = true;
                mouseRangeStart = mouseRangeEnd = e.Location;
            }
            else if (e.Button == MouseButtons.Middle)
            {
                MouseMovingMode = true;
                mouseMovingStartPt = pt;
                pictureBoxMain.Cursor = Cursors.SizeAll;
            }
            return;
        }

        #region Bg点モード
        if (ShowBackgroundProfile && BackGroundPointSelectMode && formProfile.Visible)//Bg点モードのとき
        {
            if (e.Button == MouseButtons.Left && e.Clicks == 2 && bindingSourceProfile.Position >= 0)
            {//左ダブルクリックのときはBg点追加
                DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
                dp.AddBgPoints(pt);
                dp.SetBackGroundProfile();
                formProfile.UpdateDependents(dp); // 261201Cl 追加
                Draw();
            }
            else if (e.Button == MouseButtons.Left && e.Clicks == 1 && bindingSourceProfile.Position >= 0)
            { //左シングルクリックのときBg点選択
                DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
                double dev = pt.X - ConvToRealCoord(e.X - 3, e.Y).X;
                int i = SearchPt(new PointD(e.X, e.Y), dp.ConvertSrcToDest(dp.BgPoints), 3);
                if (i >= 0)
                {
                    SelectedBgPtIndex = i;
                    IsBgPtSelected = true;
                    return;
                }
            }
            else if (e.Button == MouseButtons.Right && e.Clicks == 1 && bindingSourceProfile.Position >= 0)
            {//右シングルでかつバックグラウンド設定モードのとき
                DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
                int i = SearchPt(new PointD(e.X, e.Y), dp.ConvertSrcToDest(dp.BgPoints), 5);
                if (i >= 0)
                {
                    dp.DeleteBgPoints(i);
                    dp.SetBackGroundProfile();
                    formProfile.UpdateDependents(dp); // 261201Cl 追加
                    Draw();
                    return;
                }
            }
        }//Bg点モード終了
        #endregion

        //Diffractionモード
        //else if (e.Button == MouseButtons.Left && e.Clicks == 1 && SelectedCrystalIndex > 0) // 261202Cl 変更前
        else if (!ShowsAzimuth && e.Button == MouseButtons.Left && e.Clicks == 1 && SelectedCrystalIndex > 0) // 261202Cl 変更: χ の表示では回折線をつかまない (χ を 2θ・d とみなして格子定数を変えていた)
        {
            var cry = (Crystal)((DataRowView)bindingSourceCrystal.Current).Row[1];
            int i;
            double dev = pt.X - ConvToRealCoord(e.X - 3, e.Y).X;
            if (formCrystal.checkBoxCalculateIntensity.Checked && cry.Plane != null && cry.Plane.Count > 0 && cry.Plane[0].Intensity > 0)
                i = SearchPlaneNo(pt.X, pt.Y, cry, dev);//強度計算している場合
            else
                i = SearchPlaneNo(pt.X, cry, dev);//強度計算していない場合
            if (i >= 0)
            {
                SelectedPlaneIndex = i;
                IsPlaneSelected = true;
                if (formFitting.Visible)
                    formFitting.SelectedPlaneIndex = i;
                Draw();
                return;
            }
        }
        //else if (SelectedCrystalIndex == 0 && dataSet.DataTableCrystal.GetItemChecked(0))//flexibleCrystalを選択時 // 261202Cl 変更前
        else if (!ShowsAzimuth && SelectedCrystalIndex == 0 && dataSet.DataTableCrystal.GetItemChecked(0))//flexibleCrystalを選択時 // 261202Cl 変更: χ の表示では面を足さない・動かさない
        {
            var cry = (Crystal)((DataRowView)bindingSourceCrystal.Current).Row[1];
            if (e.Button == MouseButtons.Left && e.Clicks == 1)//選択
            {
                double dev = pt.X - ConvToRealCoord(e.X - 3, e.Y).X;
                var i = SearchPlaneNo(pt.X, cry, dev);//強度計算していない場合
                if (i >= 0)
                {
                    SelectedPlaneIndex = i;
                    IsPlaneSelected = true;
                    if (formFitting.Visible)
                        formFitting.SelectedPlaneIndex = i;
                    Draw();
                    return;
                }
            }
            //追加.
            if (e.Button == MouseButtons.Left && e.Clicks == 2)//何もないところでダブルクリックした場合
            {
                cry.Plane.Add(new Plane
                {
                    XCalc = pt.X,
                    d = ConvToDspacing(pt).X,
                    Intensity = 1,
                    SerchOption = PeakFunctionForm.PseudoVoigt
                });
                cry.Plane.Sort();

                formFitting.ChangeCrystalFromMainForm();

                var i = SearchPlaneNo(pt.X, cry, 0.0001);//強度計算していない場合
                if (i >= 0)
                {
                    SelectedPlaneIndex = i;
                    IsPlaneSelected = true;
                    if (formFitting.Visible)
                        formFitting.SelectedPlaneIndex = i;
                }

                Draw();
                return;
            }
            //削除
            if (e.Button == MouseButtons.Right & e.Clicks == 1)
            {
                double dev = pt.X - ConvToRealCoord(e.X - 3, e.Y).X;
                int i = SearchPlaneNo(pt.X, cry, dev);//強度計算していない場合
                if (i >= 0)
                {
                    cry.Plane.RemoveAt(i);
                    cry.Plane.Sort();
                    formFitting.ChangeCrystalFromMainForm();
                    Draw();
                    return;
                }
            }
            Draw();
        }

      
        if (e.Button == MouseButtons.Right)
        {
            MouseRangingMode = true;
            mouseRangeStart = new Point(e.X, e.Y);
            mouseRangeEnd = new Point(e.X, e.Y);
            return;
        }

        if (MaskingMode && formProfile.Visible && formProfile.checkBoxShowMaskedRange.Checked && e.Button == MouseButtons.Left)
        {
            double dev = pt.X - ConvToRealCoord(e.X - 3, e.Y).X;
            int[] i = SearchMaskBoundary(pt.X, formProfile.GetMaskRanges(), dev);//強度計算していない場合
            if (i[0] < 0)
            {
                double x = ConvToRealCoord(e.X, 0).X;
                formProfile.AddMaskRange(new DiffractionProfile2.MaskingRange(x, x));
                formProfile.SortMaskRanges();
                i = SearchMaskBoundary(pt.X, formProfile.GetMaskRanges(), dev);
            }
            if (i[0] >= 0)
                SelectedMaskingBoundaryIndex = i;
            formProfile.SelectedMaskIndex = SelectedMaskingBoundaryIndex[0];
            return;
        }


        if (e.Button == MouseButtons.Middle || e.Button == MouseButtons.Left)
        {
            MouseMovingMode = true;
            mouseMovingStartPt = pt;
            pictureBoxMain.Cursor = Cursors.SizeAll;
            return;
        }

    }


    //マウスの右クリックを連打して描画範囲を広げる時のカウンター
    int rightClickCounter = 0;
    readonly Stopwatch rightClickStopWatch = new();

    /// <summary>
    /// マウスボタンがあがったとき
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void pictureBoxMain_MouseUp(object sender, System.Windows.Forms.MouseEventArgs e)
    {
        if (IsPlaneSelected)
        {
            InitializeCrystalPlane();

            SetFormEOS();
            SetFormCrystal(false);
            formFitting.ChangeCrystalFromMainForm();

            Draw();
        }

        if (IsBgPtSelected && CurrentProfile is { } moved) // 261201Cl 追加: 背景点を動かし終えたとき
        {
            formProfile.UpdateDependents(moved);
            Draw();
        }
        IsPlaneSelected = false;
        IsBgPtSelected = false;
        MouseMovingMode = false;

        if (MaskingMode)
        {
            if (SelectedMaskingBoundaryIndex[0] >= 0)
            {
                var ranges = formProfile.GetMaskRanges();
                if (ranges[SelectedMaskingBoundaryIndex[0]].Maximum == ranges[SelectedMaskingBoundaryIndex[0]].Minimum)
                    formProfile.DeleteMaskRange(SelectedMaskingBoundaryIndex[0]);
            }
            SelectedMaskingBoundaryIndex = [-1, -1];
            Draw();
        }

        if (MouseRangingMode)
        {
            MouseRangingMode = false;
            mouseRangeEnd = new Point(e.X, e.Y);
            if (Math.Abs(mouseRangeEnd.X - mouseRangeStart.X) < 3 || Math.Abs(mouseRangeEnd.Y - mouseRangeStart.Y) < 3)
            {//選択範囲が小さかったら縮小
                double tempLowerX = LowerX, tempUpperX = UpperX, tempLowerY = LowerY, tempUpperY = UpperY;

                LowerX = Math.Max(MinimalX, tempLowerX * 1.5 - tempUpperX * 0.5);
                UpperX = Math.Min(MaximalX, tempUpperX * 1.5 - tempLowerX * 0.5);
                LowerY = Math.Max(MinimalY, (tempLowerY * 1.5 - tempUpperY * 0.5));
                UpperY = Math.Min(MaximalY, (tempUpperY * 1.5 - tempLowerY * 0.5));
                if (LowerY > UpperY)
                {
                    LowerY = tempLowerY - 0.000001;
                    UpperY = tempUpperY + 0.000001;
                }

                if (!formCrystal.checkBoxVariableRatioOfIntensity.Checked)
                    foreach (Crystal crystal in dataSet.DataTableCrystal.CheckedItems)
                        crystal.DiffractionPeakIntensity = UpperY;

                if (LowerX == MinimalX && UpperX == MaximalX && LowerY == MinimalY && UpperY == MaximalY)
                {
                    long elapsedMilliseconds = rightClickStopWatch.ElapsedMilliseconds;
                    rightClickStopWatch.Restart();
                    if (elapsedMilliseconds < 200 && rightClickCounter++ > 3)
                    {
                        rightClickCounter = 0;
                        MaximalX *= 1.2;
                        InitializeCrystalPlane();
                    }
                }

                Draw();
                // SetRangeTextBox();
            }
            else if (Math.Abs(mouseRangeEnd.X - mouseRangeStart.X) < 10 || Math.Abs(mouseRangeEnd.Y - mouseRangeStart.Y) < 10)
            {//選択範囲が中途半端だったら
                MouseRangingMode = false;
                pictureBoxMain.Refresh();
            }
            else //拡大
            {
                var xmax = ConvToRealCoord(Math.Max(mouseRangeStart.X, mouseRangeEnd.X), 1).X;
                var xmin = ConvToRealCoord(Math.Min(mouseRangeStart.X, mouseRangeEnd.X), 1).X;
                var ymin = ConvToRealCoord(1, Math.Max(mouseRangeStart.Y, mouseRangeEnd.Y)).Y;
                var ymax = ConvToRealCoord(1, Math.Min(mouseRangeStart.Y, mouseRangeEnd.Y)).Y;
                if (xmax - xmin < 0.000001 || ymax - ymin < 0.00001) return;
                if (xmax > MaximalX) xmax = MaximalX;
                if (xmin < MinimalX) xmin = MinimalX;
                if (ymax > MaximalY) ymax = MaximalY;
                if (ymin < MinimalY) ymin = MinimalY;

                LowerX = xmin; UpperX = xmax; LowerY = ymin; UpperY = ymax;
                if (!formCrystal.checkBoxVariableRatioOfIntensity.Checked)
                    foreach (Crystal crystal in dataSet.DataTableCrystal.CheckedItems)
                        crystal.DiffractionPeakIntensity = UpperY;
                Draw();
            }
        }

    }

    PointD justBeforePt = new(0, 0);
    private readonly Stopwatch eosDragThrottle = new(); // 261124Cl 追加: 回折線のドラッグ中に EOS の計算を間引くための時計

    private void pictureBoxMain_MouseMove(object sender, MouseEventArgs e)
    {
        //タブコントロールの表示/非表示設定
        if (splitContainer1.Panel1.Controls.GetChildIndex(tabControl) < splitContainer1.Panel1.Controls.GetChildIndex(pictureBoxMain))
        {
            if (e.X > tabControl.Width + tabControl.Location.X - pictureBoxMain.Location.X ||
               e.X < tabControl.Location.X - pictureBoxMain.Location.X ||
               e.Y > tabControl.Height + tabControl.Location.Y - pictureBoxMain.Location.Y ||
               e.Y < tabControl.Location.Y - pictureBoxMain.Location.Y)
                pictureBoxMain.BringToFront();
        }
        if (splitContainer1.Panel1.Controls.GetChildIndex(tabControl1) < splitContainer1.Panel1.Controls.GetChildIndex(pictureBoxMain))
        {
            if (e.X > tabControl1.Width + tabControl1.Location.X - pictureBoxMain.Location.X ||
                e.X < tabControl1.Location.X - pictureBoxMain.Location.X ||
                e.Y > tabControl1.Height + tabControl1.Location.Y - pictureBoxMain.Location.Y ||
                e.Y < tabControl1.Location.Y - pictureBoxMain.Location.Y)
                pictureBoxMain.BringToFront();
        }

        //マウス位置情報の更新
        PointD pt = ConvToRealCoord(e.X, e.Y);

        #region 横軸と縦軸の単位の設定
        var prefix = AxisMode switch
        {
            HorizontalAxis.Angle => "2θ: ",
            HorizontalAxis.d => "d: ",
            HorizontalAxis.EnergyXray => "Energy: ",
            HorizontalAxis.NeutronTOF => "TOF: ",
            HorizontalAxis.WaveNumber => "q: ",
            _ => ""
        };
        var unit = AxisMode switch
        {
            HorizontalAxis.Angle => " " + AxisProperty.TwoThetaUnitText,
            HorizontalAxis.d => " " + AxisProperty.DspacingUnitText,
            HorizontalAxis.EnergyXray => " " + AxisProperty.EnegyUnitText,
            HorizontalAxis.NeutronTOF => " " + AxisProperty.TofTimeUnitText,
            HorizontalAxis.WaveNumber => " " + AxisProperty.WaveNumberUnitText,
            _ => ""
        };
        if (ShowsAzimuth) (prefix, unit) = ("χ: ", " °"); // 261202Cl 追加: 横軸が方位角 χ のとき
        labelTwoTheta.Text = prefix + (pt.X < 10000 ? pt.X.ToString("g6") : pt.X.ToString("#,0")) + unit; //260712Cl 1回代入に集約
        #endregion

        var d = ShowsAzimuth ? double.NaN : HorizontalAxisConverter.ConvertToD(pt.X, HorizontalAxisProperty) * 10; // 261202Cl 変更: χ からは d・q を求めない (下で空欄にする)

        //var d = AxisMode switch
        //{
        //    HorizontalAxis.Angle => 10 * WaveLength / 2 / Math.Sin(pt.X / 360 * Math.PI),
        //    HorizontalAxis.EnergyXray => 10 * HorizontalAxisConverter.XrayEnergyToD(pt.X, TakeoffAngle),
        //    HorizontalAxis.d => pt.X,
        //    HorizontalAxis.NeutronTOF => 10 * HorizontalAxisConverter.NeutronTofToD(pt.X, TofAngle, TofLength),
        //    HorizontalAxis.WaveNumber => HorizontalAxisConverter.WaveNumberToD(pt.X),
        //    _ => pt.X
        //};

        //labelD.Text = $"d: {d:g5} Å"; // 261202Cl 変更前
        //labelQ.Text = $"q: {2 * Math.PI / d:g5} Å⁻¹";
        labelD.Text = ShowsAzimuth ? "" : $"d: {d:g5} Å"; // 261202Cl 変更: χ の表示では d・q を空欄に
        labelQ.Text = ShowsAzimuth ? "" : $"q: {2 * Math.PI / d:g5} Å⁻¹";

        labelIntensity.Text = $"Int: {pt.Y:g6}";

        //Application.DoEvents();

        #region マウスカーソルの設定
        double dev = pt.X - ConvToRealCoord(e.X - 3, e.Y).X;
        if (formPhaseFinder is { Picking: true } && !MouseMovingMode) // 261201Cl 追加
            pictureBoxMain.Cursor = Cursors.Cross;
        else if (ShowBackgroundProfile && BackGroundPointSelectMode)//bg点選択モードのときは
            pictureBoxMain.Cursor = Cursors.Default;

        else if (MaskingMode && formProfile.Visible && formProfile.checkBoxShowMaskedRange.Checked && bindingSourceProfile.Position >= 0)//MaskRange選択時
        {
            DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            int[] i = SearchMaskBoundary(pt.X, formProfile.GetMaskRanges(), dev);
            if (i[0] >= 0)
                pictureBoxMain.Cursor = Cursors.VSplit;
            else//範囲選択モードのときは
                pictureBoxMain.Cursor = Cursors.Arrow;
        }
        else if (MouseMovingMode)//マウスで移動モードのとき
            pictureBoxMain.Cursor = Cursors.NoMove2D;
        else
        {
            int i = -1;
            if (bindingSourceCrystal.Position > -1)
            {
                Crystal cry = (Crystal)(((DataRowView)bindingSourceCrystal.Current).Row[1]);
                if (formCrystal.checkBoxCalculateIntensity.Checked && cry.Plane != null && cry.Plane.Count > 0 && cry.Plane[0].Intensity > 0)
                    i = SearchPlaneNo(pt.X, pt.Y, cry, dev);//強度計算している場合
                else
                    i = SearchPlaneNo(pt.X, cry, dev);//強度計算していない場合
            }
            if (i >= 0)//面選択モードが可能なときは
                pictureBoxMain.Cursor = Cursors.VSplit;
            else//範囲選択モードのときは
                pictureBoxMain.Cursor = Cursors.Arrow;
        }
        #endregion 

        if (ShowBackgroundProfile && BackGroundPointSelectMode && IsBgPtSelected && e.Button == MouseButtons.Left) //260317Cl == true 削除
        {//Bgモードで、Bg点を選択していて、左ドラッグのとき
            if (bindingSourceProfile.Position >= 0)
            {
                var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
                var newBgPoint = dp.ConvertDestToSrc(pt);
                if (!double.IsNaN(newBgPoint.X) && !double.IsInfinity(newBgPoint.X))
                {
                    dp.BgPoints[SelectedBgPtIndex] = newBgPoint;
                    dp.SetBackGroundProfile();
                    Draw();
                }
            }
        }
        else if (!ShowBackgroundProfile || !BackGroundPointSelectMode)
        {
            if (SelectedCrystalIndex == 0 && IsPlaneSelected && e.Button == MouseButtons.Left)//flexibleCrystalのPlane選択モードのとき
            {
                Crystal cry = (Crystal)((DataRowView)bindingSourceCrystal.Current).Row[1];
                cry.Plane[SelectedPlaneIndex].d = HorizontalAxisConverter.ConvertToD(pt.X, HorizontalAxisProperty); //ConvToDspacing(pt).X;
                cry.Plane.Sort();
                Draw();
            }
            else if (IsPlaneSelected && e.Button == MouseButtons.Left)//通常結晶のPlane選択モードのとき
            {
                Crystal cry = (Crystal)((DataRowView)bindingSourceCrystal.Current).Row[1];
                var mag = HorizontalAxisConverter.ConvertToD(pt.X, HorizontalAxisProperty) / cry.Plane[SelectedPlaneIndex].d;
                cry.A *= mag; cry.B *= mag; cry.C *= mag;

                //VariableRatioOfIntensityがTrueのとき
                if (formCrystal.checkBoxVariableRatioOfIntensity.Checked)
                    cry.DiffractionPeakIntensity *= pt.Y / justBeforePt.Y;

                cry.SetAxis();
                cry.SetPlanes();
                //SetFormEOS(); // 261124Cl 変更前: マウスが動くたびに EOS を全部計算していた (MgO などは 1 回で約 100 万回の指数関数)
                if (!eosDragThrottle.IsRunning || eosDragThrottle.ElapsedMilliseconds > 150) // 261124Cl 変更: ドラッグ中は 150 ms ごとに間引く。離したとき (MouseUp) に SetFormEOS で確定する
                {
                    SetFormEOS();
                    eosDragThrottle.Restart();
                }
                SetFormCrystal(true);
                Draw();
                justBeforePt = pt;

            }
        }

        //範囲選択モードのとき
        if (MouseRangingMode)
        {
            mouseRangeEnd = new Point(e.X, e.Y);
            pictureBoxMain.Refresh();
        }
        //マウスで移動モードのとき
        else if (MouseMovingMode)
        {
            //MouseRangingStartが現在の中心位置に来るように設定を治す
            double devX = -pt.X + mouseMovingStartPt.X;
            double devY = -pt.Y + mouseMovingStartPt.Y;

            if (devX + UpperX < MaximalX && devX + LowerX > MinimalX)
            {
                UpperX += devX;
                LowerX += devX;
            }
            if (devY + UpperY < MaximalY && devY + LowerY > MinimalY)
            {
                UpperY += devY;
                LowerY += devY;
            }
            pt = ConvToRealCoord(e.X, e.Y);
            mouseMovingStartPt = pt;
            // SetRangeTextBox();
            Draw();
        }
        //マスキングモードのとき
        else if (MaskingMode && SelectedMaskingBoundaryIndex[0] >= 0)
        {
            formProfile.SetMaskRange(SelectedMaskingBoundaryIndex, ConvToRealCoord(e.X, 0).X);
            if (formProfile.SortMaskRanges())
                SelectedMaskingBoundaryIndex = SearchMaskBoundary(pt.X, formProfile.GetMaskRanges(), dev);
            DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            dp.SetMaskingProfile();
            Draw();
        }
    }

    #endregion

    #region マウスクリック位置に近い回折線、Bg点、MaskRangeを返す関数群

    //もっともptに近いpts配列内の要素番号を返す。その差がdev以下が必須条件
    public int SearchPt(PointD clientPt, PointD[] pts, double dev)
    {
        double R2 = double.PositiveInfinity;
        double temp;
        int n = -1;
        PointF p;
        for (int i = 0; i < pts.Length; i++)
        {
            p = ConvToPicBoxCoord(pts[i]);
            if ((temp = (clientPt.X - p.X) * (clientPt.X - p.X) + (clientPt.Y - p.Y) * (clientPt.Y - p.Y)) < R2)
            {
                R2 = temp;
                n = i;
            }
        }
        if (R2 < dev * dev) return n;
        else return -1;
    }

    /// <summary>
    /// もっともdに近いcry.Planeの要素番号を返す。その差がdev以下が必須条件
    /// </summary>
    /// <param name="x"></param>
    /// <param name="cry"></param>
    /// <param name="dev"></param>
    /// <returns></returns>
    public static int SearchPlaneNo(double x, Crystal cry, double dev)
    {
        if (cry == null || cry.Plane == null) return -1;
        double temp = double.PositiveInfinity;
        int n = 0;
        for (int i = 0; i < cry.Plane.Count; i++)
        {
            if (Math.Abs(cry.Plane[i].XCalc - x) < temp)
            {
                temp = Math.Abs(cry.Plane[i].XCalc - x);
                n = i;
            }
        }
        if (temp < dev) return n;
        else return -1;
    }

    /// <summary>
    /// もっともdに近く、y以下強度のpt配列内の要素番号を返す。その差がdev以下が必須条件
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="cry"></param>
    /// <param name="dev"></param>
    /// <returns></returns>
    public int SearchPlaneNo(double x, double y, Crystal cry, double dev)
    {
        if (cry.Plane == null) return -1;
        double temp = double.PositiveInfinity;
        int n = 0;
        double Intensity;
        for (int i = 0; i < cry.Plane.Count; i++)
        {
            if (formCrystal.checkBoxVariableRatioOfIntensity.Checked)//強度比を変えているとき(画面に固定されていないとき)
                Intensity = cry.Plane[i].Intensity * cry.DiffractionPeakIntensity;
            else
                Intensity = cry.Plane[i].Intensity * (UpperY - LowerY) + LowerY;

            if (Math.Abs(cry.Plane[i].XCalc - x) < temp && y < Intensity)
            {
                temp = Math.Abs(cry.Plane[i].XCalc - x);
                n = i;
            }

        }
        if (temp < dev) return n;
        else return -1;
    }

    public static int[] SearchMaskBoundary(double x, DiffractionProfile2.MaskingRange[] ranges, double dev)
    {
        if (ranges == null) return [-1, -1];
        int index1 = 0;
        int index2 = 0;
        double temp = double.PositiveInfinity;
        for (int i = 0; i < ranges.Length; i++)
            for (int j = 0; j < ranges[i].X.Length; j++)
                if (Math.Abs(ranges[i].X[j] - x) < temp)
                {
                    index1 = i;
                    index2 = j;
                    temp = Math.Abs(ranges[i].X[j] - x);
                }
        if (temp < dev)
            return [index1, index2];
        return [-1, -1];
    }
    #endregion

    #region FormFittingからの呼び出し
    //formFiitingから呼び出されたとき
    public void ChangeCrystalFromFitting(/*Crystal cry*/)
    {
        InitializeCrystalPlane();
        SetFormCrystal(false);
        SetFormEOS();

        formFitting.ChangeCrystalFromMainForm();

        Draw();
    }
    #endregion

    #region 子フォームの起動終了チェックボックスイベント

    private void toolStripButtonCrystalParameter_Click(object sender, EventArgs e)
      => checkBoxCrystalParameter.Checked = !checkBoxCrystalParameter.Checked;

    private void toolStripButtonProfileParameter_Click(object sender, EventArgs e)
        => checkBoxProfileParameter.Checked = !checkBoxProfileParameter.Checked;

    private void checkBoxProfileParameter_CheckedChanged(object sender, EventArgs e)
    {
        toolStripButtonProfileParameter.Checked = checkBoxProfileParameter.Checked;

        formProfile.Visible = checkBoxProfileParameter.Checked;
        if (formProfile.Visible)
        {
            formProfile.BringToFront();
            formProfile.WindowState = FormWindowState.Normal;
            WindowLocation.Adjust(formProfile);
        }
        Draw();
    }
    //Crystalボタンチェック変化時
    private void checkBoxCrystalParameter_CheckedChanged(object sender, EventArgs e)
    {
        toolStripButtonCrystalParameter.Checked = checkBoxCrystalParameter.Checked;

        formCrystal.Visible = checkBoxCrystalParameter.Checked;
        if (formCrystal.Visible)
        {
            formCrystal.BringToFront();
            formCrystal.WindowState = FormWindowState.Normal;
            WindowLocation.Adjust(formCrystal);

        }
    }

    //EOSチェックボックスチェック変化時
    private void toolStripButtonEquationOfState_CheckedChanged(object sender, EventArgs e)
    {
        if (toolStripButtonEquationOfState.Checked == false && formEOS.WindowState == FormWindowState.Minimized)
            toolStripButtonEquationOfState.Checked = true;
        else
        {
            formEOS.Visible = toolStripButtonEquationOfState.Checked;
            if (formEOS.Visible)
            {
                formEOS.BringToFront();
                formEOS.WindowState = FormWindowState.Normal;
                WindowLocation.Adjust(formEOS);

            }
        }
    }

    //Fittingチェックボックスチェック変更時
    private void toolStripButtonFittingParameter_CheckedChanged(object sender, EventArgs e)
    {
        if (toolStripButtonFittingParameter.Checked == false && formFitting.WindowState == FormWindowState.Minimized)
            toolStripButtonFittingParameter.Checked = true;
        else
        {
            formFitting.Visible = toolStripButtonFittingParameter.Checked;
            if (formFitting.Visible)
            {
                formFitting.BringToFront();
                formFitting.WindowState = FormWindowState.Normal;
                WindowLocation.Adjust(formFitting);
            }
        }
    }

    private void toolStripButtonLPO_CheckedChanged(object sender, EventArgs e)
    {
        if (toolStripButtonLPO.Checked == false && formLPO.WindowState == FormWindowState.Minimized)
            toolStripButtonLPO.Checked = true;
        else
        {
            formLPO.Visible = toolStripButtonLPO.Checked;
            if (formLPO.Visible)
            {
                formLPO.BringToFront();
                formLPO.WindowState = FormWindowState.Normal;
                WindowLocation.Adjust(formLPO);
            }
        }
    }

    private void toolStripButtonCellFinder_CheckedChanged(object sender, EventArgs e)
    {
        if (toolStripButtonCellFinder.Checked == false && formCellFinder.WindowState == FormWindowState.Minimized)
            toolStripButtonCellFinder.Checked = true;
        else
        {
            formCellFinder.Visible = toolStripButtonCellFinder.Checked;
            if (formCellFinder.Visible)
            {
                formCellFinder.BringToFront();
                formCellFinder.WindowState = FormWindowState.Normal;
                WindowLocation.Adjust(formCellFinder);
            }
        }
    }


    // 261201Cl 追加 (試作)
    private void toolStripButtonPhaseFinder_CheckedChanged(object sender, EventArgs e)
    {
        formPhaseFinder.Visible = toolStripButtonPhaseFinder.Checked;
        if (formPhaseFinder.Visible)
            formPhaseFinder.BringToFront();
    }

    /// <summary>261201Cl 追加: 「結晶相検索」の案内に使う、横軸の名前と単位</summary>
    internal string AxisCaption => labelX.Text.TrimEnd(' ', ':');

    /// <summary>261201Cl 追加: 複数のプロファイルをずらして描いているときの、そのプロファイルの縦のずれ</summary>
    //internal bool IsProfileShown(DiffractionProfile2 dp) => dataSet.DataTableProfile.CheckedItems.Contains(dp); // 261201Cl 追加 // 261202Cl 変更前
    internal bool IsProfileShown(DiffractionProfile2 dp) => dataSet.DataTableProfile.CheckedItems.Contains(dp) && IsShownKind(dp); // 261202Cl 変更: 描いている種類だけ
    internal double ProfileOffset(DiffractionProfile2 dp) => IntervalOfProfiles * Math.Max(0, dataSet.DataTableProfile.CheckedItems.IndexOf(dp));

    private void toolStripButtonAtomicPositonFinder_CheckedChanged(object sender, EventArgs e)
    {
        if (toolStripButtonAtomicPositonFinder.Checked == false && formAtomicPositionFinder.WindowState == FormWindowState.Minimized)
            toolStripButtonAtomicPositonFinder.Checked = true;
        else
        {
            formAtomicPositionFinder.Visible = toolStripButtonAtomicPositonFinder.Checked;
            if (formAtomicPositionFinder.Visible)
            {
                formAtomicPositionFinder.BringToFront();
                formAtomicPositionFinder.WindowState = FormWindowState.Normal;
                WindowLocation.Adjust(formAtomicPositionFinder);
            }
        }
    }


    private void toolStripButtonStressAnalysis_CheckedChanged(object sender, EventArgs e)
    {
        if (toolStripButtonSequentialAnalysis.Checked == false && formSequentialAnalysis.WindowState == FormWindowState.Minimized)
            toolStripButtonSequentialAnalysis.Checked = true;
        else
        {
            formSequentialAnalysis.Visible = toolStripButtonSequentialAnalysis.Checked;
            if (formSequentialAnalysis.Visible)
            {
                formSequentialAnalysis.BringToFront();
                formSequentialAnalysis.WindowState = FormWindowState.Normal;
                WindowLocation.Adjust(formSequentialAnalysis);

            }
        }
    }
    #endregion

    #region 子フォームのセット
    /// <summary>
    /// FormEOSをセット 
    /// </summary>
    public void SetFormEOS()//FormEOSをセット
    {
        if (!toolStripButtonEquationOfState.Checked) return;


        formEOS.skipTextChangeEvent = true;
        // if(dataSet.DataTableCrystal.

        //Au
        if (formEOS.checkBoxGold.Checked = dataSet.DataTableCrystal.GetItemChecked(1))
            formEOS.numericalTextBoxGoldA.Text = (dataSet.DataTableCrystal.Items[1].A * 10).ToString("f5");
        //Pt
        if (formEOS.checkBoxPlatinum.Checked = dataSet.DataTableCrystal.GetItemChecked(2))
            formEOS.numericalTextBoxPtA.Text = (dataSet.DataTableCrystal.Items[2].A * 10).ToString("f5");

        //NaCl B1
        if (formEOS.checkBoxNaClB1.Checked = dataSet.DataTableCrystal.GetItemChecked(3))
            formEOS.numericalTextBoxNaClB1A.Text = (dataSet.DataTableCrystal.Items[3].A * 10).ToString("f5");

        //NaCl B2
        if (formEOS.checkBoxNaClB2.Checked = dataSet.DataTableCrystal.GetItemChecked(4))
            formEOS.numericalTextBoxNaClB2A.Text = (dataSet.DataTableCrystal.Items[4].A * 10).ToString("f5");

        //MgO
        if (formEOS.checkBoxPericlase.Checked = dataSet.DataTableCrystal.GetItemChecked(5))
            formEOS.numericalTextBoxMgOA.Text = (dataSet.DataTableCrystal.Items[5].A * 10).ToString("f5");

        //Corundum
        if (formEOS.checkBoxCorundum.Checked = dataSet.DataTableCrystal.GetItemChecked(6))
            formEOS.numericalTextBoxColundumV.Text = (dataSet.DataTableCrystal.Items[6].Volume * 1000).ToString("f5");

        //Ar
        if (formEOS.checkBoxAr.Checked = dataSet.DataTableCrystal.GetItemChecked(7))
            formEOS.numericalTextBoxArA.Text = (dataSet.DataTableCrystal.Items[7].A * 10).ToString("f5");

        //Re
        if (formEOS.checkBoxRe.Checked = dataSet.DataTableCrystal.GetItemChecked(8))
            formEOS.numericBoxReV.Text = (dataSet.DataTableCrystal.Items[8].Volume * 1000).ToString("f5");

        //Mo
        if (formEOS.checkBoxMo.Checked = dataSet.DataTableCrystal.GetItemChecked(9))
            formEOS.numericBoxMoV.Text = (dataSet.DataTableCrystal.Items[9].Volume * 1000).ToString("f5");

        //Pb
        if (formEOS.checkBoxPb.Checked = dataSet.DataTableCrystal.GetItemChecked(10))
            formEOS.numericBoxPbA.Text = (dataSet.DataTableCrystal.Items[10].A * 10).ToString("f5");

        formEOS.skipTextChangeEvent = false;
        formEOS.numericalTextBox_ValueChanged(new object(), new EventArgs());
    }

    /// <summary>
    /// FormCrystalをセット
    /// </summary>
    /// <param name="ReCalcDensity">格子定数のみを変更する場合はTrue</param>
    public void SetFormCrystal(bool changeCellConstantsOnly = false)
    {
        if (SelectedCrystalIndex < 0) return;
        if (formCrystal.crystalControl != null)
        {
            var c = dataSet.DataTableCrystal.Items[bindingSourceCrystal.Position];
            c.GetFormulaAndDensity();
            if (changeCellConstantsOnly)
                formCrystal.crystalControl.CellConstants = c.CellValue;
            else
                formCrystal.crystalControl.Crystal = c;

            formCrystal.crystalControl.CalculateEOS();//これを入れておかないと、EOS有効の時に反映されない
        }
    }

    /// <summary>
    /// FormFittingをセット
    /// </summary>
    public void SetFormFitting()
    {
    }
    #endregion

    #region プロファイルのファイル読み込み関連

    public void menuItemFileRead_Click(object sender, System.EventArgs e)
    {
        //var dlg = new OpenFileDialog // (260624Ch) 旧: Dialog が未破棄
        using var dlg = new OpenFileDialog // (260624Ch)
        {
            Filter = "Powder Pattern File (WinPIP[*.csv]; Fit2D[*.chi]; PDI[*.pdi,pdi2], EDX profile[*.rpt, *.npd, *.nxs])|*.csv;*.chi;*.pdi;*.pdi2;*.rpt;*.npd;*.nxs"
            + "|Any format(Auto[*.*])|*.*",
            Multiselect = true,
            FilterIndex = FilterIndex
        };
        if (InitialDirectory != "")
            dlg.InitialDirectory = InitialDirectory;

        if (dlg.ShowDialog() == DialogResult.OK)
        {
            readProfile(dlg.FileNames);
            InitialDirectory = Path.GetDirectoryName(dlg.FileName);
        }
    }

    private readonly List<string> readWarnings = []; // 261201Cl 追加: 読み込みで知らせること (まとめて読んだ後、所要時間と一緒に出す)

    private readonly HashSet<DiffractionProfile2> newProfiles = new(ReferenceEqualityComparer.Instance); // 261201Cl 追加: いま読んでいるもの (表示範囲を決めるため)
    private bool drawPending; // 261201Cl 追加: 一覧に加えたが、まだ表示に反映していないものがあるか
    private bool readingMany; // 261201Cl 追加: 複数のファイルを続けて読んでいる途中か

    /// <summary>261201Cl 追加: 読み込みで知らせることを、状態欄に出す (続けて読んでいるときは、全部読んだ後にも残す)</summary>
    private void WarnRead(string text)
    {
        if (!readWarnings.Contains(text)) readWarnings.Add(text);
        toolStripStatusLabel1.Text = string.Join("  ", readWarnings.Take(5)) + (readWarnings.Count > 5 ? $"  … ({readWarnings.Count})" : "");
    }

    public void readProfile(string[] fileNames)
    {
        // 261201Cl 変更: 本体を分け、途中で例外になっても状態を戻す
        readWarnings.Clear(); // 261201Cl 追加
        newProfiles.Clear();
        readingMany = true;
        try { readProfilesCore(fileNames); }
        finally
        {
            readingMany = false;
            newProfiles.Clear();
            if (axisStale) // まとめて読んでいる間に横軸が替わったときは、前からあるものも換算し直す
                horizontalAxisUserControl_AxisPropertyChanged();
            if (drawPending) // 最後のファイルを読めなかったときも、それまでに読んだものを表示する
            {
                SetDrawRangeLimit();
                ResetDrawRange();
                UpdateAfterAdding();
            }
        }
    }

    private void readProfilesCore(string[] fileNames)
    {
        stopwatch.Restart();
        var showFormDataConverter = true;
        Array.Sort(fileNames, StringComparer.OrdinalIgnoreCase);

        // 261201Cl 追加: 途中まで書かれたファイルなど、読めないものがあっても、知らせて次に進む
        void read(string fileName, bool showFormDataConverter, bool isChecked = true, bool isDrawn = true, bool changePos = true)
        {
            try { readProfile(fileName, showFormDataConverter, isChecked, isDrawn, changePos); }
            catch (Exception ex)
            {
                var reason = ex is IOException or UnauthorizedAccessException ? ex.Message : Crystallography.Localization.Loc(en: "it may be incomplete or in another format", ja: "途中で切れているか、形式が違う可能性があります",
                    de: "möglicherweise unvollständig oder in einem anderen Format", fr: "il est peut-être incomplet ou dans un autre format", es: "puede estar incompleto o en otro formato",
                    pt: "pode estar incompleto ou em outro formato", it: "potrebbe essere incompleto o in un altro formato", ru: "возможно, он неполный или в другом формате",
                    zhHans: "文件可能不完整或格式不同", zhHant: "檔案可能不完整或格式不同", ko: "파일이 불완전하거나 형식이 다를 수 있습니다");
                var text = Crystallography.Localization.Loc(en: $"{Path.GetFileName(fileName)} could not be read ({reason}).", ja: $"{Path.GetFileName(fileName)} を読めませんでした ({reason})。",
                    de: $"{Path.GetFileName(fileName)} konnte nicht gelesen werden ({reason}).", fr: $"{Path.GetFileName(fileName)} n'a pas pu être lu ({reason}).", es: $"No se pudo leer {Path.GetFileName(fileName)} ({reason}).",
                    pt: $"Não foi possível ler {Path.GetFileName(fileName)} ({reason}).", it: $"Impossibile leggere {Path.GetFileName(fileName)} ({reason}).", ru: $"Не удалось прочитать {Path.GetFileName(fileName)} ({reason}).",
                    zhHans: $"无法读取 {Path.GetFileName(fileName)} ({reason})。", zhHant: $"無法讀取 {Path.GetFileName(fileName)} ({reason})。", ko: $"{Path.GetFileName(fileName)}을(를) 읽을 수 없습니다 ({reason}).");
                WarnRead(text);
                if (fileNames.Length == 1) MessageBox.Show(this, text, "PDIndexer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        for (int i = 0; i < fileNames.Length - 1; i++)
        {
            read(fileNames[i], true, true, true, true); // 261201Cl ← readProfile (以下同じ)

            if (i % 10 == 0 && fileNames.Length > 1 && !fileNames[i].EndsWith(".pdi"))
            {
                if (MessageBox.Show(PdiText.MultiProfileSetting, PdiText.TitleOption, MessageBoxButtons.YesNo) == DialogResult.Yes) //260625Cl 多言語化
                {
                    stopwatch.Restart();
                    showFormDataConverter = false;
                    SkipDrawing = skipAxisPropertyChangedEvent = true;
                    try // 261201Cl 追加: 途中で例外になっても、描画と軸の変更のイベントを止めたままにしない
                    {
                        for (i = i + 1; i < fileNames.Length - 1; i++)
                        {
                            read(fileNames[i], showFormDataConverter, true, false, false);
                            Application.DoEvents();
                        }
                    }
                    finally { SkipDrawing = skipAxisPropertyChangedEvent = false; }
                }
            }
        }
        SkipDrawing = skipAxisPropertyChangedEvent = false;

        read(fileNames[^1], showFormDataConverter);

        if (fileNames.Length > 1)
            bindingSourceProfile.Position -= fileNames.Length - 1;

        toolStripStatusLabel1.Text = $"Time taken to read profiles: {stopwatch.ElapsedMilliseconds / 1000.0:f1} sec.";
        if (readWarnings.Count > 0) // 261201Cl 追加
            WarnRead(readWarnings[0]);
    }

    /// <summary>261201Cl 追加: XML のルートの要素の名前。XML として読めないときは null</summary>
    private static string RootElementName(string fileName)
    {
        try
        {
            using var reader = System.Xml.XmlReader.Create(fileName, new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Ignore, CheckCharacters = false });
            return reader.MoveToContent() == System.Xml.XmlNodeType.Element ? reader.LocalName : null;
        }
        catch { return null; }
    }

    public void readProfile(string fileName, bool showFormDataConverter = true, bool isChecked = true, bool isDrawn = true, bool changePos = true)
    {
        if (InvokeRequired)//別スレッド(ファイル更新監視スレッド)から呼び出されたとき Invokeして呼びなおす
        {
            //Invoke(new Action(() => readProfile(fileName, showFormDataConverter, isChecked, isDrawn)));
            Invoke(new Action(() => readProfile(fileName, showFormDataConverter, isChecked, isDrawn, changePos))); // 261111Cl 変更: changePos が落ちていた
            return;
        }

        if (!readingMany) // 261201Cl 追加
        {
            readWarnings.Clear();
            newProfiles.Clear();
        }
        formDataConverter.textBox.Text = "";
        //var ext = Path.GetExtension(fileName).ToLower()[1..]; //260712Cl 範囲演算子
        var ext = Path.GetExtension(fileName).ToLower().TrimStart('.'); // 261111Cl 変更: 拡張子なしのファイルで [1..] が ArgumentOutOfRangeException になっていた

        var fileTypeNum = ext switch
        {
            "csv" => (int)FileType.CSV,
            "ras" => (int)FileType.RAS,
            "nxs" => (int)FileType.NXS,
            "chi" => (int)FileType.CHI,
            "xbm" => (int)FileType.XBM,
            "rpt" => (int)FileType.RPT,
            "npd" => (int)FileType.NPD,
            "xy" => (int)FileType.XY,
            _ => (int)FileType.OTHRES,
        };


        //pdi, ras, nxs 形式の時. 拡張csvの場合も含む
        if (ext == "pdi" || ext == "pdi2" || ext == "ras" || ext == "csv" || ext == "nxs")
        {
            List<DiffractionProfile2> dp = []; //260317Cl new List<T>() → []
            if (ext == "pdi" || ext == "pdi2")
            #region pdi形式のとき
            {
                dp.AddRange(XYFile.ReadPdi2File(fileName, ext == "pdi" ? 1 : 2));
                if (dp.Count is 0) //260317Cl == 0 → is 0
                    return;
                // 261201Cl 追加: 拡張子が pdi2 でも、中身が現行の形 (ArrayOfDiffractionProfile2) でないものは、旧い形式として読まれている
                bool legacyPdi = ext == "pdi" || RootElementName(fileName) is { } root && root != "ArrayOfDiffractionProfile2"; // 見分けられないときは、測定点を削る旧い処理をしない
                //for (int i = 0; i < dp.Count; i++) // 261201Cl 変更前: 現行の pdi2 でも、波長の換算・背景の差し引きの解除・両端の強度 0 の点の削除をしていた (保存し直すと測定点と設定が失われた)
                for (int i = 0; legacyPdi && i < dp.Count; i++) // 261201Cl 変更: 旧い形式 (pdi) だけにする。pdi2 は保存した内容のまま読み、両端の 0 は最初の表示範囲からだけ外す (この下)
                {
                    if (dp[i].SrcProperty.WaveSource == WaveSource.Xray && dp[i].SrcProperty.WaveLength > 1)
                        dp[i].SrcProperty.WaveLength = UniversalConstants.Convert.EnergyToXrayWaveLength(dp[i].SrcProperty.WaveLength * 10000);
                    dp[i].SubtractBackground = false;
                    //for (int j = 0; j < dp[i].SourceProfile.Pt.Count; j++)
                    //    if (dp[i].SourceProfile.Pt[j].Y == 0)
                    //        dp[i].SourceProfile.Pt.RemoveAt(j--);
                    //    else break;

                    //for (int j = dp[i].SourceProfile.Pt.Count - 1; j >= 0; j--)
                    //    if (dp[i].SourceProfile.Pt[j].Y == 0)
                    //        dp[i].SourceProfile.Pt.RemoveAt(j);
                    //    else break;
                    // 261111Cl 変更: 先頭と末尾の強度 0 の点を RemoveAt (先頭側は 1 点ごとに全体をずらす O(n²)) → 数えてから RemoveRange
                    var srcPt = dp[i].SourceProfile.Pt;
                    // 261111Cl 追加: 誤差 Err が Pt と 1 対 1 に対応しているときは、Pt と同じ範囲を Err からも除く
                    //   (旧は Pt だけから除いていたため Err.Count ≠ Pt.Count となり、GetErr やエラーバー表示で誤差が無効になっていた)
                    var srcErr = dp[i].SourceProfile.Err;
                    bool trimErr = srcErr != null && srcErr.Count == srcPt.Count;
                    int head = 0;
                    while (head < srcPt.Count && srcPt[head].Y == 0)
                        head++;
                    srcPt.RemoveRange(0, head);
                    if (trimErr) srcErr.RemoveRange(0, head); // 261111Cl 追加
                    int tail = srcPt.Count;
                    while (tail > 0 && srcPt[tail - 1].Y == 0)
                        tail--;
                    if (trimErr) srcErr.RemoveRange(tail, srcPt.Count - tail); // 261111Cl 追加 (Pt を切る前に、同じ個数で)
                    srcPt.RemoveRange(tail, srcPt.Count - tail);
                }
                if (!legacyPdi) // 261201Cl 追加: 参照プロファイルの背景は、保存したときの横軸・縦軸の曲線がそのまま入っているので、従来どおりオフで始める (参照と倍率は残る。オンにすれば使える)
                    foreach (var d in dp)
                        if (d.BgMode == BackgroundMode.ReferrenceProfile)
                            d.SubtractBackground = false;

                // 261201Cl 追加: 一覧に加える前に (単一モードでは、加えるときに今の測定が消える)、背景を計算できるかを確かめる。できないものは、背景をオフにして読む (制御点は残る)
                var failedBackgrounds = new List<string>();
                bool convertible(DiffractionProfile2 d)
                {
                    try
                    {
                        (d.IsCPS, d.IsLogIntensity) = (radioButtonCountsPerStep.Checked, radioButtonLogarithm.Checked);
                        d.SetConvertedProfile(d.SrcProperty);
                        d.SetConvertedProfile(HorizontalAxisProperty);
                        return true;
                    }
                    catch { return false; }
                }
                var unreadable = new List<string>();
                foreach (var d in dp.ToArray())
                    if (!convertible(d))
                    {
                        var hadBackground = d.SubtractBackground;
                        d.SubtractBackground = false;
                        if (hadBackground && convertible(d))
                            failedBackgrounds.Add(d.Name);
                        else
                        {
                            dp.Remove(d);
                            unreadable.Add(d.Name);
                        }
                    }
                if (failedBackgrounds.Count > 0)
                    WarnRead(Crystallography.Localization.Loc(
                        en: $"The background could not be calculated, so the subtraction was turned off: {string.Join(", ", failedBackgrounds.Take(5))}",
                        ja: $"背景を計算できないので、背景の差し引きをオフにしました: {string.Join(", ", failedBackgrounds.Take(5))}",
                        de: $"Der Untergrund konnte nicht berechnet werden, daher wurde der Abzug ausgeschaltet: {string.Join(", ", failedBackgrounds.Take(5))}", fr: $"Le fond n'a pas pu être calculé, la soustraction a donc été désactivée : {string.Join(", ", failedBackgrounds.Take(5))}", es: $"No se pudo calcular el fondo, por lo que se desactivó la sustracción: {string.Join(", ", failedBackgrounds.Take(5))}",
                        pt: $"O fundo não pôde ser calculado, portanto a subtração foi desativada: {string.Join(", ", failedBackgrounds.Take(5))}", it: $"Impossibile calcolare il fondo, la sottrazione è stata disattivata: {string.Join(", ", failedBackgrounds.Take(5))}", ru: $"Не удалось вычислить фон, поэтому вычитание отключено: {string.Join(", ", failedBackgrounds.Take(5))}",
                        zhHans: $"无法计算背景，已关闭背景扣除: {string.Join(", ", failedBackgrounds.Take(5))}", zhHant: $"無法計算背景，已關閉背景扣除: {string.Join(", ", failedBackgrounds.Take(5))}", ko: $"배경을 계산할 수 없어 배경 빼기를 껐습니다: {string.Join(", ", failedBackgrounds.Take(5))}"));
                if (unreadable.Count > 0)
                    WarnRead(Crystallography.Localization.Loc(
                        en: $"These profiles could not be read: {string.Join(", ", unreadable.Take(5))}",
                        ja: $"読めないプロファイルがありました: {string.Join(", ", unreadable.Take(5))}",
                        de: $"Diese Profile konnten nicht gelesen werden: {string.Join(", ", unreadable.Take(5))}", fr: $"Ces profils n'ont pas pu être lus : {string.Join(", ", unreadable.Take(5))}", es: $"No se pudieron leer estos perfiles: {string.Join(", ", unreadable.Take(5))}",
                        pt: $"Estes perfis não puderam ser lidos: {string.Join(", ", unreadable.Take(5))}", it: $"Impossibile leggere questi profili: {string.Join(", ", unreadable.Take(5))}", ru: $"Не удалось прочитать эти профили: {string.Join(", ", unreadable.Take(5))}",
                        zhHans: $"无法读取这些谱图: {string.Join(", ", unreadable.Take(5))}", zhHant: $"無法讀取這些譜圖: {string.Join(", ", unreadable.Take(5))}", ko: $"읽을 수 없는 프로파일이 있습니다: {string.Join(", ", unreadable.Take(5))}"));
                if (dp.Count is 0) return;
            }
            #endregion

            else
            #region RAS, CSV, NXSのいずれか
            {
                //var detectorNum = 1; // 261201Cl 変更前: ファイルを 2 回開き、閉じていなかった

                //if (ext == "nxs")//NXSファイルの場合は事前にチャンネル数を確認
                //{
                //    var nxs = new HDF(fileName);

                //    detectorNum = nxs.Datasets.Count(e => e.Path.Contains("/histogram")); //260712Cl Where().Count() → Count(述語)
                //    //   nxs.Move("/entry/instrument/xspress3");
                //    //  detectorNum = nxs.GetGroups().Length;
                //}

                //formDataConverter.EDXDetectorNumber = detectorNum;
                // 261201Cl 変更: 1 回だけ開き、検出器を番号 (channelNN) で区別する
                using var nxs = ext == "nxs" ? new HDF(fileName) : null;
                (int Channel, HDF.H5DatasetAdv Dataset)[] histograms = [];
                try { if (nxs != null) histograms = EdxReader.FindHistograms(nxs); }
                catch (InvalidDataException ex) // 検出器の番号が重複する・読めない形のもの
                {
                    MessageBox.Show(this, $"{Path.GetFileName(fileName)}\n{ex.Message}", "PDIndexer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (nxs != null && histograms.Length == 0)
                {
                    WarnRead(Crystallography.Localization.Loc(en: $"No histogram was found in {Path.GetFileName(fileName)}.", ja: $"{Path.GetFileName(fileName)} にヒストグラムがありません。",
                        de: $"In {Path.GetFileName(fileName)} wurde kein Histogramm gefunden.", fr: $"Aucun histogramme n'a été trouvé dans {Path.GetFileName(fileName)}.", es: $"No se encontró ningún histograma en {Path.GetFileName(fileName)}.",
                        pt: $"Nenhum histograma foi encontrado em {Path.GetFileName(fileName)}.", it: $"Nessun istogramma trovato in {Path.GetFileName(fileName)}.", ru: $"В {Path.GetFileName(fileName)} не найдено гистограмм.",
                        zhHans: $"{Path.GetFileName(fileName)} 中没有直方图。", zhHant: $"{Path.GetFileName(fileName)} 中沒有直方圖。", ko: $"{Path.GetFileName(fileName)}에 히스토그램이 없습니다.")); // 261201Cl 変更
                    return;
                }
                int[] channels = [.. histograms.Select(h => h.Channel)];
                formDataConverter.EDXDetectorNumber = Math.Max(1, histograms.Length);
                formDataConverter.SetProperty(FileProperties[fileTypeNum]);
                var otherCutoff = (formDataConverter.LowEnergyCutoff, formDataConverter.LowEnergyCutoffValue); // 261201Cl 追加: nxs 以外の形式で使う閾値
                if (nxs != null)
                    formDataConverter.SetEdxSettings(EdxSettings, channels); // 261201Cl 追加

                //if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK) // 261201Cl 変更前
                var accepted = !showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK; // 261201Cl 変更
                var (previousEdx, previousProperty) = (MemoryPackSerializer.Deserialize<EdxSettings>(MemoryPackSerializer.Serialize(EdxSettings)), FileProperties[fileTypeNum]); // 261201Cl 追加: 1 本も読めなかったときに戻す
                if (nxs != null)
                {
                    if (formDataConverter.AxisMode != HorizontalAxis.EnergyXray) // 検出器の横軸はエネルギー (d などへの換算は、読んだ後の表示の横軸で行う)
                        formDataConverter.AxisMode = HorizontalAxis.EnergyXray;
                    if (accepted) formDataConverter.GetEdxSettings(EdxSettings, channels);
                    (formDataConverter.LowEnergyCutoff, formDataConverter.LowEnergyCutoffValue) = otherCutoff; // nxs の閾値を、次に読む別の形式に使わない
                    formDataConverter.VisibleCalibrationHistory = false;
                }
                if (accepted)
                {
                    FileProperties[fileTypeNum] = formDataConverter.GetProperty();

                    if (ext == "ras")
                        dp.AddRange(XYFile.ReadRasFile(fileName));
                    else if (ext == "csv")
                        dp.AddRange(XYFile.ReadCSVFile(fileName));
                    else if (ext == "nxs")
                    {
                        // 261201Cl 変更: 係数は表示単位によらず eV 基準とし、最後に選んだ単位へ換算する (作者の決定。以前は keV を選ぶと eV の値を keV として登録していた)。
                        //   フレームの和は long。名前は検出器の番号で区別する (以前は 2 台とも "… - System.Int32[,]" で、個別の CSV が上書きされた)
                        var unit = formDataConverter.AxisMode == HorizontalAxis.EnergyXray ? formDataConverter.EnergyUnit : EnergyUnitEnum.eV;
                        for (int n = 0; n < histograms.Length; n++)
                        {
                            if (!formDataConverter.EDXDetectorValid[n]) continue;
                            var pts = EdxReader.MakePoints(EdxReader.SumFrames(histograms[n].Dataset.Read<int[,]>()), formDataConverter.EGC[n],
                                EdxSettings.CutoffEnabled, EdxSettings.Cutoff, unit);
                            if (pts.Count == 0) continue;
                            dp.Add(new DiffractionProfile2
                            {
                                Name = $"{Path.GetFileNameWithoutExtension(fileName)} - {(histograms[n].Channel < EdxReader.Unnumbered ? $"ch{histograms[n].Channel:00}" : $"histogram {n + 1}")}",
                                SourceProfile = new Profile { Pt = pts },
                            });
                        }
                        if (dp.Count == 0)
                        {
                            WarnRead(Crystallography.Localization.Loc( // 261201Cl 変更
                                en: $"No data point remained in {Path.GetFileName(fileName)}. Please check the coefficients and the low energy cutoff.",
                                ja: $"{Path.GetFileName(fileName)} に残る点がありません。係数と低エネルギーの下限を確かめてください。",
                                de: $"In {Path.GetFileName(fileName)} ist kein Datenpunkt übrig geblieben. Bitte die Koeffizienten und den Niederenergie-Grenzwert prüfen.", fr: $"Il ne reste aucun point dans {Path.GetFileName(fileName)}. Veuillez vérifier les coefficients et la coupure basse énergie.", es: $"No quedó ningún punto en {Path.GetFileName(fileName)}. Compruebe los coeficientes y el corte de baja energía.",
                                pt: $"Não restou nenhum ponto em {Path.GetFileName(fileName)}. Verifique os coeficientes e o corte de baixa energia.", it: $"Non è rimasto alcun punto in {Path.GetFileName(fileName)}. Controllare i coefficienti e il taglio a bassa energia.", ru: $"В {Path.GetFileName(fileName)} не осталось точек. Проверьте коэффициенты и отсечку низких энергий.",
                                zhHans: $"{Path.GetFileName(fileName)} 中没有剩余的数据点。请检查系数和低能量截止。", zhHant: $"{Path.GetFileName(fileName)} 中沒有剩餘的資料點。請檢查係數與低能量截止。", ko: $"{Path.GetFileName(fileName)}에 남은 데이터 점이 없습니다. 계수와 저에너지 차단을 확인하십시오."));
                            (EdxSettings, FileProperties[fileTypeNum]) = (previousEdx, previousProperty); // 261201Cl 追加: 読めなかった回の設定 (大きすぎる閾値など) を、次の読み込みに使わない
                        }
                        #region 261201Cl 変更前
                        //var nxs = new HDF(fileName);
                        //int n = 0;
                        //foreach (var dataset in nxs.Datasets.Where(e => e.Path.Contains("/histogram")))
                        //{
                        //    if (formDataConverter.EDXDetectorValid[n])
                        //    {
                        //        double a0 = formDataConverter.EGC[n][0], a1 = formDataConverter.EGC[n][1], a2 = formDataConverter.EGC[n][2];
                        //        var data = dataset.Read<int[,]>();

                        //        if (data.Length > 0)
                        //        {
                        //            var diffProf = new DiffractionProfile2 { Name = $"{Path.GetFileNameWithoutExtension(fileName)} - {data}" };

                        //            var sumData = new int[data.GetLength(1)];
                        //            for(int j=0; j<data.GetLength(0); j++)
                        //                for (int i = 0; i < data.GetLength(1); i++)
                        //                    sumData[i] += data[j,i];

                        //            var pts = sumData.Select((y, x) => new PointD(a0 + a1 * x + a2 * x * x, y)).Where(p => p.X > 0).ToList();

                        //            //if (formDataConverter.LowEnergyCutoff) // 261124Cl 変更前: 閾値「未満」を残していた (他の形式と逆)。全点が落ちると RemoveAt(-1) で例外
                        //            //    pts = pts.Where(p => p.X < formDataConverter.LowEnergyCutoffValue).ToList();
                        //            //pts.RemoveAt(pts.Count - 1);
                        //            if (formDataConverter.LowEnergyCutoff) // 261124Cl 変更: 他の形式と同じく、閾値 (eV) より上を残す
                        //                pts = pts.Where(p => p.X > formDataConverter.LowEnergyCutoffValue).ToList();

                        //            if (pts.Count > 0) pts.RemoveAt(pts.Count - 1); // 261124Cl 変更: 末尾の 1 チャンネルを捨てるのは従来どおり (点が無いときは何もしない)
                        //            diffProf.SourceProfile.Pt = pts;
                        //            dp.Add(diffProf);
                        //        }
                        //    }
                        //    n++;
                        //}
                        #endregion
                    }

                    if (dp.Count > 0)
                        for (int i = 0; i < dp.Count; i++)
                        {
                            dp[i].SrcProperty = formDataConverter.HorizontalAxisProperty;
                            dp[i].ExposureTime = formDataConverter.ExposureTime;
                            dp[i].SubtractBackground = false;
                        }
                }
            }

            #endregion

            if (dp.Count > 0)
            {
                //処理時間短縮のために、最後から一つ手前のDiffractionProfileまでを一気に入力
                var skipped = skipAxisPropertyChangedEvent; // 261201Cl 追加
                skipAxisPropertyChangedEvent = true;
                try // 261201Cl 追加
                {
                    for (int i = 0; i < dp.Count - 1; i++)
                        AddProfileToCheckedListBox(dp[i], checkBoxAll.Checked, false, false);
                }
                finally { skipAxisPropertyChangedEvent = skipped; } // 261201Cl 変更: 複数のファイルをまとめて読んでいる間は、止めたままにする
                //AddProfileToCheckedListBox(dp[^1], checkBoxAll.Checked, true, false); // 261201Cl 変更前: まとめて読んでいる間も、1 ファイルごとに全部の測定から表示範囲を求めていた
                AddProfileToCheckedListBox(dp[^1], checkBoxAll.Checked, isDrawn, false); // 261201Cl 変更
                newProfiles.UnionWith(dp); // 261201Cl 追加

                // 261201Cl 追加: pdi2 の両端に強度 0 の点が続くとき (積分の範囲に画素が無い所など)、点は残し、最初の表示範囲だけをその内側にする
                if (ext == "pdi2" && isDrawn)
                {
                    // 0 かどうかは、表示の強度 (対数・背景を引いた後) ではなく測定の強度で見る。いま読んだもの以外は、表示しているものの全範囲を残す
                    double x0 = double.PositiveInfinity, x1 = double.NegativeInfinity;
                    bool hasZeroEnds = false;
                    foreach (var d in dataSet.DataTableProfile.CheckedItems)
                    {
                        var pt = d.SourceProfile.Pt;
                        int first = 0, last = pt.Count - 1;
                        if (newProfiles.Contains(d) && pt.FindIndex(q => q.Y != 0) is var i0 && i0 >= 0)
                        {
                            (first, last) = (i0, pt.FindLastIndex(q => q.Y != 0));
                            hasZeroEnds |= first > 0 || last < pt.Count - 1;
                        }
                        if (last < 0) continue;
                        var xs = pt.GetRange(first, last - first + 1).Select(q => q.X).ToArray();
                        //foreach (var x in HorizontalAxisConverter.Convert([xs.Min(), xs.Max()], d.SrcProperty, HorizontalAxisProperty)) // 261202Cl 変更前
                        //{
                        //    var shown = x + (d.IsShiftX ? d.ShiftX : 0);
                        //    if (d.DoesTwoThetaOffset && AxisMode == HorizontalAxis.Angle && Math.Tan(shown / 360 * Math.PI) is var tan) // 共有の SetConvertedProfile と同じ式
                        //        shown += d.TwoThetaOffsetCoeff0 + d.TwoThetaOffsetCoeff1 * tan + d.TwoThetaOffsetCoeff2 * tan * tan;
                        //    if (double.IsFinite(shown))
                        //        (x0, x1) = (Math.Min(x0, shown), Math.Max(x1, shown));
                        //}
                        // 261202Cl 変更: 補正 → 換算 → シフトは共有の ConvertSourceX に任せる。係数によっては途中で折り返すので、両端だけでなく全部の点で求める
                        d.DstProperty = HorizontalAxisProperty;
                        foreach (var shown in d.ConvertSourceX(xs).Where(double.IsFinite))
                            (x0, x1) = (Math.Min(x0, shown), Math.Max(x1, shown));
                    }
                    if (hasZeroEnds && x0 < x1)
                    {
                        LowerX = Math.Max(MinimalX, x0);
                        UpperX = Math.Min(MaximalX, x1);
                        Draw();
                    }
                }

                Text = $"PDIndexer   {Version.VersionAndDate}   {dp[^1].Name}";
                if (isDrawn) // 261201Cl 条件を追加
                    formFitting.ChangeHorizontalAxis();
                return;
            }
        }
        
        //pdi,ras, 拡張csv, nxs 形式ではないとき. csvは通常の場合はこちらに入ってくる
        if (ext != "pdi" && ext != "ras" && ext != "nxs")
        {
            List<string> strList = []; //260317Cl new List<T>() → []
            using (var reader = new StreamReader(fileName, Encoding.UTF8))
                while (!reader.EndOfStream)
                    strList.Add(reader.ReadLine());


            //if (strList.Count <= 3) // 261201Cl 変更前: バイナリの xbm は改行が少ないと、ここで終わっていた
            if (strList.Count <= 3 && ext != "xbm") // 261201Cl 変更
                return;

            DiffractionProfile2 diffProf = new DiffractionProfile2();
            formDataConverter.textBox.Lines = [.. strList];

            #region Fit2Dデータ
            if (ext == "chi")
            {
                formDataConverter.SetProperty(FileProperties[(int)FileType.CHI]);

                if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK)
                {
                    FileProperties[(int)FileType.CHI] = formDataConverter.GetProperty();

                    for (int i = 4; i < strList.Count; i++)
                    {
                        var str = strList[i].Split(' ', true);
                        if (str.Length == 4)
                        {
                            var str1 = str[1];
                            var str3 = str[3];
                            //if (Miscellaneous.IsDecimalPointComma)
                            //{
                            //    str1 = str1.Replace('.', ',');
                            //    str3 = str3.Replace('.', ',');
                            //}
                            //diffProf.SourceProfile.Pt.Add(new PointD(Convert.ToDouble(str1), Convert.ToDouble(str3)));
                            diffProf.SourceProfile.Pt.Add(new PointD(str1.ToDouble(), str3.ToDouble()));
                        }
                        else
                            break;
                    }
                }
                else return;
            }
            #endregion

            #region XBM形式 SP8_BL4B2のデータらしい
            else if (fileName.ToLower().EndsWith("xbm"))
            {
                formDataConverter.SetProperty(FileProperties[(int)FileType.XBM]);

                using var br = new BinaryReader(new FileStream(fileName, FileMode.Open, FileAccess.Read));
                // 260712Cl 記法近代化: new Func<...>(ラムダ) → 自然型ラムダ (getString/getDouble/getInt16)
                var getString = (int position, int count) =>
                {
                    char[] temp = new char[count];
                    br.BaseStream.Position = position;
                    br.Read(temp, 0, temp.Length);
                    return new string(temp).TrimEnd();
                };

                var getDouble = (int position) =>
                {
                    br.BaseStream.Position = position;
                    return br.ReadDouble();
                };

                var getInt16 = (int position) =>
                {
                    br.BaseStream.Position = position;
                    return br.ReadInt16();
                };

                // 260712Cl 記法近代化: '+' 連結チェーン → 文字列補間
                diffProf.Comment = $"Sample name: {getString(0x4, 64)}";
                diffProf.Comment += $"\r\nProfile number: {getString(0x44, 64)}";
                diffProf.Comment += $"\r\nDate,Time,Span: {getString(0x84, 8)}, {getString(0x8c, 6)}, {getString(0x92, 6)}";
                diffProf.Comment += $"\r\nOperator name: {getString(0x98, 30)}";
                diffProf.Comment += $"\r\nComment: {getString(0xB6, 100)}";
                diffProf.Comment += $"\r\nEGC1,2,3: {getDouble(0x59A)}, {getDouble(0x5A2)}, {getDouble(0x5AA)}";
                diffProf.Comment += $"\r\n2Theta(deg): {getDouble(0x05B2)}";
                diffProf.Comment += $"\r\nLive/Real time (sec): {getDouble(0x05F4)}/{getDouble(0x05EC)}";
                diffProf.Comment += $"\r\nDead time (%): {getDouble(0x0686)}";
                diffProf.Comment += $"\r\nTemperature (degC): {getDouble(0x05D2)}";
                diffProf.Comment += $"\r\nRing current (mA): {getDouble(0x05C2) * 10}";
                diffProf.Comment += $"\r\nCounting rate: {getDouble(0x05E2)}";
                diffProf.Comment += $"\r\nPress conditions X:NA, Y:NA, Z:NA, Phi(deg): {getDouble(0x0616)}";
                diffProf.Comment += $"\r\nIncident slit conditions (mm) V: {getDouble(0x068E)}, H: {getDouble(0x0696)}";
                diffProf.Comment += $"\r\nReceiving slit conditions (mm) V: {getDouble(0x06B6)}, H: {getDouble(0x06BE)}, Collimator:NA";
                diffProf.Comment += $"\r\nHeating conditions  V(V): {getDouble(0x05BA)}, C(A): {getDouble(0x06E6)}, P(W): {getDouble(0x066E)}, R(OHM): {getDouble(0x0676)}";

                //formDataConverter.TakeoffAngleText = getDouble(0x05B2).ToString(); // 261201Cl 変更前
                formDataConverter.EDXDetectorNumber = 1; // 261201Cl 追加
                formDataConverter.TakeoffAngle = getDouble(0x05B2) / 180 * Math.PI; // 261201Cl 変更: 数値で渡す
                formDataConverter.ExposureTime = getDouble(0x05F4);

                double[][] egc = [[0.0, 0.0, 0.0]];
                egc[0][0] = getDouble(0x59A);
                egc[0][1] = getDouble(0x5A2);
                egc[0][2] = getDouble(0x5AA);
                formDataConverter.EGC = egc;

                formDataConverter.VisibleEDXSetting = true;

                int length = getInt16(0x814);
                br.BaseStream.Position = 0x816;

                if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK)
                {
                    FileProperties[(int)FileType.XBM] = formDataConverter.GetProperty();
                    for (int n = 1; n < length; n++)
                    {
                        double x = (formDataConverter.EGC[0][0] + formDataConverter.EGC[0][1] * n + formDataConverter.EGC[0][2] * n * n) * 1000;
                        double y = br.ReadUInt32();
                        //if (!formDataConverter.LowEnergyCutoff || x > formDataConverter.LowEnergyCutoffValue / 1000) // 261124Cl 変更前: x (eV) を閾値 (eV) の 1/1000 と比べていた (既定 10000 eV でも 10 eV で切っていた)
                        if (!formDataConverter.LowEnergyCutoff || x > formDataConverter.LowEnergyCutoffValue) // 261124Cl 変更: eV どうしで比べる
                            //diffProf.SourceProfile.Pt.Add(new PointD(x, y)); // 261201Cl 変更前: keV を選んでも eV の数値のままだった
                            diffProf.SourceProfile.Pt.Add(new PointD(x / EdxReader.UnitDivisor(formDataConverter.EnergyUnit), y)); // 261201Cl 変更
                    }
                }
                else
                    return;
            }
            #endregion

            #region RPT形式 (gennie file)
            else if (ext == "rpt")
            {
                formDataConverter.SetProperty(FileProperties[(int)FileType.RPT]);

                //TakeoffAngle
                //formDataConverter.TakeoffAngleText = strList[^4].Split(',', true)[0]; // 261201Cl 変更前: 現在のカルチャで読むので、小数点が ',' の環境では 4.95 が 495 になった
                formDataConverter.TakeoffAngle = strList[^4].Split(',', true)[0].ToDouble() / 180 * Math.PI; // 261201Cl 変更
                //formDataConverter.ExposureTime = Convert.ToDouble(strList[^5].Split(' ', true)[1]);
                formDataConverter.ExposureTime = strList[^5].Split(' ', true)[1].ToDouble();

                formDataConverter.EDXDetectorNumber = 1;
                double[][] egc = [[0.0, 0.0, 0.0]];
                //egc[0][0] = Convert.ToDouble(strList[^1].Split(',', true)[0]);
                //egc[0][1] = Convert.ToDouble(strList[^1].Split(',', true)[1]);
                egc[0][0] = strList[^1].Split(',', true)[0].ToDouble();
                egc[0][1] = strList[^1].Split(',', true)[1].ToDouble();
                formDataConverter.EGC = egc;

                if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK)
                {
                    FileProperties[(int)FileType.RPT] = formDataConverter.GetProperty();
                    int n = 1;
                    for (int i = 1; i < strList.Count - 6; i++)
                    {
                        var str = strList[i].Split(' ', true);
                        for (int j = 0; j < str.Length; j++)
                        {
                            double x = (formDataConverter.EGC[0][0] + formDataConverter.EGC[0][1] * n) * 1000;
                            n++;
                            //if (!formDataConverter.LowEnergyCutoff || x > formDataConverter.LowEnergyCutoffValue / 1000) // 261124Cl 変更前: x (eV) を閾値 (eV) の 1/1000 と比べていた (既定 10000 eV でも 10 eV で切っていた)
                            if (!formDataConverter.LowEnergyCutoff || x > formDataConverter.LowEnergyCutoffValue) // 261124Cl 変更: eV どうしで比べる
                                //diffProf.SourceProfile.Pt.Add(new PointD(x, Convert.ToDouble(str[j])));
                                //diffProf.SourceProfile.Pt.Add(new PointD(x, str[j].ToDouble())); // 261201Cl 変更前
                                diffProf.SourceProfile.Pt.Add(new PointD(x / EdxReader.UnitDivisor(formDataConverter.EnergyUnit), str[j].ToDouble())); // 261201Cl 変更: 選んだ単位の数値にする
                        }
                    }
                }
                else
                    return;
            }
            #endregion

            #region npd形式
            else if (ext == "npd")
            {
                formDataConverter.SetProperty(FileProperties[(int)FileType.NPD]);

                formDataConverter.EDXDetectorNumber = 1;
                formDataConverter.EnergyUnit = EnergyUnitEnum.eV;

                double[][] egc = [[0.0, 0.0, 0.0]];
                //for (int i = 0; i < strList.Count || i < 25; i++)
                for (int i = 0; i < strList.Count; i++) // 261111Cl 変更: 25 行未満のファイルで範囲外例外になっていた。25 行以上では従来どおり全行を見る (|| のため実際は全行走査だった)
                {
                    if (strList[i].StartsWith("EGC0"))
                        egc[0][0] = strList[i].Split(',', true)[1].ToDouble();
                    if (strList[i].StartsWith("EGC1"))
                        egc[0][1] = strList[i].Split(',', true)[1].ToDouble();
                    if (strList[i].StartsWith("EGC2"))
                        egc[0][2] = strList[i].Split(',', true)[1].ToDouble();
                    if (strList[i].StartsWith("2Theta"))
                        //formDataConverter.TakeoffAngleText = strList[i].Split(',', true)[1]; // 261201Cl 変更前
                        formDataConverter.TakeoffAngle = strList[i].Split(',', true)[1].ToDouble() / 180 * Math.PI; // 261201Cl 変更
                    if (strList[i].StartsWith("Live time"))
                        formDataConverter.ExposureTime = strList[i].Split(',', true)[1].ToDouble();
                }
                formDataConverter.EGC = egc;

                if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK)
                {
                    FileProperties[(int)FileType.NPD] = formDataConverter.GetProperty();
                    for (int i = 0; i < strList.Count; i++)
                    {
                        int length = 0;
                        if (strList[i].StartsWith("Data length"))
                        {
                            length = strList[i].Split(',', true)[1].ToInt();

                            for (int j = i + 2; j < i + 2 + length; j++)
                            {
                                //var x = Convert.ToDouble(strList[j].Split(',', true)[1]) * 1000;
                                //var y = Convert.ToDouble(strList[j].Split(',', true)[2]);
                                var x = strList[j].Split(',', true)[1].ToDouble() * 1000;
                                var y = strList[j].Split(',', true)[2].ToDouble();
                                //if (!formDataConverter.LowEnergyCutoff || x > formDataConverter.LowEnergyCutoffValue / 1000) // 261124Cl 変更前: x (eV) を閾値 (eV) の 1/1000 と比べていた (既定 10000 eV でも 10 eV で切っていた)
                                if (!formDataConverter.LowEnergyCutoff || x > formDataConverter.LowEnergyCutoffValue) // 261124Cl 変更: eV どうしで比べる
                                    //diffProf.SourceProfile.Pt.Add(new PointD(x, y)); // 261201Cl 変更前
                                    diffProf.SourceProfile.Pt.Add(new PointD(x / EdxReader.UnitDivisor(formDataConverter.EnergyUnit), y)); // 261201Cl 変更: 選んだ単位の数値にする
                            }
                            break;
                        }
                    }

                }
                else
                    return;
            }
            #endregion

            #region 中性子TOFデータ
            else if (strList[0].StartsWith("**  MPLOT FILE **"))//中性子TOFデータの時
            {
                formDataConverter.WaveSource = WaveSource.Neutron;
                formDataConverter.WaveColor = WaveColor.FlatWhite;
                formDataConverter.AxisMode = HorizontalAxis.NeutronTOF;

                formDataConverter.SetProperty(FileProperties[(int)FileType.TOF]);
                if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK)
                {
                    FileProperties[(int)FileType.TOF] = formDataConverter.GetProperty();

                    for (int i = 0; i < strList.Count; i++)
                        if (strList[i].StartsWith("-----------------------------------------------"))
                        {
                            for (int j = i + 1; j < strList.Count - 1; j++)
                            {
                                var str = strList[j].Split(" ", true);
                                //var x = Convert.ToDouble(str[0]);
                                //var y = Convert.ToDouble(str[1]);
                                //var err = Convert.ToDouble(str[2]);
                                var x = str[0].ToDouble();
                                var y = str[1].ToDouble();
                                var err = str[2].ToDouble();
                                diffProf.SourceProfile.Pt.Add(new PointD(x, y));
                                diffProf.SourceProfile.Err.Add(new PointD(x, err));
                            }
                            break;
                        }

                    for (int i = 0; i < strList.Count; i++)
                    {
                        if (strList[i].StartsWith("\"\"\""))
                        {
                            var sb = new StringBuilder();
                            for (int j = i + 1; j < strList.Count; j++)
                            {
                                if (!strList[j].StartsWith("\"\"\""))
                                    sb.AppendLine(strList[j]);
                                else
                                {
                                    i = strList.Count;
                                    break;
                                }
                            }
                            diffProf.Comment = sb.ToString();
                        }
                    }
                }
            }
            #endregion

            #region xy形式 
            else if (ext == "xy" && strList[0] == "# == pyFAI calibration ==")
            {
                //if (double.TryParse(strList[15].Split(" ")[2], out var wave))
                try
                {
                    double wave = strList[15].Split(" ")[2].ToDouble();

                    formDataConverter.SetProperty(FileProperties[(int)FileType.XY]);

                    formDataConverter.WaveSource = WaveSource.Xray;
                    formDataConverter.Wavelength = wave * 1e9;

                    if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK)
                    {
                        FileProperties[(int)FileType.XY] = formDataConverter.GetProperty();

                        for (int i = 23; i < strList.Count; i++)
                        {
                            var str = strList[i].Split(' ', true);
                            if (str.Length == 2)
                                diffProf.SourceProfile.Pt.Add(new PointD(str[0].ToDouble(), str[1].ToDouble()));
                            else
                                break;
                        }
                    }
                    else return;
                }
                catch { return; }
            }
            #endregion

            #region GSA形式
            else if (ext == "gsa")
            {
                try
                {
                    formDataConverter.SetProperty(FileProperties[(int)FileType.GSA]);
                    if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK)
                    {
                        FileProperties[(int)FileType.GSA] = formDataConverter.GetProperty();

                        int i = 0;
                        for (i = strList.FindIndex(e => e.StartsWith("BANK")) + 1; i < strList.Count; i++)
                        {
                            var str = strList[i].Split(' ', true);
                            if (str.Length == 3)
                            {
                                diffProf.SourceProfile.Pt.Add(new PointD(str[0].ToDouble(), str[1].ToDouble()));
                                diffProf.SourceProfile.Err.Add(new PointD(str[0].ToDouble(), str[2].ToDouble()));
                            }
                        }
                    }
                }
                catch { return; }
            }
            #endregion

            #region そのほかのファイル形式のとき
            else//
            {
                formDataConverter.SetProperty(FileProperties[(int)FileType.OTHRES]);
                if (!showFormDataConverter || formDataConverter.ShowDialog() == DialogResult.OK)
                {
                    FileProperties[(int)FileType.OTHRES] = formDataConverter.GetProperty();

                    //カンマが小数点記号の場合は、カンマ区切りを最初ではなく最後に回す
                    if (!Miscellaneous.IsDecimalPointComma)
                        diffProf = XYFile.ConvertUnknownFileToProfileData(fileName, ',');
                    else
                        diffProf = null;

                    diffProf ??= XYFile.ConvertUnknownFileToProfileData(fileName, ' ');

                    diffProf ??= XYFile.ConvertUnknownFileToProfileData(fileName, '\t');

                    diffProf ??= XYFile.ConvertUnknownFileToProfileData(fileName, ',');

                    if (diffProf == null)
                        return;
                }
            }
            #endregion

            if (diffProf.SourceProfile.Pt.Count is 0) //260317Cl == 0 → is 0
                return;

            diffProf.SrcProperty = formDataConverter.HorizontalAxisProperty;

            diffProf.ExposureTime =  formDataConverter.ExposureTime;

            diffProf.Name = Path.GetFileName(fileName); //260712Cl 手書き抽出 → Path.GetFileName

            //線源が白色X線で、単位がkevの場合、eVに変換
            if (formDataConverter.WaveSource == Crystallography.WaveSource.Xray
                       && formDataConverter.WaveColor == WaveColor.FlatWhite
                       && formDataConverter.AxisMode == HorizontalAxis.EnergyXray
                       && formDataConverter.EnergyUnit == EnergyUnitEnum.KeV)
            {
                //for (int i = 0; i < diffProf.SourceProfile.Pt.Count; i++)
                //    diffProf.SourceProfile.Pt[i] = new PointD(1000 * diffProf.SourceProfile.Pt[i].X, diffProf.SourceProfile.Pt[i].Y);
            }

            if (diffProf.SourceProfile.Pt.Count > 0)
            {
                // 261124Cl 削除: ここで X だけを 1/1000 しても SrcProperty.TofTimeUnit は ns のままなので、共有の HorizontalAxisConverter が
                //   もう一度 ns→µs (1/1000) に換算し、1000 ns が 0.001 µs と表示されていた (Err.X も別の位置になっていた)。換算は共有側の 1 回に任せる
                //if (diffProf.SrcProperty.AxisMode == HorizontalAxis.NeutronTOF)
                //    if (diffProf.SrcProperty.TofTimeUnit == TimeUnitEnum.NanoSecond)//単位を変換する必要がある場合は
                //        for (int i = 0; i < diffProf.SourceProfile.Pt.Count; i++)
                //            diffProf.SourceProfile.Pt[i] = new PointD(diffProf.SourceProfile.Pt[i].X / 1000, diffProf.SourceProfile.Pt[i].Y);

                AddProfileToCheckedListBox(diffProf, isChecked, isDrawn, changePos);
            }

            Text = $"PDIndexer   {Version.VersionAndDate}   {Path.GetFileName(fileName)}";
        }
        formFitting.ChangeHorizontalAxis();
    }

    #endregion

    #region プロファイルのチェックボックスへの追加

    /// <summary>261201Cl 追加 (AddProfileToCheckedListBox から分けた): プロファイルを加えた後の表示の更新</summary>
    private void UpdateAfterAdding()
    {
        drawPending = false;
        InitializeCrystalPlane(); //描画する結晶面の設定
        Draw();                     //プロファイル描画
        SetFormEOS();           //EOS画面の描画
        //formFitting.ChangeCrystalFromMainForm();//formFittingの更新 // 261201Cl 変更前: この後の SetFormCrystal で面が作り直されるので、観測値が消えた
        SetFormCrystal(false);
        formFitting.ChangeCrystalFromMainForm();//formFittingの更新 // 261201Cl 変更
    }

    /// <summary>
    /// 新しいDiffractionProfileをチェックリストボックスに加える
    /// </summary>
    /// <param name="dp">加えるDiffractionProfile</param>
    /// <param name="isCheked">チェックした状態にするか</param>
    /// <param name="isDrawn">描画範囲をリセットし描画するか</param>
    /// <param name="changePos">チェックリストボックスの選択を変更するか</param>
    /// <param name="isRenewOtherProfiles"></param>
    public void AddProfileToCheckedListBox(DiffractionProfile2 dp, bool isCheked, bool isDrawn, bool changePos = true)
    {
        if (IsNeutronEnergy(dp.SrcProperty)) // 261201Cl 追加
        {
            if (skipAxisPropertyChangedEvent) WarnRead(NeutronEnergyText); // 261201Cl: まとめて読んでいる間は、1 本ごとに知らせない
            else WarnNeutronEnergy();
            return;
        }
        if (dp.Mode == DiffractionProfileMode.Concentric)
        {//ConcentricModeのとき
         //dp.CopyParameter(defaultDP);
            followingAxis = true; // 261201Cl 追加: 線源・横軸・単位を 1 つずつ替える途中の組み合わせは調べない
            try
            {
            if (checkBoxChangeHorizontalAppearance.Checked)
            {
                if (WaveColor != dp.SrcProperty.WaveColor) WaveColor = dp.SrcProperty.WaveColor;
                if (WaveSource != dp.SrcProperty.WaveSource) WaveSource = dp.SrcProperty.WaveSource;
                if (AxisMode != dp.SrcProperty.AxisMode) AxisMode = dp.SrcProperty.AxisMode;
             
                if (WaveLength != dp.SrcProperty.WaveLength) WaveLength = dp.SrcProperty.WaveLength;
                if (WaveSource == WaveSource.Xray)
                {
                    if (WaveColor == WaveColor.Monochrome)
                    {
                        if (XraySourceElementNumber != dp.SrcProperty.XrayElementNumber) XraySourceElementNumber = dp.SrcProperty.XrayElementNumber;
                        if (XraySourceLine != dp.SrcProperty.XrayLine) XraySourceLine = dp.SrcProperty.XrayLine;
                    }
                }

                if (TakeoffAngle != dp.SrcProperty.EnergyTakeoffAngle) TakeoffAngle = dp.SrcProperty.EnergyTakeoffAngle;
                if (TofAngle != dp.SrcProperty.TofAngle) TofAngle = dp.SrcProperty.TofAngle;
                if (TofLength != dp.SrcProperty.TofLength) TofLength = dp.SrcProperty.TofLength;

                if (AxisMode == HorizontalAxis.d && horizontalAxisUserControl.DspacingUnit != dp.SrcProperty.DspacingUnit)
                    horizontalAxisUserControl.DspacingUnit = dp.SrcProperty.DspacingUnit;
                if (AxisMode == HorizontalAxis.EnergyXray || AxisMode == HorizontalAxis.EnergyElectron || AxisMode== HorizontalAxis.EnergyNeutron )
                if(horizontalAxisUserControl.EnergyUnit != dp.SrcProperty.EnergyUnit)
                    horizontalAxisUserControl.EnergyUnit = dp.SrcProperty.EnergyUnit;
                
                if(AxisMode== HorizontalAxis.Angle && horizontalAxisUserControl.TwoThetaUnit != dp.SrcProperty.TwoThetaUnit)
                    horizontalAxisUserControl.TwoThetaUnit = dp.SrcProperty.TwoThetaUnit;
                if (AxisMode == HorizontalAxis.WaveNumber && horizontalAxisUserControl.WaveNumberUnit != dp.SrcProperty.WaveNumberUnit)
                    horizontalAxisUserControl.WaveNumberUnit = dp.SrcProperty.WaveNumberUnit;
                if (AxisMode == HorizontalAxis.NeutronTOF && horizontalAxisUserControl.TofTimeUnit != dp.SrcProperty.TofTimeUnit) // 261201Cl 追加
                    horizontalAxisUserControl.TofTimeUnit = dp.SrcProperty.TofTimeUnit;
            }
            // 261201Cl 追加: 2θ の補正は度の式なので、補正のある測定が (加えるものか、一覧に) あるときは、横軸を度にする
            //KeepDegreesFor(radioButtonMultiProfileMode.Checked ? dataSet.DataTableProfile.Items.Append(dp) : [dp]); // 261202Cl 変更前: 2θ の補正は、換算の前に測定の軸で行われるようになったので、横軸を度に保たなくてよい
            }
            finally { followingAxis = false; }
            if (axisStale && !skipAxisPropertyChangedEvent && radioButtonMultiProfileMode.Checked) // 261201Cl 追加: 換算を止めている間に横軸が替わっていたら、前からあるものを先に換算し直す
                horizontalAxisUserControl_AxisPropertyChanged();
            // 261201Cl 追加: 縦軸の設定 (CPS・対数) はプロファイルごとのフラグなので、追加のときも画面の設定を入れる。
            //   以前はラジオボタンを切り替えた時にしか入れず、対数表示でも新しいデータがリニアで描かれた (pdi に保存された対数の印もそのまま効いた)
            dp.IsCPS = radioButtonCountsPerStep.Checked;
            dp.IsLogIntensity = radioButtonLogarithm.Checked;
            dp.SetConvertedProfile(HorizontalAxisProperty);

            //マルチパターンモードかつChangeColorモードのときは
            if (dp.ColorARGB == null)
                if (radioButtonMultiProfileMode.Checked && checkBoxChangeColor.Checked)
                    dp.ColorARGB = generateRandomColor().ToArgb();
                else//デフォルトカラーを設定
                    dp.ColorARGB = Color.Blue.ToArgb();

            var bmp = new Bitmap(18, 18);
            using (var g = Graphics.FromImage(bmp))
                g.Clear(Color.FromArgb((int)dp.ColorARGB));

            if (radioButtonSingleProfileMode.Checked)//シングルパターンモードのとき
                dataSet.DataTableProfile.Rows.Clear();

            dataSet.DataTableProfile.Rows.Add([isCheked, dp, bmp]);
            if (changePos)
                bindingSourceProfile.Position = dataSet.DataTableProfile.Items.Count - 1;

            drawPending = !isDrawn; // 261201Cl 追加
            if (isDrawn)
            {
                SetDrawRangeLimit();//描画範囲の上限、下限を設定
                ResetDrawRange(); //描画範囲をリセット
                UpdateAfterAdding(); // 261201Cl 変更: まとめ読みの後始末と共通にした
            }
        }
        else
        {//RadialModeのとき
            // 261202Cl 削除 (コメントアウト): Radial の X (方位角 χ) は換算されない (共有 a24b2ae) ので、表示の横軸を合わせる意味が無い。
            //   AxisMode = None は横軸の部品が受け付けず、波長などを書き換えて、並んでいる同心円積分のプロファイルの位置を動かしていた。
            //   χ の表示 (横軸の名前・範囲・回折線を描かない) は、選んだプロファイルの種類を見て Draw が切り替える
            //if (checkBoxChangeHorizontalAppearance.Checked)
            //{
            //    AxisMode = HorizontalAxis.None;
            //    XraySourceElementNumber = dp.SrcProperty.XrayElementNumber;
            //    XraySourceLine = dp.SrcProperty.XrayLine;
            //    if (XraySourceElementNumber == 0)
            //        WaveLength = dp.SrcProperty.WaveLength;
            //    TakeoffAngle = dp.SrcProperty.EnergyTakeoffAngle;
            //}
            // 261201Cl 追加: 縦軸の設定 (CPS・対数) はプロファイルごとのフラグなので、追加のときも画面の設定を入れる。
            //   以前はラジオボタンを切り替えた時にしか入れず、対数表示でも新しいデータがリニアで描かれた (pdi に保存された対数の印もそのまま効いた)
            dp.IsCPS = radioButtonCountsPerStep.Checked;
            dp.IsLogIntensity = radioButtonLogarithm.Checked;
            dp.SetConvertedProfile(HorizontalAxisProperty);

            //マルチパターンモードかつChangeColorモードのときは
            if (dp.ColorARGB == null)
                if (radioButtonMultiProfileMode.Checked && checkBoxChangeColor.Checked)
                    dp.ColorARGB = generateRandomColor().ToArgb();
                else//デフォルトカラーを設定
                    dp.ColorARGB = Color.Blue.ToArgb();

            var bmp = new Bitmap(18, 18);
            using (var g = Graphics.FromImage(bmp))
                g.Clear(Color.FromArgb((int)dp.ColorARGB));

            if (radioButtonSingleProfileMode.Checked)//シングルパターンモードのとき
                dataSet.DataTableProfile.Rows.Clear();//消去

            dataSet.DataTableProfile.Rows.Add([isCheked, dp, bmp]);//新しいプロファイルを追加
            if (changePos)
                bindingSourceProfile.Position = dataSet.DataTableProfile.Items.Count - 1;

            if (isDrawn)
            {
                SetDrawRangeLimit();//描画範囲の上限、下限を設定
                ResetDrawRange(); //描画範囲をリセット
                Draw();                     //プロファイル描画
            }
        }
    }

    public Color generateRandomColor()
    {
        var max = 192 + Random.Shared.Next(64); //260712Cl new Random() → Random.Shared
        var mid1 = Random.Shared.Next(128);
        var mid2 = Random.Shared.Next(128);
        if (dataSet.DataTableProfile.Items.Count is 0) //260317Cl == 0 → is 0 //直前のプロファイルがない時はR>G>Bの色を返す
            return Color.FromArgb(max, mid1, mid2);
        else//直前のプロファイルがある時はその色となるべく違う色を返す  
        {
            int red = Color.FromArgb(dataSet.DataTableProfile.Items[^1].ColorARGB.Value).R;
            int green = Color.FromArgb(dataSet.DataTableProfile.Items[^1].ColorARGB.Value).G;
            int blue = Color.FromArgb(dataSet.DataTableProfile.Items[^1].ColorARGB.Value).B;

            if (red >= green && red >= blue)//直前が赤優勢のとき
                return Color.FromArgb(mid1, max, mid2);//緑優勢を返す

            else if (green >= red && green >= blue) //直前が緑優勢のとき
                return Color.FromArgb(mid1, mid2, max);//青優勢を返す

            else  //直前が青優勢のとき
                return Color.FromArgb(max, mid1, mid2);//赤優勢を返す
        }
    }


    #endregion

    #region 結晶データ読み書き
    //結晶データのセーブ
    public void menuItemSaveCrystalData_Click(object sender, System.EventArgs e)
    {
        //List<Crystal> cry = []; //260317Cl new List<T>() → []
        //for (int i = 0; i < dataSet.DataTableCrystal.Count; i++)
        //    cry.Add(dataSet.DataTableCrystal.Items[i]);
        List<Crystal> cry = dataSet.DataTableCrystal.Items; // 261111Cl 変更: ループで Items[i] を呼ぶと O(n²)。Items 自体が新しい List

        //var formCrystalSelection = new FormCrystalSelection { LoadMode = false }; // (260624Ch) 旧: Form が未破棄
        using var formCrystalSelection = new FormCrystalSelection { LoadMode = false }; // (260624Ch)
        formCrystalSelection.SetCrystalList(cry);
        if (formCrystalSelection.ShowDialog() == DialogResult.OK && formCrystalSelection.CheckedCrystalList.Length > 0)
        {
            //var Dlg = new SaveFileDialog() { Filter = "xml|*.Xml" }; // (260624Ch) 旧: Dialog が未破棄
            using var Dlg = new SaveFileDialog() { Filter = "xml|*.Xml" }; // (260624Ch)
            if (Dlg.ShowDialog() == DialogResult.OK)
                try
                {
                    //ConvertCrystalData.SaveCrystalListXml(formCrystalSelection.CheckedCrystalList, Dlg.FileName); // 261124Cl 変更前: 失敗 (false) を無視していた
                    if (!ConvertCrystalData.SaveCrystalListXml(formCrystalSelection.CheckedCrystalList, Dlg.FileName)) // 261124Cl 変更
                        MessageBox.Show(PdiText.CannotWriteFile);
                }
                catch
                {
                    MessageBox.Show(PdiText.CannotWriteFile); //260625Cl 多言語化(旧 日本語only "ファイルが書き込みません" を英語 canonical 化)
                }
        }
    }

    public void saveCrystal(string filename, Crystal[] crystals = null)
    {
        try
        {
            if (crystals == null)
            {
                //List<Crystal> cry = []; //260317Cl new List<T>() → []
                //for (int i = 0; i < dataSet.DataTableCrystal.Count; i++)
                //    cry.Add(dataSet.DataTableCrystal.Items[i]);
                //crystals = [.. cry];
                crystals = [.. dataSet.DataTableCrystal.Items]; // 261111Cl 変更: ループで Items[i] を呼ぶと O(n²)
            }
            if (!filename.ToLower().EndsWith(".xml"))
                filename += ".xml";

            //ConvertCrystalData.SaveCrystalListXml(crystals, filename); // 261124Cl 変更前: 失敗 (false) を無視していた
            if (!ConvertCrystalData.SaveCrystalListXml(crystals, filename)) // 261124Cl 変更
                MessageBox.Show(PdiText.CannotWriteFile);
        }
        catch
        {
            MessageBox.Show(PdiText.CannotWriteFile); //260625Cl 多言語化(旧 日本語only "ファイルが書き込みません" を英語 canonical 化)
        }

    }

    //結晶データの読み込み
    public void menuItemReadCrystalData_Click(object sender, System.EventArgs e)
    {
        //var Dlg = new OpenFileDialog() { Filter = "xml|*.Xml" }; // (260624Ch) 旧: Dialog が未破棄
        using var Dlg = new OpenFileDialog() { Filter = "xml|*.Xml" }; // (260624Ch)
        if (Dlg.ShowDialog() == DialogResult.OK)
            readCrystal(Dlg.FileName, true, true);
    }
    private void readAndAddToolStripMenuItem_Click(object sender, EventArgs e)
    {
        //var Dlg = new OpenFileDialog() { Filter = "xml|*.Xml" }; // (260624Ch) 旧: Dialog が未破棄
        using var Dlg = new OpenFileDialog() { Filter = "xml|*.Xml" }; // (260624Ch)
        if (Dlg.ShowDialog() == DialogResult.OK)
            readCrystal(Dlg.FileName, true, false);
    }

    public void readCrystal(string fileName, bool showSelectionDialog, bool clearPresentData)
    {
        // 261124Cl 削除: 開くだけで原本を全行読み直して同じファイルへ上書きしていた (読み取り専用なら失敗し、途中で失敗すると原本が壊れる)。
        //   旧書式の置換は共有の ConvertCrystalData.ConvertToCrystalList がメモリ上で行う (261105Cl) ので、書き戻しは不要。
        //var sb = new StringBuilder();
        //using (var sr = new StreamReader(fileName, Encoding.UTF8)) // (260624Ch)
        //    while (sr.Peek() > -1)
        //        sb.AppendLine(sr.ReadLine());
        //using (var sw = new StreamWriter(fileName, false, Encoding.UTF8)) // (260624Ch)
        //    sw.WriteLine(sb);


        List<Crystal> crystalArray = []; //260317Cl new List<T>() → []


        //crystalArray.AddRange(ConvertCrystalData.ConvertToCrystalList(fileName)); // 261124Cl 変更前: 読み込み失敗で null が返ると AddRange が例外
        crystalArray.AddRange(ConvertCrystalData.ConvertToCrystalList(fileName) ?? []); // 261124Cl 変更


        if (crystalArray.Count is 0) return; //260317Cl == 0 → is 0

        if (showSelectionDialog)
        {
            //var formCrystalSelection = new FormCrystalSelection { LoadMode = true }; // (260624Ch) 旧: Form が未破棄
            using var formCrystalSelection = new FormCrystalSelection { LoadMode = true }; // (260624Ch)
            formCrystalSelection.SetCrystalList(crystalArray);

            if (formCrystalSelection.ShowDialog() == DialogResult.OK)//セレクションダイアログを表示
            {
                crystalArray.Clear();
                crystalArray.AddRange(formCrystalSelection.CheckedCrystalList);
            }
            else return;
            if (crystalArray.Count is 0) return; // 261124Cl 追加: 全部のチェックを外して OK すると、現在の一覧を消した後に crystalArray[0] で例外になっていた
        }

        if (clearPresentData)
        {
            for (int i = 0; i < dataSet.DataTableCrystal.Rows.Count; i++)
                if (!((Crystal)dataSet.DataTableCrystal.Rows[i][1]).Reserved)
                    dataSet.DataTableCrystal.Rows.RemoveAt(i--);
        }


        //何らかの原因で同一のReserved結晶が存在する場合は、片方(大きなインデックス)を削除
        for (int j = 0; j < dataSet.DataTableCrystal.Rows.Count; j++)
        {
            var c1 = (Crystal)dataSet.DataTableCrystal.Rows[j][1];
            if (c1.Reserved)
                for (int i = j + 1; i < dataSet.DataTableCrystal.Rows.Count; i++)
                {
                    var c2 = (Crystal)dataSet.DataTableCrystal.Rows[i][1];
                    if (c2.Reserved && c2.Name == c1.Name && c2.Journal == c1.Journal)
                        dataGridViewCrystals.Rows.RemoveAt(i);
                }
        }



        //もし読み込んだ結晶リストにReservedされたCrystalがあれば入れ替える
        //crystalArray[0].FlexibleMode = true; // 261124Cl 変更前: 選択ダイアログで通常の結晶だけを選んでも、その先頭を Flexible にしていた
        // 261124Cl 変更: 選択ダイアログを出さない読み込み (リスト全体。先頭は Flexible Crystal) か、選んだ先頭が Flexible Crystal のときだけ
        if (!showSelectionDialog || crystalArray[0].Name == "Flexible Crystal")
            crystalArray[0].FlexibleMode = true;
        for (int j = 0; j < dataSet.DataTableCrystal.Rows.Count; j++)
        {
            var c = (Crystal)dataSet.DataTableCrystal.Rows[j][1];
            if (c.Reserved)
                for (int i = 0; i < crystalArray.Count; i++)
                {
                    if (crystalArray[i].Name == c.Name && crystalArray[i].Journal == c.Journal)
                    {
                        crystalArray[i].Reserved = true;
                        dataSet.DataTableCrystal.Rows[j][1] = crystalArray[i];
                        crystalArray.RemoveAt(i);
                        //break;
                    }
                }
        }

        foreach (Crystal c in crystalArray)
        {
            var bmp = new Bitmap(22, 22);
            //var g = Graphics.FromImage(bmp); // (260624Ch) 旧: Graphics が未破棄
            using (var g = Graphics.FromImage(bmp)) // (260624Ch)
                g.Clear(Color.FromArgb(c.Argb));
            dataSet.DataTableCrystal.Rows.Add([false, c, bmp]);
        }

        dataGridViewCrystals.Rows[0].DefaultCellStyle = cellStyle1;

        for (int i = 1; i < dataGridViewCrystals.Rows.Count; i++)
            if (((Crystal)dataSet.DataTableCrystal.Rows[i][1]).Reserved)
                dataGridViewCrystals.Rows[i].DefaultCellStyle = cellStyle2;

        if (bindingSourceCrystal.List.Count > 0)
            bindingSourceCrystal.Position = 0;
        InitializeCrystalPlane(); //描画する結晶面の設定				
        Draw();                     //プロファイル描画
    }

    #endregion

    #region 印刷関係
    //MenuItemから印刷処理
    private void menuItemPrint_Click(object sender, System.EventArgs e)
    {
        //var pdlg = new PrintDialog { Document = printDocument }; // (260624Ch) 旧: Dialog が未破棄
        using var pdlg = new PrintDialog { Document = printDocument }; // (260624Ch)
        if (pdlg.ShowDialog() == DialogResult.OK)
            printDocument.Print();
    }

    private void menuItemPrintPreview_Click(object sender, System.EventArgs e)
    {
        // 印刷プレビューを表示
        printPreviewDialog.ShowDialog();
    }
    private void menuItemPrintPageSetup_Click(object sender, System.EventArgs e)
    {
        pageSetupDialog1.Document = printDocument;
        if (pageSetupDialog1.ShowDialog() == DialogResult.OK)
        {
            printDocument.PrinterSettings = pageSetupDialog1.PrinterSettings;
        }
    }

    private void pd_PrintPage(object sender, System.Drawing.Printing.PrintPageEventArgs e)
    {
        DrawPrint(ref e);
        e.HasMorePages = false;
    }
    #endregion

    #region マクロメニュー関連
    private void editorToolStripMenuItem_Click(object sender, EventArgs e)
        => FormMacro.Visible = true;

    public void SetMacroToMenu(string[] name)
    {
        if (macroToolStripMenuItem.DropDownItems.Count == 1)
            macroToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
        for (int i = macroToolStripMenuItem.DropDownItems.Count - 1; i > 1; i--)
            macroToolStripMenuItem.DropDownItems.RemoveAt(i);


        for (int i = 0; i < name.Length; i++)
        {
            var item = new ToolStripMenuItem(name[i]) { Name = name[i] };
            item.Click += macroMenuItem_Click;
            macroToolStripMenuItem.DropDownItems.Add(item);
        }
    }
    void macroMenuItem_Click(object sender, EventArgs e)
        => FormMacro.RunMacroName(((ToolStripMenuItem)sender).Name, false);

    #endregion

    #region ToolStrip メニュー

    /// <summary>
    /// 選択中の結晶をCIFファイルへ変換
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void toolStripMenuItemExportCIF_Click(object sender, EventArgs e)
         => formCrystal.crystalControl.exportThisCrystalAsCIFToolStripMenuItem_Click(sender, e);

    /// <summary>
    /// 言語変更
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    // 260625Cl 変更: en/japanese 二択固定 + Language.Change のライブ再ローカライズから、項目 Tag(CultureInfo 名) 駆動 +
    //   自動再起動方式へ (多言語化 Phase 0、ReciPro FormMain と同方式・方針 §4-E)。構築済みフォームの live re-localize は
    //   ApplyResources/コード側 Loc/フォント/AutoScale の全再適用が要り投資対効果が悪いため採らない。選択カルチャを
    //   CurrentUICulture へ入れてから Application.Restart() で再起動し、既存の保存/復元経路 (FormClosing→Registry(Write) が
    //   CurrentUICulture.Name を永続化 → 再起動後 Registry(Read) が SupportedCultures.Resolve で復元) にそのまま乗せる。
    //   旧:
    //     englishToolStripMenuItem.Checked = ((ToolStripMenuItem)sender).Name.Contains("english");
    //     japaneseToolStripMenuItem.Checked = !englishToolStripMenuItem.Checked;
    //     Thread.CurrentThread.CurrentUICulture = englishToolStripMenuItem.Checked ? new CultureInfo("en") : new CultureInfo("ja");
    //     Language.Change(this);
    /// <summary>261201Cl 追加: 言語の変更で、終了した後に起動し直すかどうか (Program.Main が見る)</summary>
    internal static bool RestartRequested;

    private void languageToolStripMenuItem_Click(object sender, EventArgs e)
    {
        var culture = Crystallography.SupportedCultures.Resolve(LanguageMenuItemCulture((ToolStripMenuItem)sender));

        // 既に現在の言語を選んだだけなら何もしない (再クリックでの無用な再起動を防ぐ)。
        if (culture.Name == Crystallography.SupportedCultures.Current.Name)
        {
            UpdateLanguageMenuChecks(culture.Name);
            return;
        }

        // 切替には再起動が要る (作業中の状態は失われる) ことを、まだ切り替わっていない現在の言語で確認する。
        var msg = Crystallography.Localization.Loc(
            en: $"Switching the display language to \"{culture.NativeName}\" requires restarting PDIndexer.\nUnsaved work will be lost. Restart now?",
            ja: $"表示言語を「{culture.NativeName}」に切り替えるには PDIndexer の再起動が必要です。\n保存していない作業は失われます。今すぐ再起動しますか？",
            de: $"Um die Anzeigesprache auf \"{culture.NativeName}\" umzustellen, muss PDIndexer neu gestartet werden.\nNicht gespeicherte Arbeit geht verloren. Jetzt neu starten?", fr: $"Le passage de la langue d'affichage à « {culture.NativeName} » nécessite le redémarrage de PDIndexer.\nLe travail non enregistré sera perdu. Redémarrer maintenant ?", es: $"Para cambiar el idioma a \"{culture.NativeName}\" es necesario reiniciar PDIndexer.\nSe perderá el trabajo no guardado. ¿Reiniciar ahora?",
            pt: $"Para mudar o idioma para \"{culture.NativeName}\" é necessário reiniciar o PDIndexer.\nO trabalho não salvo será perdido. Reiniciar agora?", it: $"Per passare alla lingua \"{culture.NativeName}\" occorre riavviare PDIndexer.\nIl lavoro non salvato andrà perso. Riavviare ora?", ru: $"Чтобы переключить язык на «{culture.NativeName}», нужно перезапустить PDIndexer.\nНесохранённая работа будет потеряна. Перезапустить сейчас?",
            zhHans: $"将显示语言切换为“{culture.NativeName}”需要重新启动 PDIndexer。\n未保存的工作将会丢失。现在重新启动吗？", zhHant: $"將顯示語言切換為「{culture.NativeName}」需要重新啟動 PDIndexer。\n未儲存的工作將會遺失。現在重新啟動嗎？", ko: $"표시 언어를 \"{culture.NativeName}\"(으)로 바꾸려면 PDIndexer를 다시 시작해야 합니다.\n저장하지 않은 작업은 사라집니다. 지금 다시 시작하시겠습니까?");
        if (MessageBox.Show(this, msg, Crystallography.Localization.Loc(en: "Change language", ja: "言語の変更",
            de: "Sprache ändern", fr: "Changer de langue", es: "Cambiar idioma",
            pt: "Alterar idioma", it: "Cambia lingua", ru: "Смена языка",
            zhHans: "更改语言", zhHant: "變更語言", ko: "언어 변경"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            // キャンセル: メニューのチェックを現在の言語へ戻す。
            UpdateLanguageMenuChecks(Crystallography.SupportedCultures.Current.Name);
            return;
        }

        var previous = Thread.CurrentThread.CurrentUICulture; // 261201Cl 追加
        Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(culture.Name);
        UpdateLanguageMenuChecks(culture.Name);
        //Application.Restart(); // FormClosing→Registry(Write) で新カルチャが保存され、再起動後に復元される // 261201Cl 変更前: 終了を取り消しても新しいプロセスを起動していた
        // 261201Cl 変更: 普通に閉じ、閉じ終わったら Program.Main が新しいプロセスを起動する (FormClosed→Registry(Write) で新カルチャが保存される)。取り消されたら元の言語に戻す
        RestartRequested = true;
        Close();
        if (!IsDisposed)
        {
            RestartRequested = false;
            Thread.CurrentThread.CurrentUICulture = previous;
            UpdateLanguageMenuChecks(Crystallography.SupportedCultures.Current.Name);
        }
    }

    // 260625Cl 追加: 言語メニュー各項目のチェックを現在カルチャに合わせて更新する (Load 時と切替時で共用)。
    private void UpdateLanguageMenuChecks(string currentName)
    {
        foreach (ToolStripItem it in languageToolStripMenuItem.DropDownItems)
            if (it is ToolStripMenuItem mi)
                mi.Checked = LanguageMenuItemCulture(mi) == currentName;
    }

    // 260625Cl 追加: 言語メニュー項目を中央 allow-list (SupportedCultures) から動的生成する。Released=true の言語だけを
    //   自言語表記 (NativeName) で並べ、Tag に CultureInfo 名を入れて Tag 駆動の切替/チェック更新に乗せる。
    //   → 言語を増やすときは SupportedCultures.cs で Released=true にするだけでメニューに出る (Designer 編集不要)。
    private void PopulateLanguageMenu()
    {
        languageToolStripMenuItem.DropDownItems.Clear();
        foreach (var c in Crystallography.SupportedCultures.All)
        {
            if (!c.Released)
                continue;
            var item = new ToolStripMenuItem(c.NativeName) { Tag = c.Name, Name = c.Name + "ToolStripMenuItem" };
            item.Click += languageToolStripMenuItem_Click;
            languageToolStripMenuItem.DropDownItems.Add(item);
        }
    }

    // 260625Cl 追加: 言語メニュー項目が表すカルチャ名。PopulateLanguageMenu が生成する項目は Tag(CultureInfo 名) を必ず持つ。
    //   Name からの english/japanese 解決は旧 Designer 固定項目向けの後方互換 (PopulateLanguageMenu 適用後は通らない)。
    private static string LanguageMenuItemCulture(ToolStripMenuItem item)
        => (item.Tag as string) ?? (item.Name.Contains("english") ? "en" : item.Name.Contains("japanese") ? "ja" : null);

    /// <summary>
    /// クリップボード監視
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void watchReadClipboardToolStripMenuItem_CheckedChanged(object sender, EventArgs e)
    {
        ChangeClipboardChain(this.Handle, NextHandle);//とりあえず切って
        if (watchReadClipboardToolStripMenuItem.Checked)//必要であればつなげる
            NextHandle = SetClipboardViewer(this.Handle);

    }
    private void resetClipboardViewer()
    {
        ChangeClipboardChain(this.Handle, NextHandle);//とりあえず切って
        Thread.Sleep(100);
        NextHandle = SetClipboardViewer(this.Handle);
    }

    /// <summary>
    /// ディレクトリ監視
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void toolStripTextBoxDirectoryToWatch_TextChanged(object sender, EventArgs e)
    {
        if (toolStripTextBoxDirectoryToWatch.Text != "")
        {
            watcher.Path = toolStripTextBoxDirectoryToWatch.Text;
            watchReadANewProfileToolStripMenuItem_CheckedChanged(new object(), new EventArgs());
        }
    }

    private void watchReadANewProfileToolStripMenuItem_CheckedChanged(object sender, EventArgs e)
    {
        watcher.EnableRaisingEvents = watchReadANewProfileToolStripMenuItem.Checked && Directory.Exists(watcher.Path);
    }

    private void setDirectoryToTheWatchToolStripMenuItem_Click(object sender, EventArgs e)
    {
        //var dlg = new FolderBrowserDialog(); // (260624Ch) 旧: Dialog が未破棄
        using var dlg = new FolderBrowserDialog(); // (260624Ch)
        if (dlg.ShowDialog() == DialogResult.OK)
            toolStripTextBoxDirectoryToWatch.Text = dlg.SelectedPath;
    }

    /// <summary>
    /// ツールチップ 有効/無効
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void toolTipToolStripMenuItem_Click(object sender, EventArgs e)
        => toolTip.Active = toolTipToolStripMenuItem.Checked;

    //MenuItemから終了処理
    private void menuItemClose_Click(object sender, EventArgs e) => this.Close();

    private void aboutMeToolStripMenuItem_Click(object sender, EventArgs e)
    {
        //new FormAboutMe().ShowDialog(); // (260624Ch) 旧: Form が未破棄
        using var form = new FormAboutMe(); // (260624Ch)
        form.ShowDialog(); // (260624Ch)
    }

    //結晶データをリセットする
    private void resetInitialCrystalDataToolStripMenuItem_Click(object sender, EventArgs e)
        => readCrystal(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location) + "\\default.Xml", false, true);

    //プロファイル保存
    public void savePatternProfileToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (dataSet.DataTableProfile.Items.Count > 0)
        {
            //var dialog = new SaveFileDialog { Filter = "*.pdi2|*.pdi2" }; // (260624Ch) 旧: Dialog が未破棄
            using var dialog = new SaveFileDialog { Filter = "*.pdi2|*.pdi2" }; // (260624Ch)
            if (dialog.ShowDialog() == DialogResult.OK)
                SaveProfile(dialog.FileName);
        }
    }

    public void SaveProfile(string filename)
    {
        if (dataSet.DataTableProfile.Items.Count > 0)
        {
            //List<DiffractionProfile2> dp = []; //260317Cl new List<T>() → []
            //for (int i = 0; i < dataSet.DataTableProfile.Items.Count; i++)
            //    dp.Add(dataSet.DataTableProfile.Items[i]);
            List<DiffractionProfile2> dp = dataSet.DataTableProfile.Items; // 261111Cl 変更: ループで Items[i] を呼ぶと O(n²)。Items 自体が新しい List
            if (!filename.ToLower().EndsWith(".pdi2"))
                filename += ".pdi2";

            //XYFile.SavePdi2File([.. dp], filename); // 261124Cl 変更前: 失敗 (false) を無視していた
            if (!XYFile.SavePdi2File([.. dp], filename)) // 261124Cl 変更: SaveCrystal と同じく利用者に知らせる
                MessageBox.Show(PdiText.CannotWriteFile);
        }
    }

    /// <summary>
    /// ヘルプ
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    // 260625Cl 追加: PDIndexer のオンラインマニュアル(GitHub Pages)が現状整備済みの言語。これ以外の UI 言語では
    //   英語マニュアルへ落とす (404 回避)。Phase 4 で各言語マニュアルが揃ったらここに言語コードを追加するだけで点灯する。
    //private static readonly string[] manualReadyCultures = { "en", "ja" }; // 261124Cl 変更前
    // 261124Cl 変更: docs/src に 9 言語 (de/fr/es/it/pt/ru/zh-Hans/zh-Hant/ko) の全ページが揃い、Pages にも公開済み (各 /<lang>/ が 200)。
    //   en/ja のままだと、それらの言語の利用者が F1・ヘルプで英語版に飛ばされていた
    private static readonly string[] manualReadyCultures = { "en", "ja", "de", "fr", "es", "it", "pt", "ru", "zh-Hans", "zh-Hant", "ko" };

    // 260625Cl 追加: 現在の UI 言語に対応する、PDIndexer マニュアルが実在する言語コード (未整備言語は "en")。
    //   共有 SupportedCultures.HelpCulture は各言語コードを返すが、PDIndexer のマニュアルはまだ en/ja のみのため gating する。
    //   (261124Cl 注: 11 言語のマニュアルが揃ったので、下の一覧は全言語。今後言語を足すときもここで gating する)
    private static string HelpCulture()
    {
        var help = Crystallography.SupportedCultures.Current.HelpCulture;
        return Array.IndexOf(manualReadyCultures, help) >= 0 ? help : "en";
    }

    private void helpwebToolStripMenuItem_Click(object sender, EventArgs e)
    {
        // 260625Cl 変更: 同梱 PDF を FormPDF で開く方式を廃止し、オンラインマニュアル (GitHub Pages) を既定ブラウザで開く。
        //   旧 doc\PDIndexerManual(ja).pdf は docs\ (MkDocs) のオンラインマニュアルへ移行済みのため。F1 ヘルプ (FormBase.HelpUrlResolver) と
        //   同じ URL 規則・同じ起動方法 (Process.Start + UseShellExecute) に揃える。ページ指定なしの規則は FormMain ctor の HelpUrlResolver と同一。
        //   旧:
        //     var fn = "\\doc\\PDIndexerManual(" + (HelpCulture() == "ja" ? "ja" : "en") + ").pdf";
        //     var appPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        //     var f = new FormPDF(appPath + fn) { Text = "PDIndexer manual" };
        //     f.Show();
        try
        {
            // 260625Cl: en はルート、ja は /ja/、将来言語は /<lang>/ (static-i18n と F1 解決ロジック HelpUrlResolver に合わせる)。
            var lang = HelpCulture();
            var prefix = lang == "en" ? "" : lang + "/";
            var url = $"https://seto77.github.io/PDIndexer/{prefix}";
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch { }
    }


    private void toolStripMenuItemImport_Click(object sender, EventArgs e)
    {
        //var dlg = new OpenFileDialog { Filter = "cif, amc file | *.amc;*.cif" }; // (260624Ch) 旧: Dialog が未破棄
        using var dlg = new OpenFileDialog { Filter = "cif, amc file | *.amc;*.cif" }; // (260624Ch)
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            // var c = ConvertCrystalData.ConvertToCrystal(dlg.FileName); // 261231Cl 変更前: 読めないときも、読まなかった原子などがあるときも、何も知らせなかった
            var c = CrystalControl.ReadCrystalFile(dlg.FileName, showError: true); // 261231Cl 変更 (作者の決定): 読めなかった理由と、読めたときの注意を出す
            if (c != null)
                formCrystal.AddCrystal(c);
        }
    }





    private void hintToolStripMenuItem_Click(object sender, EventArgs e)
    {
        initialDialog.DialogMode = Crystallography.Controls.CommonDialog.DialogModeEnum.Hint;
        initialDialog.Visible = true;
    }

    public void toolStripMenuItemSaveMetafile_Click(object sender, EventArgs e)
    {
        //var dlg = new SaveFileDialog { Filter = "*.emf|*.emf" }; // (260624Ch) 旧: Dialog が未破棄
        using var dlg = new SaveFileDialog { Filter = "*.emf|*.emf" }; // (260624Ch)
        if (dlg.ShowDialog() == DialogResult.OK)
            saveMetafile(dlg.FileName);
    }
    public void saveMetafile(string filename)
    {
        try
        {
            using var grfx = CreateGraphics();
            var ipHdc = grfx.GetHdc();
            using var ms = new MemoryStream();
            using var mf = new Metafile(ms, ipHdc, EmfType.EmfPlusDual);
            grfx.ReleaseHdc(ipHdc);
            grfx.Dispose();
            DrawMetafile(mf);

            if (!filename.ToLower().EndsWith(".emf"))
                filename += ".emf";

            using (var fsm = new FileStream(filename, FileMode.Create, FileAccess.Write))
            {
                fsm.Write(ms.GetBuffer(), 0, (int)ms.Length);
                fsm.Close();
            }

            mf.Dispose();
        }
        catch { }
    }



    #endregion

    #region プロファイルをメタファイルで出力
    private void copyAsMetafileToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var grfx = CreateGraphics();
        var ipHdc = grfx.GetHdc();
        using var ms = new MemoryStream();
        using var mf = new Metafile(ms, ipHdc, EmfType.EmfPlusDual);
        grfx.ReleaseHdc(ipHdc);
        grfx.Dispose();
        DrawMetafile(mf);
        //ClipboardMetafileHelper.PutEnhMetafileOnClipboard(this.Handle, mf);
        Crystallography.ClipboardMetafileHelper.PutEnhMetafileOnClipboard(this.Handle, mf); // 261111Cl 変更: 入れ子の古い複製 → 共有ライブラリ版 (同じシグネチャ)
    }

    /* http://classicalprogrammer.wikidot.com/copy-gdi-drawing-to-clipboard */
    // 261111Cl 変更: 共有ライブラリの Crystallography.ClipboardMetafileHelper の古い複製 (失敗時にハンドルとクリップボードを解放しない) だったのでコメントアウトし、共有版を使う
    //public class ClipboardMetafileHelper
    //{
    //    [DllImport("user32.dll")]
    //    static extern bool OpenClipboard(IntPtr hWndNewOwner);
    //    [DllImport("user32.dll")]
    //    static extern bool EmptyClipboard();
    //    [DllImport("user32.dll")]
    //    static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);
    //    [DllImport("user32.dll")]
    //    static extern bool CloseClipboard();
    //    [DllImport("gdi32.dll")]
    //    static extern IntPtr CopyEnhMetaFile(IntPtr hemfSrc, IntPtr hNULL);
    //    [DllImport("gdi32.dll")]
    //    static extern bool DeleteEnhMetaFile(IntPtr hemf);
    //
    //    // Metafile mf is set to an invalid state inside this function
    //    static public bool PutEnhMetafileOnClipboard(IntPtr hWnd, Metafile mf)
    //    {
    //        bool bResult = false;
    //        IntPtr hEMF, hEMF2;
    //        hEMF = mf.GetHenhmetafile(); // invalidates mf
    //        if (!hEMF.Equals(IntPtr.Zero))
    //        {
    //            hEMF2 = CopyEnhMetaFile(hEMF, new IntPtr(0));
    //            if (!hEMF2.Equals(IntPtr.Zero) && OpenClipboard(hWnd) && EmptyClipboard())
    //            {
    //                IntPtr hRes = SetClipboardData(14 /*CF_ENHMETAFILE*/, hEMF2);
    //                bResult = hRes.Equals(hEMF2);
    //                CloseClipboard();
    //            }
    //            DeleteEnhMetaFile(hEMF);
    //        }
    //        return bResult;
    //    }
    //}
    #endregion

    #region export関連
    private void toolStripMenuItemExportCSVFile_Click(object sender, EventArgs e)
    {
        if (dataSet.DataTableProfile.Items.Count is 0) return; //260317Cl == 0 → is 0

        var s = ((ToolStripMenuItem)sender).Name.Contains("CSV") ? "," : "\t";
        //var dlg = new SaveFileDialog { Filter = s == "," ? "*.csv|*.csv" : "*.tsv|*.tsv" }; // (260624Ch) 旧: Dialog が未破棄
        using var dlg = new SaveFileDialog { Filter = s == "," ? "*.csv|*.csv" : "*.tsv|*.tsv" }; // (260624Ch)
        // 261201Cl 追加: 対数表示のときは、リニアの強度 (既定) と、表示している log10 の値のどちらを書くかを、ファイルの種類で選べるようにする (以前は断りなく log10 の値を書いていた)
        if (IsLogIntensity)
            dlg.Filter = Crystallography.Localization.Loc(en: "Intensity (linear)", ja: "強度 (リニア)",
                de: "Intensität (linear)", fr: "Intensité (linéaire)", es: "Intensidad (lineal)",
                pt: "Intensidade (linear)", it: "Intensità (lineare)", ru: "Интенсивность (линейная)",
                zhHans: "强度 (线性)", zhHant: "強度 (線性)", ko: "강도 (선형)") + " " + dlg.Filter + "|" + Crystallography.Localization.Loc(en: "Displayed values (log10)", ja: "表示している値 (log10)",
                    de: "Angezeigte Werte (log10)", fr: "Valeurs affichées (log10)", es: "Valores mostrados (log10)",
                    pt: "Valores exibidos (log10)", it: "Valori visualizzati (log10)", ru: "Отображаемые значения (log10)",
                    zhHans: "显示的值 (log10)", zhHant: "顯示的值 (log10)", ko: "표시된 값 (log10)") + " " + dlg.Filter;

        if (dlg.ShowDialog() == DialogResult.OK)
        {
            var merge = true;
            var result = MessageBox.Show(PdiText.MergeProfiles, PdiText.TitleExportOption, MessageBoxButtons.YesNoCancel); //260625Cl 多言語化
            if (result == DialogResult.No)
                merge = false;
            else if (result == DialogResult.Cancel)
                return;

            ExportProfiles(dlg.FileName, s, merge, IsLogIntensity && dlg.FilterIndex == 2); // 261201Cl 変更: 書き出しの本体を分けた
        }
    }

    /// <summary>261201Cl 追加 (toolStripMenuItemExportCSVFile_Click から分けた): チェックされたプロファイルを CSV (s = ",")・TSV (s = タブ) に書き出す。
    /// 対数表示のときは、displayed なら表示している log10 の値、そうでなければリニアの強度を書く</summary>
    internal void ExportProfiles(string fileName, string s, bool merge, bool displayed)
    {
        {
            var dp = dataSet.DataTableProfile.CheckedItems;
            if (dp.Count is 0) return; // 261124Cl 追加: チェックされたプロファイルが無いと下の dp.Max が例外
            if (!displayed) // リニア表示のときも同じ検査を通す (参照の循環・一覧に無い参照)
            {
                if (!LinearProfiles.TryCreate(dataSet.DataTableProfile.Items, dp, HorizontalAxisProperty, out var linear, out var reason))
                {
                    MessageBox.Show(this, reason, PdiText.TitleExportOption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                dp = [.. dp.Select(d => linear[d])];
            }

            if (merge)//ひとつのファイルにマージする場合
                using (var writer = new StreamWriter(fileName))
                {
                    //dp.ForEach(d => writer.Write($"{d.Name}{s}{s}{s}")); //一行目 // 261124Cl 変更前: 名前をそのまま書いていた (名前に ',' があると列がずれた)
                    // 261124Cl 変更: CSV では試料名を二重引用符で囲み、中の " を "" にする (共有の XYFile.ReadCSVFile が対応済み、ReciPro チャットとの取り決め)
                    //dp.ForEach(d => writer.Write($"{(s == "," ? "\"" + d.Name.Replace("\"", "\"\"") + "\"" : d.Name)}{s}{s}{s}")); //一行目 // 261124Cl 変更前 (2 つ前の版)
                    // 261124Cl 変更 (作者の決定 2026-11-24): 名前の中の改行は空白に置き換える (見出しを 1 行に保ち、どの読込側でも読めるようにする)
                    //dp.ForEach(d =>
                    //{
                    //    var name = d.Name.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
                    //    writer.Write($"{(s == "," ? "\"" + name.Replace("\"", "\"\"") + "\"" : name)}{s}{s}{s}");
                    //}); //一行目 // 261125Cl 変更前
                    // 261125Cl 変更: 改行は ReplaceLineEndings でまとめて空白に (U+0085・U+2028 なども)。TSV では名前の中のタブも空白にする (列がずれないように)
                    dp.ForEach(d =>
                    {
                        var name = d.Name.ReplaceLineEndings(" "); // 261125Cl
                        writer.Write($"{(s == "," ? "\"" + name.Replace("\"", "\"\"") + "\"" : name.Replace('\t', ' '))}{s}{s}{s}"); // 261125Cl
                    }); //一行目
                    writer.Write("\r\n");
                    dp.ForEach(d => writer.Write($"X{s}Y{s}{s}"));//二行目
                    writer.Write("\r\n");

                    for (int j = 0, max = dp.Max(d => d.Profile.Pt.Count); j < max; j++)//三行目以降
                    {
                        for (int i = 0; i < dp.Count; i++)
                            //writer.Write(j < dp[i].Profile.Pt.Count ?
                            //     $"{dp[i].Profile.Pt[j].X}{s}{dp[i].Profile.Pt[j].Y}{s}{s}" :
                            //     $"{s}{s}{s}"); // 261124Cl 変更前: 現在のカルチャで書いていた (小数点が ',' の環境で CSV の列が壊れる)
                            writer.Write(j < dp[i].Profile.Pt.Count ?
                                 string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{dp[i].Profile.Pt[j].X}{s}{dp[i].Profile.Pt[j].Y}{s}{s}") :
                                 $"{s}{s}{s}"); // 261124Cl 変更: 数値は不変カルチャ
                        writer.Write("\r\n");
                    }
                }
            else//個別のファイルに分ける場合
            {
                var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // 261201Cl 追加: 同じ名前 (置き換えた後に同じになるものを含む) のプロファイルどうしで上書きしない
                var invalidChars = Path.GetInvalidFileNameChars(); // 261125Cl 追加: ファイル名に使えない文字 (1 文字ごとに配列を作らないよう、ループの外で 1 回だけ取る)
                // 261201Cl 変更: 先に全部のファイル名を決め、既にあるものがあれば 1 回だけ確かめる (保存のダイアログが確かめるのは選んだ名前だけで、実際の名前のファイルは断りなく上書きしていた)
                var files = new List<string>();
                dp.ForEach(d =>
                {
                    //var filename = $"{dlg.FileName[0..^4]} + {d.Name}{(s == "," ? ".csv" : ".tsv")}"; // 261125Cl 変更前: 名前に改行やファイル名に使えない文字があると StreamWriter が例外
                    var safeName = string.Concat(d.Name.ReplaceLineEndings(" ").Select(c => Array.IndexOf(invalidChars, c) >= 0 ? '_' : c)); // 261125Cl 追加
                    //var filename = $"{dlg.FileName[0..^4]} + {safeName}{(s == "," ? ".csv" : ".tsv")}"; // 261125Cl 変更 // 261201Cl 変更前
                    var uniqueName = safeName; // 261201Cl 変更: 2 つ目からは " (2)" などを付ける
                    for (int n = 2; !usedNames.Add(uniqueName); n++)
                        uniqueName = $"{safeName} ({n})";
                    files.Add($"{fileName[0..^4]} + {uniqueName}{(s == "," ? ".csv" : ".tsv")}"); // 261201Cl 変更
                });
                var existing = files.Where(File.Exists).ToArray();
                if (existing.Length > 0 && MessageBox.Show(this, Crystallography.Localization.Loc(
                        en: $"{existing.Length} files already exist and will be overwritten. Continue?\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}",
                        ja: $"次の {existing.Length} 個のファイルが既にあります。上書きしますか？\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}",
                    de: $"{existing.Length} Dateien sind bereits vorhanden und werden überschrieben. Fortfahren?\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}", fr: $"{existing.Length} fichiers existent déjà et seront écrasés. Continuer ?\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}", es: $"{existing.Length} archivos ya existen y se sobrescribirán. ¿Continuar?\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}",
                    pt: $"{existing.Length} arquivos já existem e serão substituídos. Continuar?\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}", it: $"{existing.Length} file esistono già e verranno sovrascritti. Continuare?\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}", ru: $"Файлов, которые уже существуют и будут перезаписаны: {existing.Length}. Продолжить?\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}",
                    zhHans: $"已有 {existing.Length} 个文件将被覆盖。是否继续？\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}", zhHant: $"已有 {existing.Length} 個檔案將被覆寫。是否繼續？\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}", ko: $"이미 있는 파일 {existing.Length}개를 덮어씁니다. 계속하시겠습니까?\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}"),
                        PdiText.TitleExportOption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
                for (int k = 0; k < dp.Count; k++)
                {
                    var (d, filename) = (dp[k], files[k]);
                    using var writer = new StreamWriter(filename);
                    writer.WriteLine($"X{s}Y");//一行目
                    for (int i = 0; i < d.Profile.Pt.Count; i++)
                        //writer.WriteLine($"{d.Profile.Pt[i].X}{s}{d.Profile.Pt[i].Y}"); // 261124Cl 変更前: 現在のカルチャで書いていた
                        writer.WriteLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{d.Profile.Pt[i].X}{s}{d.Profile.Pt[i].Y}")); // 261124Cl 変更
                }
            }
        }
    }

    //プロファイルをGSASフォーマットとしてエクスポート
    private void exportGSASFormatToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (bindingSourceProfile.Position < 0) return;

        //var dlg = new SaveFileDialog { Filter = "*.gsa|*.gsa" }; // (260624Ch) 旧: Dialog が未破棄
        using var dlg = new SaveFileDialog { Filter = "*.gsa|*.gsa" }; // (260624Ch)
        var dp = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1]; ;
        dlg.FileName = Path.GetFileNameWithoutExtension(dp.Name);
        if (dlg.ShowDialog() == DialogResult.OK)
            ExportGsas(dp, dlg.FileName); // 261201Cl 変更: 書き出しの本体を分けた
    }

    /// <summary>261201Cl 追加 (exportGSASFormatToolStripMenuItem_Click から分けた): プロファイルを GSAS 形式 (FXYE) で書き出す</summary>
    internal void ExportGsas(DiffractionProfile2 dp, string fileName)
    {
        {
            if (!IsLogIntensity && dp.Profile.Pt.Count < 2) return; // 261124Cl 追加: 下で Pt[1] を使う (1 点以下だと例外) // 261201Cl: 対数表示のときは、リニアに戻してから調べる
            //double div = AxisMode == HorizontalAxis.NeutronTOF ? 1 : 100; // 261124Cl 変更前: 表示単位に関係なく 100 倍していた (3000 センチ度の表示なら 300000、ラジアンや d 表示でも 100 倍)
            // 261124Cl 変更: 定波長の FXYE は 2θ をセンチ度で書く。表示中の 2θ の単位からセンチ度へ換算する。2θ・TOF 以外の横軸では書き出さない
            double div;
            if (AxisMode == HorizontalAxis.NeutronTOF)
                //div = 1; // 261201Cl 変更前: ns で表示していると、1000 倍の値を書いていた
                div = AxisProperty.TofTimeUnit == TimeUnitEnum.NanoSecond ? 1E-3 : 1; // 261201Cl 変更: TOF は µs で書く
            else if (AxisMode == HorizontalAxis.Angle)
                div = AxisProperty.TwoThetaUnit switch
                {
                    AngleUnitEnum.Degree => 100,
                    AngleUnitEnum.CentiDegree => 1,
                    AngleUnitEnum.Radian => 180 / Math.PI * 100,
                    AngleUnitEnum.MilliRadian => 180 / Math.PI / 10,
                    _ => double.NaN
                };
            else
                div = double.NaN;
            if (dp.Mode == DiffractionProfileMode.Radial) // 261202Cl 追加: Radial の X は方位角 χ なので、2θ・TOF として書き出さない
            {
                MessageBox.Show(PdiText.RadialNotUsable);
                return;
            }
            if (double.IsNaN(div))
            {
                MessageBox.Show(Crystallography.Localization.Loc(
                    en: "GSAS export requires the horizontal axis to be 2θ or neutron TOF.",
                    ja: "GSAS 形式で書き出すには、横軸を 2θ か中性子 TOF にしてください。",
                    de: "Für den GSAS-Export muss die horizontale Achse 2θ oder Neutronen-TOF sein.", fr: "L'export GSAS nécessite un axe horizontal en 2θ ou en TOF de neutrons.", es: "Para exportar en GSAS, el eje horizontal debe ser 2θ o TOF de neutrones.",
                    pt: "Para exportar em GSAS, o eixo horizontal deve ser 2θ ou TOF de nêutrons.", it: "Per l'esportazione GSAS l'asse orizzontale deve essere 2θ o TOF di neutroni.", ru: "Для экспорта в GSAS горизонтальная ось должна быть 2θ или TOF нейтронов.",
                    zhHans: "导出 GSAS 格式时，横轴必须是 2θ 或中子 TOF。", zhHant: "匯出 GSAS 格式時，水平軸必須是 2θ 或中子 TOF。", ko: "GSAS 형식으로 내보내려면 가로축이 2θ 또는 중성자 TOF여야 합니다."));
                return;
            }
            // 261201Cl 追加: 対数表示でも、リニアの強度を書き出す (以前は log10 の値を強度として書いていた)
            {
                if (!LinearProfiles.TryCreate(dataSet.DataTableProfile.Items, [dp], HorizontalAxisProperty, out var linear, out var reason))
                {
                    MessageBox.Show(this, reason, PdiText.TitleExportOption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                dp = linear[dp];
                if (dp.Profile.Pt.Count < 2) return;
            }
            // 261201Cl 追加: 測った誤差が無く、強度が負 (背景を引いた後など) の行は、誤差を √I で補えない。書き出す前に知らせる (以前は誤差の欄に NaN を書いていた)
            bool measured(int i) => dp.Profile.Err != null && dp.Profile.Err.Count == dp.Profile.Pt.Count && double.IsFinite(dp.Profile.Err[i].Y) && dp.Profile.Err[i].Y >= 0;
            var negative = Enumerable.Range(0, dp.Profile.Pt.Count).Where(i => !measured(i) && !(dp.Profile.Pt[i].Y >= 0)).ToArray();
            if (negative.Length > 0)
            {
                MessageBox.Show(this, Crystallography.Localization.Loc(
                    en: $"GSAS file was not written: {negative.Length} points have a negative intensity without a measured error (first: X = {dp.Profile.Pt[negative[0]].X:g6}).",
                    ja: $"GSAS 形式で書き出せません: 測った誤差が無く、強度が負の点が {negative.Length} 個あります (最初は X = {dp.Profile.Pt[negative[0]].X:g6})。",
                    de: $"GSAS-Datei wurde nicht geschrieben: {negative.Length} Punkte haben eine negative Intensität ohne gemessenen Fehler (erster: X = {dp.Profile.Pt[negative[0]].X:g6}).", fr: $"Le fichier GSAS n'a pas été écrit : {negative.Length} points ont une intensité négative sans erreur mesurée (premier : X = {dp.Profile.Pt[negative[0]].X:g6}).", es: $"No se escribió el archivo GSAS: {negative.Length} puntos tienen intensidad negativa sin error medido (primero: X = {dp.Profile.Pt[negative[0]].X:g6}).",
                    pt: $"O arquivo GSAS não foi gravado: {negative.Length} pontos têm intensidade negativa sem erro medido (primeiro: X = {dp.Profile.Pt[negative[0]].X:g6}).", it: $"Il file GSAS non è stato scritto: {negative.Length} punti hanno intensità negativa senza errore misurato (primo: X = {dp.Profile.Pt[negative[0]].X:g6}).", ru: $"Файл GSAS не записан: точек с отрицательной интенсивностью без измеренной погрешности: {negative.Length} (первая: X = {dp.Profile.Pt[negative[0]].X:g6}).",
                    zhHans: $"未写入 GSAS 文件: 有 {negative.Length} 个点强度为负且没有测量误差 (第一个: X = {dp.Profile.Pt[negative[0]].X:g6})。", zhHant: $"未寫入 GSAS 檔案: 有 {negative.Length} 個點強度為負且沒有量測誤差 (第一個: X = {dp.Profile.Pt[negative[0]].X:g6})。", ko: $"GSAS 파일을 쓰지 않았습니다: 측정 오차가 없고 강도가 음수인 점이 {negative.Length}개 있습니다 (첫 번째: X = {dp.Profile.Pt[negative[0]].X:g6})."),
                    PdiText.TitleExportOption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using var writer = new StreamWriter(fileName);

            //一行目
            writer.WriteLine(dp.Name);

            //二行目
            var ptCount = dp.Profile.Pt.Count;
            var startAngle = dp.Profile.Pt[0].X * div;
            var stepAngle = (dp.Profile.Pt[1].X - dp.Profile.Pt[0].X) * div;
            //writer.WriteLine($"BANK 1 {ptCount} {ptCount} CONST {startAngle:f2} {stepAngle:f2} 0 0 FXYE"); //260317Cl 文字列連結 → 文字列補間 // 261124Cl 変更前: 現在のカルチャで書いていた (小数点が ',' の環境で壊れる)
            writer.WriteLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"BANK 1 {ptCount} {ptCount} CONST {startAngle:f2} {stepAngle:f2} 0 0 FXYE")); // 261124Cl 変更

            // 261124Cl 変更前: 1 点でも σ が NaN なら、全点の σ を √I で置き換えていた
            ////errが有効なデータかどうかを判定
            //bool validErr = true;
            //if (dp.Profile.Err != null && dp.Profile.Err.Count == dp.Profile.Pt.Count)
            //{
            //    for (int i = 0; i < ptCount; i++)
            //        if (dp.Profile.Err[i].IsNaN)
            //            validErr = false;
            //}
            //else
            //    validErr = false;
            // 261124Cl 変更 (作者の決定 2026-11-24、共有の Profile.ToGSAS と同じ規則): 測った σ は残し、σ が無い・NaN の行だけ √I で補う
            bool hasErr = dp.Profile.Err != null && dp.Profile.Err.Count == dp.Profile.Pt.Count;

            // 261124Cl 変更前: g12 の文字列を先頭 11 文字で切っていたため、指数表記 (例 1.23456789123e-05 → 1.234567891) で桁が変わり、
            //   末尾が '.' になった列には Y の値を入れていた。また現在のカルチャで書いていた
            //for (int i = 0; i < ptCount; i++)
            //{
            //    var value = new string[3];
            //    value[0] = (dp.Profile.Pt[i].X * div).ToString("g12");
            //    value[1] = dp.Profile.Pt[i].Y.ToString("g12");
            //    if (validErr)
            //        value[2] = dp.Profile.Err[i].Y.ToString("g12");
            //    else
            //        value[2] = Math.Sqrt(dp.Profile.Pt[i].Y).ToString("g12");
            //    var y = dp.Profile.Pt[i].Y.ToString("g7");
            //    for (int j = 0; j < value.Length; j++)
            //    {
            //        if (value[j].Length > 11)
            //            value[j] = value[j][..11];
            //        if (value[j].EndsWith("."))
            //            value[j] = string.Concat(" ", y.AsSpan(0, 10));
            //        value[j] = value[j].PadLeft(11); //260712Cl while 前置 → PadLeft
            //    }
            //    writer.WriteLine($" {value[0]} {value[1]} {value[2]}");
            //}
            // 261124Cl 追加: 11 文字に収まるまで有効桁を下げ (指数と符号は保つ)、不変カルチャで書く。旧来 11 文字に収まっていた値はそのまま収まるよう 15 桁から試す
            static string field(double v)
            {
                for (int digits = 15; digits > 1; digits--)
                {
                    var s = v.ToString("G" + digits, System.Globalization.CultureInfo.InvariantCulture);
                    if (s.Length <= 11) return s.PadLeft(11);
                }
                return v.ToString("0E+0", System.Globalization.CultureInfo.InvariantCulture).PadLeft(11);
            }
            var time = dp.IsCPS && dp.ExposureTime > 0 ? dp.ExposureTime : 1; // 261201Cl 追加: 1 ステップの露出時間 (CPS で表示しているときだけ使う。共有の変換と同じ条件)
            for (int i = 0; i < ptCount; i++)
            {
                //var err = validErr ? dp.Profile.Err[i].Y : Math.Sqrt(dp.Profile.Pt[i].Y); // 261124Cl 変更前
                //var err = hasErr && double.IsFinite(dp.Profile.Err[i].Y) ? dp.Profile.Err[i].Y : Math.Sqrt(dp.Profile.Pt[i].Y); // 261124Cl 変更 // 261201Cl 変更前
                //var err = hasErr && measured(i) ? dp.Profile.Err[i].Y : Math.Sqrt(dp.Profile.Pt[i].Y); // 261201Cl 変更前: CPS のときも √I (計数の誤差の式) で補っていた。負の誤差は、測った値とみなさない
                var err = hasErr && measured(i) ? dp.Profile.Err[i].Y : Math.Sqrt(dp.Profile.Pt[i].Y / time); // 261201Cl 変更 (作者の決定): CPS の強度 I = N/T の誤差は √N/T = √(I/T)
                writer.WriteLine($" {field(dp.Profile.Pt[i].X * div)} {field(dp.Profile.Pt[i].Y)} {field(err)}");
            }
            writer.Close();
        }
    }
    #endregion

    /// <summary>
    /// 261124Cl 追加 (共有側 C-15 に対応するアプリ側): Kα₂ の除去を指定したのに、今の横軸では除去できなかった (共有の
    /// DiffractionProfile2.Kalpha2RemovalSkipped が true の) プロファイルがあれば、ステータスバーに知らせる。
    /// 除去できるのは、横軸が測定波長の 2θ (度)・同心積分・線形強度のときだけ
    /// </summary>
    public void ReportKalpha2RemovalSkipped()
    {
        var skipped = dataSet.DataTableProfile.Items.Where(d => d.Kalpha2RemovalSkipped).Select(d => d.Name).ToList();
        if (skipped.Count == 0) return;
        toolStripStatusLabelCalcTime.Text = Crystallography.Localization.Loc(
            en: $"Kα2 was not removed on this axis (only on 2θ in degrees at the measured wavelength, linear intensity): {string.Join(", ", skipped)}",
            ja: $"この横軸では Kα2 を除去できません (測定波長の 2θ (度)・線形強度のときだけ除去します): {string.Join(", ", skipped)}",
            de: $"Kα2 wurde auf dieser Achse nicht entfernt (nur bei 2θ in Grad, gemessener Wellenlänge und linearer Intensität): {string.Join(", ", skipped)}", fr: $"Kα2 n'a pas été retiré sur cet axe (uniquement en 2θ en degrés, à la longueur d'onde mesurée, intensité linéaire) : {string.Join(", ", skipped)}", es: $"No se eliminó Kα2 en este eje (solo en 2θ en grados, con la longitud de onda medida e intensidad lineal): {string.Join(", ", skipped)}",
            pt: $"Kα2 não foi removido neste eixo (somente em 2θ em graus, no comprimento de onda medido e com intensidade linear): {string.Join(", ", skipped)}", it: $"Kα2 non è stato rimosso su questo asse (solo in 2θ in gradi, alla lunghezza d'onda misurata e con intensità lineare): {string.Join(", ", skipped)}", ru: $"Kα2 не удалён на этой оси (только для 2θ в градусах, на измеренной длине волны, с линейной интенсивностью): {string.Join(", ", skipped)}",
            zhHans: $"在此横轴下无法去除 Kα2 (仅限测量波长的 2θ (度) 和线性强度): {string.Join(", ", skipped)}", zhHant: $"在此水平軸下無法去除 Kα2 (僅限量測波長的 2θ (度) 與線性強度): {string.Join(", ", skipped)}", ko: $"이 가로축에서는 Kα2를 제거할 수 없습니다 (측정 파장의 2θ(도)·선형 강도일 때만): {string.Join(", ", skipped)}");
    }

    #region Horizontal Axis タブ
    bool skipAxisPropertyChangedEvent { get; set; } = false;
    /// <summary>
    /// 軸モードが変更されたときに呼び出される
    /// </summary>
    /// <summary>261201Cl 追加: 中性子のエネルギー軸か (共有の換算が誤っているので使わせない。共有の AxisMode は、中性子でも EnergyElectron を返す)</summary>
    internal static bool IsNeutronEnergy(HorizontalAxisProperty p)
        => p.AxisMode == HorizontalAxis.EnergyNeutron || p.WaveSource == WaveSource.Neutron && p.AxisMode is HorizontalAxis.EnergyElectron or HorizontalAxis.EnergyXray;

    private static string NeutronEnergyText => Crystallography.Localization.Loc(
        en: "The energy axis for neutrons is not available now, because the conversion is not correct. Please use TOF or d.",
        ja: "中性子のエネルギー軸は、換算が正しくないため、いまは使えません。TOF か d を使ってください。",
        de: "Die Energieachse für Neutronen ist derzeit nicht verfügbar, da die Umrechnung nicht korrekt ist. Bitte TOF oder d verwenden.", fr: "L'axe en énergie pour les neutrons n'est pas disponible actuellement, car la conversion est incorrecte. Veuillez utiliser TOF ou d.", es: "El eje de energía para neutrones no está disponible por ahora, porque la conversión no es correcta. Use TOF o d.",
        pt: "O eixo de energia para nêutrons não está disponível no momento, pois a conversão não está correta. Use TOF ou d.", it: "L'asse dell'energia per i neutroni non è al momento disponibile, perché la conversione non è corretta. Usare TOF o d.", ru: "Ось энергии для нейтронов сейчас недоступна, так как пересчёт неверен. Используйте TOF или d.",
        zhHans: "由于换算不正确，中子的能量轴目前不可用。请使用 TOF 或 d。", zhHant: "由於換算不正確，中子的能量軸目前無法使用。請使用 TOF 或 d。", ko: "환산이 올바르지 않아 중성자의 에너지 축은 현재 사용할 수 없습니다. TOF 또는 d를 사용하십시오.");
    internal void WarnNeutronEnergy() => MessageBox.Show(this, NeutronEnergyText, "PDIndexer", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    #region 261202Cl 変更前: 補正がオンの間は、横軸を度に保っていた
    ///// <summary>261201Cl 追加: 2θ の補正のある測定があるときは、横軸の 2θ を度にする (補正の式は度のもの)</summary>
    //internal void KeepDegreesFor(IEnumerable<DiffractionProfile2> profiles)
    //{
    //    if (AxisMode != HorizontalAxis.Angle || horizontalAxisUserControl.TwoThetaUnit == AngleUnitEnum.Degree || !profiles.Any(HasTwoThetaOffset)) return;
    //    horizontalAxisUserControl.TwoThetaUnit = AngleUnitEnum.Degree;
    //    WarnRead(Crystallography.Localization.Loc(
    //        en: "The axis was set to degrees, because a profile has a 2θ calibration (which is defined in degrees).",
    //        ja: "2θ の補正 (度で決められています) のある測定があるので、横軸を度にしました。",
    //        de: "Die Achse wurde auf Grad gestellt, weil ein Profil einen 2θ-Offset hat (in Grad definiert).", fr: "L'axe a été mis en degrés, car un profil possède un offset 2θ (défini en degrés).", es: "El eje se puso en grados, porque un perfil tiene un desfase de 2θ (definido en grados).",
    //        pt: "O eixo foi colocado em graus, porque um perfil tem um offset de 2θ (definido em graus).", it: "L'asse è stato impostato in gradi, perché un profilo ha un offset 2θ (definito in gradi).", ru: "Ось переведена в градусы, так как у профиля есть 2θ-смещение (заданное в градусах).",
    //        zhHans: "由于有谱图带有 2θ 偏移 (以度定义)，横轴已设为度。", zhHant: "由於有譜圖帶有 2θ 偏移 (以度定義)，水平軸已設為度。", ko: "2θ 오프셋(도 단위로 정의)이 있는 프로파일이 있어 가로축을 도로 바꾸었습니다."));
    //}
    //
    //private static bool HasTwoThetaOffset(DiffractionProfile2 d) => d.DoesTwoThetaOffset && (d.TwoThetaOffsetCoeff0 != 0 || d.TwoThetaOffsetCoeff1 != 0 || d.TwoThetaOffsetCoeff2 != 0);
    #endregion

    private bool axisStale; // 261201Cl 追加: 横軸の変更のイベントを止めている間に横軸が替わり、一覧のものを換算し直していないとき true
    private bool followingAxis; // 261201Cl 追加: 横軸を、加えるプロファイルに合わせている途中か

    /// <summary>261201Cl 追加: 選ばれた横軸が使えないものなら、知らせて、使える横軸に替える</summary>
    private void RejectInvalidAxis()
    {
        var p = HorizontalAxisProperty;
        var neutron = IsNeutronEnergy(p);
        #region 261202Cl 変更前: 2θ の補正のある測定があるときは、度のほかの単位も断っていた
        //// 2θ の補正の式は度のもので、共有の変換は単位によらず同じ式を使う
        //var offset = p.AxisMode == HorizontalAxis.Angle && p.TwoThetaUnit != AngleUnitEnum.Degree
        //    ? dataSet.DataTableProfile.Items.FirstOrDefault(HasTwoThetaOffset) : null;
        //if (!neutron && offset == null) return;
        //// 1 回の操作で線源・単位などのイベントが続けて来るので、知らせるのは 1 回だけ
        //var repeated = rejectedAt.IsRunning && rejectedAt.ElapsedMilliseconds < 500;
        //if (!repeated && neutron) WarnNeutronEnergy();
        //else if (!repeated)
        //    MessageBox.Show(this, Crystallography.Localization.Loc(
        //        en: $"The 2θ calibration of {offset.Name} is defined in degrees. Please keep the axis in degrees, or turn off the calibration.",
        //        ja: $"{offset.Name} の 2θ の補正は、度で決められています。横軸を度のままにするか、補正をオフにしてください。",
        //        de: $"Der 2θ-Offset von {offset.Name} ist in Grad definiert. Bitte die Achse in Grad belassen oder den Offset ausschalten.", fr: $"L'offset 2θ de {offset.Name} est défini en degrés. Veuillez garder l'axe en degrés ou désactiver l'offset.", es: $"El desfase de 2θ de {offset.Name} está definido en grados. Mantenga el eje en grados o desactive el desfase.",
        //        pt: $"O offset de 2θ de {offset.Name} é definido em graus. Mantenha o eixo em graus ou desative o offset.", it: $"L'offset 2θ di {offset.Name} è definito in gradi. Mantenere l'asse in gradi o disattivare l'offset.", ru: $"2θ-смещение профиля {offset.Name} задано в градусах. Оставьте ось в градусах или отключите смещение.",
        //        zhHans: $"{offset.Name} 的 2θ 偏移以度定义。请将横轴保持为度，或关闭该偏移。", zhHant: $"{offset.Name} 的 2θ 偏移以度定義。請將水平軸保持為度，或關閉該偏移。", ko: $"{offset.Name}의 2θ 오프셋은 도 단위로 정의되어 있습니다. 가로축을 도로 두거나 오프셋을 끄십시오."), "PDIndexer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        #endregion
        if (!neutron) return; // 261202Cl 変更
        // 1 回の操作で線源・単位などのイベントが続けて来るので、知らせるのは 1 回だけ
        if (!(rejectedAt.IsRunning && rejectedAt.ElapsedMilliseconds < 500)) WarnNeutronEnergy();
        rejectedAt.Restart();
        skipAxisPropertyChangedEvent = true;
        try
        {
            horizontalAxisUserControl.AxisMode = HorizontalAxis.d; // 線源は選ばれた中性子のまま、横軸だけを d にする
            //else // 261202Cl 変更前
            //    horizontalAxisUserControl.TwoThetaUnit = AngleUnitEnum.Degree;
        }
        finally { skipAxisPropertyChangedEvent = false; }
    }
    private readonly Stopwatch rejectedAt = new();

    public void horizontalAxisUserControl_AxisPropertyChanged()
    {
        if (!skipAxisPropertyChangedEvent && !followingAxis && formProfile != null)
            RejectInvalidAxis(); // 261201Cl 追加: 使えない横軸のときは、使える横軸に替えてから続ける
        // 260712Cl 記法近代化: if/else チェーン → switch 式 + 文字列補間 (該当なしは Text 不変)
        labelX.Text = ShowsAzimuth ? "χ (°): " : AxisMode switch // 261202Cl 変更: 選んでいるプロファイルが Radial (横軸が方位角 χ) のときは χ
        {
            HorizontalAxis.Angle => $"2θ ({AxisProperty.TwoThetaUnitText}): ",
            HorizontalAxis.d => $"d ({AxisProperty.DspacingUnitText}): ",
            HorizontalAxis.WaveNumber => $"q ({AxisProperty.WaveNumberUnitText}):",
            HorizontalAxis.EnergyXray or HorizontalAxis.EnergyElectron or HorizontalAxis.EnergyNeutron => $"Energy ({AxisProperty.EnegyUnitText}): ",
            HorizontalAxis.NeutronTOF => $"TOF ({AxisProperty.TofTimeUnitText}): ",
            _ => labelX.Text
        };

        //if (skipAxisPropertyChangedEvent) return; // 261201Cl 変更前
        axisStale = skipAxisPropertyChangedEvent; // 261201Cl 変更
        if (skipAxisPropertyChangedEvent) return;

        //for (int i = 0; i < dataSet.DataTableProfile.Items.Count; i++)
        //{
        //    var d = dataSet.DataTableProfile.Items[i];
        //    d.SetConvertedProfile(HorizontalAxisProperty);
        //}
        //foreach (var d in dataSet.DataTableProfile.Items) // 261111Cl 変更: Items (毎回全行から List を作る) を 1 回だけ取得 // 261201Cl 変更前
        foreach (var d in LinearProfiles.InReferenceOrder(dataSet.DataTableProfile.Items)) // 261201Cl 変更: 背景に参照されているものを先に変換する (一覧の順だと、前の軸の背景を引いていた)
            d.SetConvertedProfile(HorizontalAxisProperty);
        ReportKalpha2RemovalSkipped(); // 261124Cl 追加
        SetDrawRangeLimit();
        ResetDrawRange();
        InitializeCrystalPlane();
        Draw();

        //formFittingにも知らせる
        formFitting.ChangeHorizontalAxis();
        //if (formFitting.Visible) // 261201Cl 変更前: ChangeHorizontalAxis の中で、変わっていれば当てはめ直す
        //    formFitting.Fitting();
    }
    #endregion

    #region Appearance & Single/Multi タブ

    private void tabControl_Click(object sender, EventArgs e)
        => tabControl.BringToFront();

    private void checkBoxShowScaleLine_CheckedChanged_1(object sender, EventArgs e) => Draw();

    private void radioButtonMultiProfileMode_CheckChanged(object sender, EventArgs e)
    {
        radioButtonSingleProfileMode.Checked = !radioButtonMultiProfileMode.Checked;

        if (numeriBoxIncreasingPixels.Value > float.MaxValue)
            numeriBoxIncreasingPixels.Value = float.MaxValue; //260712Cl バグ修正: 旧 =自分自身(no-op)。(float)キャスト(下)でInfinityになるのを防ぐ意図のクランプ

        IntervalOfProfiles = (float)numeriBoxIncreasingPixels.Value;
        //checkedListBoxProfiles.Enabled = radioButtonMultiProfileMode.Checked;
        //formProfile.checkedListBoxProfiles.Enabled = radioButtonMultiProfileMode.Checked;
        SetDrawRangeLimit();
        Draw();

        formProfile.Refresh();
    }
    private void numericUpDownIncreasingPixels_ValueChanged(object sender, EventArgs e)
    {
        // 260712Cl 記法近代化: if/else チェーン → switch 式
        numeriBoxIncreasingPixels.Value = numericUpDownIncreasingPixels.Value switch
        {
            -1m => 0.5,
            -2m => 0.1,
            -3m => 0.05,
            -4m => 0.01,
            -5m => 0,
            _ => Math.Pow(2, (double)numericUpDownIncreasingPixels.Value)
        };

        if (numeriBoxIncreasingPixels.Value > float.MaxValue)
            numeriBoxIncreasingPixels.Value = float.MaxValue; //260712Cl バグ修正: 旧 =自分自身(no-op)。(float)キャスト(下)でInfinityになるのを防ぐ意図のクランプ
        radioButtonMultiProfileMode_CheckChanged(new object(), new EventArgs());
    }

    /// <summary>261201Cl 追加: 状態欄に知らせを出す (子の画面から)</summary>
    internal void ShowStatus(string text) => toolStripStatusLabel1.Text = text;

    /// <summary>261201Cl 追加: 縦軸を対数で表示しているかどうか</summary>
    public bool IsLogIntensity => radioButtonLogarithm.Checked;

    private void radioButtonRawCounts_CheckedChanged(object sender, EventArgs e)
    {

        InitializeCrystalPlane();
        //for (int i = 0; i < dataSet.DataTableProfile.Items.Count; i++)
        //{
        //    var d = dataSet.DataTableProfile.Items[i];
        //foreach (var d in dataSet.DataTableProfile.Items) // 261111Cl 変更: Items (毎回全行から List を作る) を 1 回だけ取得 // 261201Cl 変更前
        //{
        //    d.IsCPS = radioButtonCountsPerStep.Checked;
        //    d.IsLogIntensity = radioButtonLogarithm.Checked;
        //    d.SetConvertedProfile(HorizontalAxisProperty);
        //}
        var profiles = LinearProfiles.InReferenceOrder(dataSet.DataTableProfile.Items); // 261201Cl 変更: 先に全部の設定を替え、背景に参照されているものから変換する
        foreach (var d in profiles)
            (d.IsCPS, d.IsLogIntensity) = (radioButtonCountsPerStep.Checked, radioButtonLogarithm.Checked);
        foreach (var d in profiles)
            d.SetConvertedProfile(HorizontalAxisProperty);
        ReportKalpha2RemovalSkipped(); // 261124Cl 追加: 対数表示に切り替えると Kα2 は除去されない
        SetDrawRangeLimit();
        ResetDrawRange();
        Draw();

        formFitting.ChangeHorizontalAxis();
        if (formFitting.Visible) // 261201Cl 追加: 横軸の変更と同じく当てはめ直す (以前は、縦軸を切り替えても前の縦軸でのピーク関数が残っていた)
            formFitting.Fitting();
    }

    #endregion

    #region UnrolledImage関連
    public void setFrequencyProfile()
    {
        if (dataSet.DataTableProfile.GetItemChecked(bindingSourceProfile.Position))
        {

            var dif = (DiffractionProfile2)((DataRowView)bindingSourceProfile.Current).Row[1];
            if (dif.ImageArray != null)
            {
                tabControl1.Visible = true;
                //Ring.Intensity.Clear();
                Ring.Intensity = dif.ImageArray;
                Ring.CalcFreq();

                var frequencyProfile = new Profile { Pt = [] };

                for (int i = 0; i < Ring.Frequency.Count; i++)
                    frequencyProfile.Pt.Add(new PointD(Ring.Frequency.Keys[i], Ring.Frequency[Ring.Frequency.Keys[i]]));
                graphControlFrequency.Profile = frequencyProfile;
                graphControlFrequency.VerticalLines = [new PointD(0, double.NaN), new PointD((double)frequencyProfile.Pt[^1].X, double.NaN)];
                graphControlFrequency.Draw();
                uint max = uint.MinValue;
                foreach (double v in dif.ImageArray) //260712Cl Select デリゲート除去 ((uint)v 変換は不変)
                    max = Math.Max((uint)v, max);
                numericUpDownMaxInt.Maximum = (decimal)max;
                numericUpDownMinInt.Maximum = (decimal)max - 1;
                numericUpDownMaxInt.Minimum = 0;
                numericUpDownMinInt.Minimum = 0;

                setScale();
            }
            else
                tabControl1.Visible = false;
        }
        else
            tabControl1.Visible = false;

    }


    private void numericUpDownMinInt_ValueChanged(object sender, EventArgs e)
    {
        if (numericUpDownMaxInt.Value <= numericUpDownMinInt.Value)
        {
            numericUpDownMaxInt.Value = numericUpDownMinInt.Value + 1;
            return;
        }
        if (graphControlFrequency.VerticalLines != null && graphControlFrequency.VerticalLines.Length == 2)
        {
            graphControlFrequency.VerticalLines[graphControlFrequency.VerticalLines[0].X < graphControlFrequency.VerticalLines[1].X ? 0 : 1].X = (double)numericUpDownMinInt.Value;
            graphControlFrequency.Draw();
        }
        Draw();
    }

    private void numericUpDownMaxInt_ValueChanged(object sender, EventArgs e)
    {
        if (numericUpDownMaxInt.Value <= numericUpDownMinInt.Value)
        {
            numericUpDownMinInt.Value = numericUpDownMaxInt.Value - 1;
            return;
        }
        if (graphControlFrequency.VerticalLines != null && graphControlFrequency.VerticalLines.Length == 2)
        {
            graphControlFrequency.VerticalLines[graphControlFrequency.VerticalLines[0].X < graphControlFrequency.VerticalLines[1].X ? 1 : 0].X = (double)numericUpDownMaxInt.Value;
            graphControlFrequency.Draw();
        }
        Draw();
    }

    private void toolStripComboBoxScale_SelectedIndexChanged(object sender, EventArgs e) => setScale();
    private void toolStripComboBoxScale2_SelectedIndexChanged(object sender, EventArgs e) => setScale();
    private void toolStripComboBoxGradient_SelectedIndexChanged(object sender, EventArgs e) => setScale();

    private (byte R, byte G, byte B)[] scale;
    private void setScale()
    {
        //スケールをセット
        if (comboBoxScale1.SelectedIndex == 0)//ログスケール
        {
            if (comboBoxScale2.SelectedIndex == 0)//グレー
                scale = PseudoBitmap.ColorScaleGrayLog;
            else
                scale = PseudoBitmap.ColorScaleColdWarmLog;
        }
        else//リニア
        {
            if (comboBoxScale2.SelectedIndex == 0)//グレー
                scale = PseudoBitmap.ColorScaleGrayLiner;
            else//color
                scale = PseudoBitmap.ColorScaleColdWarmLiner;
        }

        Draw();
    }
    private void checkBoxShowUnrolledImage_CheckedChanged(object sender, EventArgs e) => Draw();

    private void tabControl1_Click(object sender, EventArgs e) => tabControl1.BringToFront();

    private void graphControlFrequency_LinePositionChanged()
    {
        if (graphControlFrequency.VerticalLines.Length == 2)
        {
            decimal max = (decimal)((int)Math.Max(graphControlFrequency.VerticalLines[0].X, graphControlFrequency.VerticalLines[1].X));
            if (numericUpDownMaxInt.Maximum <= max)
                numericUpDownMaxInt.Value = numericUpDownMaxInt.Maximum;
            else if (numericUpDownMaxInt.Minimum >= max)
                numericUpDownMaxInt.Value = numericUpDownMaxInt.Minimum;
            else
                numericUpDownMaxInt.Value = max;

            decimal min = (decimal)((int)Math.Min(graphControlFrequency.VerticalLines[0].X, graphControlFrequency.VerticalLines[1].X));
            if (numericUpDownMinInt.Maximum <= min)
                numericUpDownMinInt.Value = numericUpDownMinInt.Maximum;
            else if (numericUpDownMinInt.Minimum >= min)
                numericUpDownMinInt.Value = numericUpDownMinInt.Minimum;
            else
                numericUpDownMinInt.Value = min;
        }
    }

    #endregion

    #region DataGridViewCrystal関係のイベント

    public void dataGridViewCrystals_KeyDown(object sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
        {
            int index = SelectedCrystalIndex;
            if (e.KeyCode == Keys.Down && bindingSourceCrystal.Position < bindingSourceCrystal.Count)
                index = bindingSourceCrystal.Position = SelectedCrystalIndex + 1;
            else if (e.KeyCode == Keys.Up && bindingSourceCrystal.Position > 0)
                index = bindingSourceCrystal.Position = SelectedCrystalIndex - 1;
            if (index != SelectedCrystalIndex)
                dataGridViewCrystals_CellMouseClick(new object(),
                    new DataGridViewCellMouseEventArgs(1, SelectedCrystalIndex, 0, 0, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0)));
        }
        else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
        {
            dataGridViewCrystals_CellMouseClick(new object(),
                    new DataGridViewCellMouseEventArgs(0, SelectedCrystalIndex, 0, 0, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0)));
        }
    }

    readonly List<int> blinkingCrystals = [];
    bool blinkFlag = false;
    public void dataGridViewCrystals_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
    {
        //チェックボックスが直接クリックされた場合か、セレクションを変更せずに結晶の名前をクリックしたとき、現在チェック状況を逆転させる。
        //if(sender != formFitting)
        if (e.Button == MouseButtons.Left)
        {
            if ((e.ColumnIndex == 0 && e.RowIndex >= 0) || (e.ColumnIndex != 0 && e.RowIndex >= 0 && SelectedCrystalIndex == bindingSourceCrystal.Position))
                ((DataRowView)bindingSourceCrystal.Current).Row[0] = !(bool)((DataRowView)bindingSourceCrystal.Current).Row[0];
        }

        //Blinkingのセッティング
        if (e.RowIndex >= 0 && e.Button == System.Windows.Forms.MouseButtons.Right && e.Clicks == 2)
        {
            if (blinkingCrystals.Contains(e.RowIndex))
            {
                blinkingCrystals.Remove(e.RowIndex);
                dataGridViewCrystals.Rows[e.RowIndex].Cells[2].Style.SelectionForeColor = Color.White;
                dataGridViewCrystals.Rows[e.RowIndex].Cells[2].Style.ForeColor = Color.Black;
            }
            else
                blinkingCrystals.Add(e.RowIndex);
        }
        if (blinkingCrystals.Count > 0)
            timerBlinkDiffraction.Start();

        //クリックによってセレクションが変更された場合
        bool crystalChanged = SelectedCrystalIndex != bindingSourceCrystal.Position;
        if (crystalChanged)
        {
            SelectedCrystalIndex = bindingSourceCrystal.Position;
            SelectedPlaneIndex = -1;
        }

        if (formCrystal.checkBoxShowPeakUnderProfile.Checked)
            BottomMargin = (HeightOfBottomPeaks + 4) * dataSet.DataTableCrystal.CheckedItems.Count;
        else
            BottomMargin = 0;
        InitializeCrystalPlane();

        SetFormCrystal();
        SetFormEOS();
        formFitting.ChangeCrystalFromMainForm(crystalChanged);
        Draw();

        formFitting.SetPlanes(true);
    }

    private void timerBlinkDiffraction_Tick(object sender, EventArgs e)
    {
        if (blinkingCrystals.Count > 0)
        {
            blinkFlag = !blinkFlag;
            foreach (int i in blinkingCrystals)
            {
                dataGridViewCrystals.Rows[i].Cells[2].Style.SelectionForeColor = blinkFlag ? Color.LightGray : Color.White;
                dataGridViewCrystals.Rows[i].Cells[2].Style.ForeColor = !blinkFlag ? Color.DarkGray : Color.Black;
            }
            Draw();
        }
        else
            timerBlinkDiffraction.Stop();
    }

    public bool StopCycling { get; set; } = false;

    #endregion

    #region dataGridViewProfiles関連のイベント

    public void dataGridViewProfiles_KeyDown(object sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
        {
            int index = SelectedProfileIndex;
            if (e.KeyCode == Keys.Down && bindingSourceProfile.Position < bindingSourceProfile.Count)
                index = bindingSourceProfile.Position = SelectedProfileIndex + 1;
            else if (e.KeyCode == Keys.Up && bindingSourceProfile.Position > 0)
                index = bindingSourceProfile.Position = SelectedProfileIndex - 1;
            if (index != SelectedProfileIndex)
                dataGridViewProfiles_CellClick(new object(), new DataGridViewCellEventArgs(1, index));
        }
        else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
        {
            dataGridViewProfiles_CellClick(new object(), new DataGridViewCellEventArgs(0, SelectedProfileIndex));
        }
    }

    public void dataGridViewProfiles_CellClick(object sender, DataGridViewCellEventArgs e)
    {
        //チェックボックスが直接クリックされた場合か、セレクションを変更せずにプロファイルの名前をクリックしたとき、現在チェック状況を逆転させる。
        if ((e.ColumnIndex == 0 && e.RowIndex >= 0) || (e.ColumnIndex != 0 && e.RowIndex >= 0 && SelectedProfileIndex == bindingSourceProfile.Position))
            ((DataRowView)bindingSourceProfile.Current).Row[0] = !(bool)((DataRowView)bindingSourceProfile.Current).Row[0];

        //クリックによってセレクションが変更された場合
        if (SelectedProfileIndex != bindingSourceProfile.Position)
            SelectedProfileIndex = bindingSourceProfile.Position;

        skipProfileCheckedEvent = true;
        if (dataSet.DataTableProfile.AllChecked)
            checkBoxAll.CheckState = CheckState.Checked;
        else if (dataSet.DataTableProfile.AllUnchecked)
            checkBoxAll.CheckState = CheckState.Unchecked;
        else
            checkBoxAll.CheckState = CheckState.Indeterminate;
        skipProfileCheckedEvent = false;

        Draw();
    }

    bool skipProfileCheckedEvent = false;
    /// <summary>
    /// Check All Profilesが押されたとき
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void checkBoxAll_CheckedChanged(object sender, EventArgs e)
    {
        if (skipProfileCheckedEvent) return;
        if (checkBoxAll.Checked)
            dataSet.DataTableProfile.AllChecked = true;
        else
            dataSet.DataTableProfile.AllUnchecked = true;

        Draw();
    }

    #endregion

    #region プログラムアップデート
    private async void programUpdatesToolStripMenuItem_Click(object sender, EventArgs e)
    {
        var sw = new Stopwatch();
        //260625Cl arm64 ビルドはアーキ専用インストーラ PDIndexer-setup_arm64.msi を取得する (WiX 移行 Phase C / D-PDI-4)。
        //         x64 (エミュ実行含む) は PDIndexer-setup.msi。旧名 PDIndexerSetup.msi は旧クライアント (installerAsset
        //         既定 = {software}Setup.msi) の自動更新互換のため release に同一バイトコピーを併置する (release.yml)。
        //旧: (var Title, var Message, var NeedUpdate, var URL, var Path) = ProgramUpdates.Check(Version.Software, Version.VersionAndDate);
        var installerAsset = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "PDIndexer-setup_arm64.msi" : "PDIndexer-setup.msi";
        (var Title, var Message, var NeedUpdate, var URL, var Path) = ProgramUpdates.Check(Version.Software, Version.VersionAndDate, installerAsset);

        if (!NeedUpdate)
            MessageBox.Show(Message, Title, MessageBoxButtons.OK);
        else if (MessageBox.Show(Message, Title, MessageBoxButtons.YesNo) == DialogResult.Yes)
        {
            sw.Restart();
            try
            {
                var progress = new Progress<(long Current, long Total, long ElapsedMilliseconds, string Message)>(p => ip.Report(p));
                await ProgramUpdates.DownloadFileWithProgressAsync(URL, Path, progress, sw);
                if (ProgramUpdates.Execute(Path))
                    Close();
                else
                    MessageBox.Show(string.Format(PdiText.DownloadFail, Path), PdiText.TitleErrorBang); //260625Cl 多言語化
            }
            catch
            {
                MessageBox.Show(string.Format(PdiText.UpdateCheckFail, $"https://github.com/seto77/{Version.Software}/releases/latest"), PdiText.TitleError); //260625Cl 多言語化
            }
        }
    }


    private bool skipProgressEvent { get; set; } = false;
    /// <summary>
    /// 進捗状況を更新
    /// </summary>
    /// <param name="current"></param>
    /// <param name="total"></param>
    /// <param name="elapsedMilliseconds">経過時間</param>
    /// <param name="message">メッセージ</param>
    /// <param name="interval">何回に一回更新するか</param>
    /// <param name="sleep"></param>
    /// <param name="showPercentage"></param>
    /// <param name="showEllapsedTime"></param>
    /// <param name="showRemainTime"></param>
    /// <param name="digit"></param>
    private void reportProgress(long current, long total, long elapsedMilliseconds, string message,
        int sleep = 0, bool showPercentage = true, bool showEllapsedTime = true, bool showRemainTime = true, int digit = 1)
    {
        if (skipProgressEvent || current > total)
            return;
        skipProgressEvent = true;
        try
        {
            toolStripProgressBar.Maximum = int.MaxValue;
            var ratio = (double)current / total;
            toolStripProgressBar.Value = (int)(ratio * toolStripProgressBar.Maximum);
            var ellapsedSec = elapsedMilliseconds / 1000.0;
            var format = $"f{digit}";

            if (showPercentage) message += $" Completed: {(ratio * 100).ToString(format)} %.";
            if (showEllapsedTime) message += $" Elappsed time: {ellapsedSec.ToString(format)} sec.";
            if (showRemainTime) message += $" Remaining time: {(ellapsedSec / current * (total - current)).ToString(format)} sec.";

            //toolStripStatusLabel.Text = message;

            //Application.DoEvents(); // 261111Cl コメントアウト: reportProgress は ip (Progress<T>、UI スレッドで生成) 経由でしか呼ばれず、UI スレッドへ非同期に Post 済み。再入の原因になるだけなので不要

            if (sleep != 0) Thread.Sleep(sleep);
        }
        catch (Exception) //260317Cl 未使用変数 e 削除
        {

        }
        skipProgressEvent = false;
    }

    private void reportProgress((long current, long total, long elapsedMilliseconds, string message) o)
         => reportProgress(o.current, o.total, o.elapsedMilliseconds, o.message);





    #endregion プログラムアップデート

    #region その他イベント
    //pictureBoxの再描画時に呼び出される
    private void pictureBoxMain_Paint(object sender, System.Windows.Forms.PaintEventArgs e)
    {
        if (MouseRangingMode)
        {
            //var pen = new Pen(Brushes.Gray) { DashStyle = DashStyle.Dash }; // (260624Ch) 旧: Pen が未破棄
            using var pen = new Pen(Brushes.Gray) { DashStyle = DashStyle.Dash }; // (260624Ch)
            e.Graphics.DrawRectangle(pen, Math.Min(mouseRangeStart.X, mouseRangeEnd.X), Math.Min(mouseRangeStart.Y, mouseRangeEnd.Y),
                Math.Abs(mouseRangeStart.X - mouseRangeEnd.X), Math.Abs(mouseRangeStart.Y - mouseRangeEnd.Y));
        }
    }

    private void FormMain_DragDrop(object sender, DragEventArgs e)
    {
        var fileName = (string[])e.Data.GetData(DataFormats.FileDrop, false);
        //ListBoxに追加する
        if (fileName.Length == 1)
        {
            if (fileName[0].ToLower().EndsWith("xml"))
                readCrystal(fileName[0], true, false);
            else if (fileName[0].ToLower().EndsWith("cif") || fileName[0].ToLower().EndsWith("amc"))
            {
                if (formCrystal.Visible == false)
                    checkBoxCrystalParameter.Checked = true;
                formCrystal.crystalControl.FormCrystal_DragDrop(sender, e);

            }
            else
                readProfile(fileName);
        }
        else
            readProfile(fileName);
    }

    /// <summary>
    /// ドラッグされたデータ形式を調べ、ファイルのときはコピーとする. ファイル以外は受け付けない.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void FormMain_DragEnter(object sender, DragEventArgs e)
        => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;

    /// <summary>
    /// KeyDownイベント
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    public void FormMain_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Control && !e.Shift && e.KeyCode == Keys.C && this.pictureBoxMain.Focused)
            copyAsMetafileToolStripMenuItem_Click(new object(), new EventArgs());

        if (e.Control && e.Shift && e.KeyCode == Keys.C)
            checkBoxCrystalParameter.Checked = !checkBoxCrystalParameter.Checked;
        else if (e.Control && e.Shift && e.KeyCode == Keys.K) // 261201Cl 追加
        {
            if (formPhaseFinder.Visible) formPhaseFinder.Activate();
            else toolStripButtonPhaseFinder.Checked = true;
        }
        else if (e.KeyCode == Keys.Escape && ReferenceEquals(sender, this) && formPhaseFinder is { Visible: true }) // 261201Cl 追加 // 261202Cl 変更: ほかの画面から回ってきた Esc では止めない
            formPhaseFinder.EscapePressed();
        else if (e.Control && e.Shift && e.KeyCode == Keys.E)
            toolStripButtonEquationOfState.Checked = !toolStripButtonEquationOfState.Checked;
        else if (e.Control && e.Shift && e.KeyCode == Keys.F)
            toolStripButtonFittingParameter.Checked = !toolStripButtonFittingParameter.Checked;
        else if (e.Control && e.Shift && e.KeyCode == Keys.D)
        {
            if (!formCrystal.checkBoxShowPeakOverProfiles.Checked)
            {
                formCrystal.checkBoxShowPeakOverProfiles.Checked = true;
                formCrystal.checkBoxCalculateIntensity.Checked = false;
            }
            else if (formCrystal.checkBoxShowPeakOverProfiles.Checked && !formCrystal.checkBoxCalculateIntensity.Checked)
                formCrystal.checkBoxCalculateIntensity.Checked = true;
            else if (formCrystal.checkBoxShowPeakOverProfiles.Checked && formCrystal.checkBoxCalculateIntensity.Checked)
                formCrystal.checkBoxShowPeakOverProfiles.Checked = false;
        }
        else if (e.Control && e.Shift && e.KeyCode == Keys.S)
            formSequentialAnalysis.Visible = !formSequentialAnalysis.Visible;
        else if (e.Control && e.Shift && e.KeyCode == Keys.Space)
        {
            if (bindingSourceCrystal.Current != null && bindingSourceCrystal.Position >= 0)
                ((DataRowView)bindingSourceCrystal.Current).Row[0] = !(bool)((DataRowView)bindingSourceCrystal.Current).Row[0];
        }
        else if (e.Control && e.Alt && e.KeyCode == Keys.Space && formFitting.Visible)
        {
            if (formFitting.bindingSourcePlanes.Current != null && formFitting.bindingSourcePlanes.Position >= 0)
                ((DataRowView)formFitting.bindingSourcePlanes.Current).Row[0] = !(bool)((DataRowView)formFitting.bindingSourcePlanes.Current).Row[0];
        }
        else if (e.Control && e.Shift && e.KeyCode == Keys.V)//クリップボードから、プロファイルや結晶を貼り付け
        {
            if (((IDataObject)Clipboard.GetDataObject()).GetDataPresent(typeof(string)))
            {
                IDataObject data = Clipboard.GetDataObject();
                string str = (string)data.GetData(typeof(string));
                //StreamWriter
                //var sw = new StreamWriter("clipbord.txt"); // (260624Ch) 旧: 例外時に Close されない
                //using (var sw = new StreamWriter("clipbord.txt")) // (260624Ch)
                //    sw.Write(str);
                //readProfile("clipbord.txt");
                //File.Delete("clipbord.txt"); //260712Cl バグ修正: 旧 "clipboard.txt" (綴り不一致で実ファイル clipbord.txt が削除されず残留)
                // 261124Cl 変更: 作業フォルダー (Program Files などの書き込めない場所のこともある) ではなく一時フォルダーに書き、例外でも消す
                var tmp = Path.Combine(Path.GetTempPath(), "PDIndexer_clipboard.txt");
                try
                {
                    File.WriteAllText(tmp, str);
                    readProfile(tmp);
                }
                finally
                {
                    try { File.Delete(tmp); } catch { }
                }
            }
        }
    }
    #endregion

}
