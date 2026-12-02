#region using
using System;
using System.Drawing;
using System.Windows.Forms;
using Crystallography;
using System.Collections.Generic;
using System.Diagnostics;
using System.Data;
using System.Threading.Tasks;
using System.Linq;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using System.IO;
using System.Text;
#endregion

namespace PDIndexer;

/// <summary>
/// FormFitting の概要の説明です。
/// </summary>
public partial class FormFitting : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
{
    #region フィールド、プロパティ
    public Crystal TargetCrystal
    {
        get
        {
            if (bindingSourceCrystals.Current != null)
                return (Crystal)((DataRowView)bindingSourceCrystals.Current).Row[1];
            else return null;
        }
    }

    public Profile TargetProfile = new(); //260712Cl new Profile() → new()

    public Crystal temp_crystal;
    public bool IsSkipChangeEvent;

    public bool IsDataGridViewChangeEventSkip;
    public bool IsRadioButtonChangeEventSkip;
    public bool IsCheckedListBoxSelectIndexChangeEventSkip;
    public FormMain formMain;

    public bool SkipFitting { get; set; } = false;

    #region (261106Ch) 変更前: selectedPlaneIndex
    /*
    private int selectedPlaneIndex = -1;
    public int SelectedPlaneIndex
    {
        set
        {
            selectedPlaneIndex = value;
            if (selectedPlaneIndex >= 0 && selectedPlaneIndex != bindingSourcePlanes.Position)
                bindingSourcePlanes.Position = selectedPlaneIndex;
        }
        get => selectedPlaneIndex;
    }
    */
    #endregion

    // (261106Ch) C# 14 field-backed property; retain the original initialization and setter behavior.
    public int SelectedPlaneIndex
    {
        set
        {
            field = value;
            if (field >= 0 && field != bindingSourcePlanes.Position)
                bindingSourcePlanes.Position = field;
        }
        get;
    } = -1; // (261106Ch) Preserve the pre-constructor default and setter update order.

    public string RemovedProfileName { set => textBoxRemovedProfileName.Text = value; get => textBoxRemovedProfileName.Text; }

    /// <summary>
    /// Angleモード、Energyモード、d値モードのときにそれぞれSearchRangeにかける係数 (Angle:1, Energy:500, d:0.2)
    /// </summary>
    public double SerchRangeFactor = 1;

    public (double a, double b, double c, double alpha, double beta, double gamma, double volume) OptimizedCellConstants { get; set; }
    public (double a, double b, double c, double alpha, double beta, double gamma, double volume) OptimizedCellConstants_Err { get; set; }

    #endregion

    #region コンストラクタ、ロード、クローズ
    public FormFitting()
    {
        InitializeComponent();
        HelpPage = "6-fitting-diffraction-peaks"; //260604Cl 追加: F1で該当オンラインマニュアルを開く
        temp_crystal = new Crystal();
        IsSkipChangeEvent = true;
    }

    //private void FormFitting_Closed(object sender, System.EventArgs e)
    private void FormFitting_Closed(object sender, FormClosedEventArgs e) // 261111Cl 変更: Closed → FormClosed (WFDEV004) に合わせて引数型を変更
    {
        formMain.toolStripButtonFittingParameter.Checked = false;
    }
    private void FormFitting_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.FormOwnerClosing) return; // 261201Cl 追加: 主画面が閉じるときは主画面に任せる (終了を取り消したときに、この画面だけ隠れないように)
        e.Cancel = true;
        formMain.toolStripButtonFittingParameter.Checked = false;
    }

    #endregion

    #region formMainから、結晶や格子定数が変更されたときに呼ばれる
    //メインフォームやFormCrystalで結晶の格子定数などが変更されたとき呼ばれる。選択列やチェック状態が変更されただけではよばれない
    public void ChangeCrystalFromMainForm(bool IsTargetCrystalChanged = false)
    {
        if (TargetCrystal != null)
            buttonClearPeaks.Visible = TargetCrystal.FlexibleMode;

        if (Visible)
        {
            SetPlanes(IsTargetCrystalChanged); //現在選択されている結晶の面をチェックリストボックスに加える
            Fitting();//Fittingをおこなう
        }
    }
    #endregion

    #region 結晶面リストの保存、コピー
    private string generateTableText(int index = -1)
    {
        if (TargetCrystal == null)
            return "";
        RefitIfChanged(); // 261201Cl 追加
        var valid = IsFittedTarget && IsTargetChecked; // 261201Cl 追加: いまの測定に当てはめた結果か (測定が無いときなどは、前の測定の観測値を書かない)

        var sb = new StringBuilder();
        //sb.Append("Checked\thkl\tCalculated X\tFunction\tObserved X\tObserved X err (1sigma)\tObserved FWHM\tObserved Intensity\tRwp (%)\r\n"); // 261124Cl 変更前
        // 261124Cl 変更: 最後の列は Rwp ではなく相対残差の 2 乗平均 100 × mean(((Icalc - Iobs) / Icalc)²) (共有の PeakFunction.Residual)。値は変えず、列名を中身に合わせた
        sb.Append("Checked\thkl\tCalculated X\tFunction\tObserved X\tObserved X err (1sigma)\tObserved FWHM\tObserved Intensity\tMean squared relative residual (%)\r\n");

        for (int i = 0; i < TargetCrystal.Plane.Count; i++)
        {
            if (index == -1 || index == i)
            {
                var p = TargetCrystal.Plane[i];
                var func = p.peakFunction.Option switch
                {
                    PeakFunctionForm.Simple => "Simple",
                    PeakFunctionForm.PseudoVoigt => "Sym PV",
                    PeakFunctionForm.Peason => "Sym Pea",
                    PeakFunctionForm.SplitPseudoVoigt => "Spl PV",
                    _ => "Spl Pea",
                };

                sb.Append($"{p.IsFittingChecked}\t{p.strHKL}\t{p.XCalc}\t"); //260712Cl 冗長な.ToString()削除
                //if (!double.IsNaN(p.XObs)) // 261201Cl 変更前: 測れなかった行は改行も書かず、次の行とつながった
                //    sb.Append($"{func}\t{p.XObs}\t{p.peakFunction.Xerr}\t{p.peakFunction.Hk}\t{p.observedIntensity}\t{p.peakFunction.Residual * 100}\r\n");
                // 261201Cl 変更: どの行も 9 列。測れなかった値と、チェックしていない行の観測値 (前の測定のもの) は NaN
                var o = p.IsFittingChecked && valid ? DataSet.DataTablePeakFittingDataTable.Observed(p) : (X: double.NaN, XErr: double.NaN, FWHM: double.NaN, Intensity: double.NaN, R: double.NaN);
                sb.Append($"{func}\t{o.X}\t{o.XErr}\t{o.FWHM}\t{o.Intensity}\t{o.R * 100}\r\n");
            }
        }
        return sb.ToString();
    }

    private void copyToClipboradToolStripMenuItem_Click(object sender, EventArgs e)
    {
        var text = generateTableText(bindingSourcePlanes.Position);
        if (text != "")
            //Clipboard.SetDataObject(text);
            Clipboard.SetText(text); // 261111Cl 変更: SetDataObject(text) (copy=false) はアプリ終了でクリップボードから消える → SetText (空文字は上で除外済み)
    }

    /// <summary>
    /// ボタン Clipboardにコピー
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void buttonCopyToClipboard_Click(object sender, EventArgs e)
    {
        var text = generateTableText();
        if (text != "")
            //Clipboard.SetDataObject(text);
            Clipboard.SetText(text); // 261111Cl 変更: SetDataObject(text) (copy=false) はアプリ終了でクリップボードから消える → SetText (空文字は上で除外済み)
    }
    /// <summary>
    /// ボタン CSVファイルに保存
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void ButtonSaveTableAsCSV_Click(object sender, EventArgs e)
    {
        var text = generateTableText();
        if (text != "")
        {
            using var dlg = new SaveFileDialog { Filter = "*.csv|*.csv" }; //260712Cl using 宣言化
            if (dlg.ShowDialog() == DialogResult.OK)
                using (StreamWriter sw = new(dlg.FileName, false))
                    //sw.Write(text.Replace("\t", ",")); // 261201Cl 変更前: 小数点が ',' の環境で列が増えた
                    sw.Write(FormSequentialAnalysis.ToInvariantCsv(text)); // 261201Cl 変更
        }
    }
    #endregion

    #region Drag & Dropイベント
    /// <summary>
    /// コントロールにCSVファイルがドロップされたとき
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void FormFitting_DragDrop(object sender, DragEventArgs e)
    {
        string[] fileName = (string[])e.Data.GetData(DataFormats.FileDrop, false);
        if (fileName.Length == 1 && fileName[0].EndsWith("csv", StringComparison.OrdinalIgnoreCase)) //260712Cl ToLower().EndsWith → OrdinalIgnoreCase
        {
            using var sr = new StreamReader(fileName[0]);
            if (sr.ReadLine().StartsWith("Checked,hkl"))
            {
                int n = 0;
                while (sr.Peek() > -1)
                {
                    var line = sr.ReadLine().Split(','); //260712Cl Split簡素化
                    //if (line.Length > 2 && n < dataSet.DataTablePeakFitting.Rows.Count) // 261201Cl 変更前: 列の足りない行で例外になった
                    // 261201Cl 変更: 9 列で、同じ行の指数が同じものだけを反映する。数値は不変カルチャ (書き出しと同じ)
                    if (line.Length == 9 && n < dataSet.DataTablePeakFitting.Rows.Count && dataSet.DataTablePeakFitting.Rows[n] is DataSet.DataTablePeakFittingRow dr && dr.HKL == line[1])
                    {
                        static double num(string t) => double.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : double.NaN;
                        dr.Check = line[0] == "True";
                        dr.Function = line[3];
                        dr.X = num(line[4]);
                        dr.XErr = num(line[5]);
                        dr.FWHM = num(line[6]);
                        dr.Intensity = num(line[7]);
                        dr.R = num(line[8]);
                        if (n < TargetCrystal.Plane.Count)
                        {
                            TargetCrystal.Plane[n].IsFittingChecked = line[0] == "True";
                            TargetCrystal.Plane[n].peakFunction.Option = line[3] switch
                            {
                                "Simple" => PeakFunctionForm.Simple,
                                "Sym PV" => PeakFunctionForm.PseudoVoigt,
                                "Sym Pea" => PeakFunctionForm.Peason,
                                "Spl PV" => PeakFunctionForm.SplitPseudoVoigt,
                                "Spl Pea" => PeakFunctionForm.SplitPearson, //260712Cl バグ修正: 旧 SplitPseudoVoigt (書込側 _=>"Spl Pea" は SplitPearson。保存→再読込で別関数に化けていた)
                                _ => PeakFunctionForm.PseudoVoigt
                            };

                        }
                    }
                    n++;
                }
            }
        }
    }

    //ドラッグされたデータ形式を調べ、ファイルのときはコピーとする
    private void FormFitting_DragEnter(object sender, DragEventArgs e)
        => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;

    #endregion

    #region ピークフィッティング
    public void Fitting()
    {
        if (TargetCrystal == null || TargetCrystal.Plane == null || formMain == null || SkipFitting) return;

        DiffractionProfile2 dp;
        if (!(formMain.bindingSourceProfile.Position >= 0 && (dp = (DiffractionProfile2)((DataRowView)formMain.bindingSourceProfile.Current).Row[1]) != null)) return;

        //TargetProfile = dp.Profile; // 261202Cl 変更前
        // 261202Cl 変更: Radial (X は方位角 χ) には、2θ・d から求めた面の位置で当てはめない。空のプロファイルにすると、どのピークも測れず
        //   (XObs・dObs は NaN、格子定数の精密化も行われず、`選択中の結晶に適用` もコピーも何もしない)、下でステータスバーに理由を示す
        TargetProfile = dp.Mode == DiffractionProfileMode.Radial ? new() : dp.Profile;
        (fittedMeasurement, fittedCrystal, fittedState) = (dp, TargetCrystal, FittingState()); // 261201Cl 追加
        var sw = Stopwatch.StartNew(); //260712Cl new Stopwatch()+Start() → StartNew()

        var checkedCrystals = formMain.dataSet.DataTableCrystal.CheckedItems;

        int groupIndex = 0;

        PointD[] ptArray = null; //260712Cl 追加: Simpleモード用プロファイル配列をループ外で1回だけ生成
        //初期化
        foreach (var c in checkedCrystals)
            foreach (var p in c.Plane.Where(e => e.IsFittingChecked))
            {

                p.XCalc = HorizontalAxisConverter.ConvertFromD(p.d, formMain.HorizontalAxisProperty);

                p.XObs = 0;
                p.observedIntensity = 0;
                p.DecompositionGroup = -1;
                p.peakFunction = new PeakFunction
                {
                    X = p.XCalc,
                    range = p.SerchRange * SerchRangeFactor,
                    Hk = p.FWHM * SerchRangeFactor,
                    Option = p.SerchOption,
                    Color = Color.FromArgb(c.Argb)
                };

                if (p.SerchOption == PeakFunctionForm.Simple) //Simpleもーどのときはここで処理
                {
                    ptArray ??= TargetProfile.Pt.ToArray(); //260712Cl ループ外で1回だけ生成した配列を使い回し
                    //p.simpleParameter = FittingPeak.FitPeakAsSimple(p.XCalc, p.SerchRange, ptArray);
                    //p.simpleParameter = FittingPeak.FitPeakAsSimple(p.XCalc, p.SerchRange * SerchRangeFactor, ptArray); // 261105Cl 探索窓 ±SerchRange·SerchRangeFactor (画面の Search Range の値、他の関数の range、Remove peaks、マクロ Fitting.Range の説明と同じ)。旧コードは内部値 SerchRange をそのまま使っていた // 261201Cl 変更前: 窓に正の強度が無いと (0, 0) を観測値として使っていた
                    //p.peakFunction.Xerr = TargetProfile.Pt[1].X - TargetProfile.Pt[0].X;
                    p.peakFunction.Success = TrySimpleMaximum(ptArray, p.XCalc, p.SerchRange * SerchRangeFactor, out p.simpleParameter); // 261201Cl 変更
                    p.XObs = p.simpleParameter.X;
                    p.observedIntensity = p.peakFunction.Xerr = double.NaN; // 261201Cl: 最大の位置だけを使う方法なので、強度・誤差は測っていない
                }
                else
                    p.peakFunction.GroupIndex = groupIndex++;
            }

        if (!checkBoxPatternDecomposition.Checked)
        {
            #region ピーク分離モードではないとき

            //foreach (var c in checkedCrystals)
            //    Parallel.ForEach(c.Plane.Where(p => p.IsFittingChecked && p.SerchOption != PeakFunctionForm.Simple), p =>
            //    FittingPeak.FitPeakThread(TargetProfile.Pt, true, 0, ref p.peakFunction)
            //);
            // 261111Cl 変更: 結晶ごとの Parallel.ForEach (結晶ごとに待ち合わせ) を、全結晶のピークを 1 本の並列ループにまとめる。各ピークのフィットは独立 (共有状態・乱数なし) なので結果は同じ
            Parallel.ForEach(checkedCrystals.SelectMany(c => c.Plane).Where(p => p.IsFittingChecked && p.SerchOption != PeakFunctionForm.Simple), p =>
                FittingPeak.FitPeakThread(TargetProfile.Pt, true, 0, ref p.peakFunction));
            #endregion
        }
        //ピーク分離フィッティングモードのとき
        else
        {
            #region すべてをまとめてフィッティング

            // 261124Cl 変更前: 「個々の結晶に対して」(radioButtonEachCrystal) を選んでも、常にチェックした全結晶のピークを 1 つにまとめて
            //   グループ分けしていた (「全ての結晶に対して」と同じ計算)。旧コードは下にコメントで残す
            ////全てのフィッティング対象ピークをいったん格納
            //// 260712Cl 記法近代化: 二重for+インデクサ → SelectMany/Where/Select
            //List<PeakFunction> pvpTemp2 = [.. checkedCrystals.SelectMany(c => c.Plane)
            //    .Where(p => p.IsFittingChecked && p.SerchOption != PeakFunctionForm.Simple)
            //    .Select(p => p.peakFunction)];
            ////並び替え
            //pvpTemp2.Sort();

            ////List<List<PeakFunction>> pvp = new List<List<PeakFunction>>();
            //groupIndex = 0;
            //for (int i = 0; i < pvpTemp2.Count; i++)
            //{
            //    if (i == 0 || (pvpTemp2[i - 1].X + pvpTemp2[i - 1].range > pvpTemp2[i].X - pvpTemp2[i].range))//もし前回のグループに属していたら
            //        pvpTemp2[i].GroupIndex = groupIndex;
            //    else
            //        pvpTemp2[i].GroupIndex = ++groupIndex;
            //}

            //PeakFunction[][] pvpTemp = new PeakFunction[groupIndex + 1][];
            ////for (int i = 0; i < groupIndex + 1; i++)
            ////    pvpTemp[i] = pvpTemp2.Where(pvp => pvp.GroupIndex == i).ToArray();
            //// 261111Cl 変更: グループごとに全体を Where で走査していた (O(G·N)) → GroupIndex は並び替え済みの pvpTemp2 の上で 0,1,2,… と連続区間なので、区間で切り出す (中身と順序は同じ)
            //for (int i = 0, start = 0; i < groupIndex + 1; i++)
            //{
            //    int end = start;
            //    while (end < pvpTemp2.Count && pvpTemp2[end].GroupIndex == i)
            //        end++;
            //    pvpTemp[i] = pvpTemp2.GetRange(start, end - start).ToArray();
            //    start = end;
            //}
            // 261124Cl 変更: 「個々の結晶に対して」なら結晶ごとに、「全ての結晶に対して」ならまとめて、重なるピークをグループにする
            // 261201Cl 変更前 (下の行まで): 群の作り方を MakeGroups に切り出した
            //var pools = radioButtonEachCrystal.Checked
            //    ? checkedCrystals.Select(c => c.Plane.Where(p => p.IsFittingChecked && p.SerchOption != PeakFunctionForm.Simple).Select(p => p.peakFunction).ToList()).ToList()
            //    : [checkedCrystals.SelectMany(c => c.Plane).Where(p => p.IsFittingChecked && p.SerchOption != PeakFunctionForm.Simple).Select(p => p.peakFunction).ToList()];
            //var groups = new List<PeakFunction[]>();
            //groupIndex = 0;
            //foreach (var pool in pools)
            //{
            //    pool.Sort();
            //    for (int i = 0, start = 0; i < pool.Count; i++)
            //    {
            //        pool[i].GroupIndex = groupIndex;
            //        bool last = i == pool.Count - 1 || pool[i].X + pool[i].range <= pool[i + 1].X - pool[i + 1].range; //次のピークと探索範囲が重ならなければ、ここでグループを閉じる
            //        if (last)
            //        {
            //            groups.Add([.. pool.GetRange(start, i - start + 1)]);
            //            start = i + 1;
            //            groupIndex++;
            //        }
            //    }
            //}
            //PeakFunction[][] pvpTemp = [.. groups];
            var pvpTemp = MakeGroups(checkedCrystals.Select(c => c.Plane.Where(p => p.IsFittingChecked && p.SerchOption != PeakFunctionForm.Simple).Select(p => p.peakFunction))); // 261201Cl 変更

            Parallel.For(0, pvpTemp.Length, i =>
            {
                FittingPeak.FitMultiPeaksThread(TargetProfile.Pt, true, 0, ref pvpTemp[i]);
            });

            #endregion

        }//ピーク分離フィッティングモード終了

        foreach (var c in checkedCrystals)
            foreach (var p in c.Plane)
            {
                if (p.IsFittingChecked)
                {
                    if (p.peakFunction.Success)
                    {
                        if (p.SerchOption != PeakFunctionForm.Simple)
                        {
                            p.XObs = p.peakFunction.X;
                            //p.observedIntensity = p.peakFunction.GetIntegral() / (dp.Profile.Pt[1].X - dp.Profile.Pt[0].X); // 261201Cl 変更前: 点が 1 つ以下だと例外
                            p.observedIntensity = dp.Profile.Pt.Count > 1 ? p.peakFunction.GetIntegral() / (dp.Profile.Pt[1].X - dp.Profile.Pt[0].X) : double.NaN; // 261201Cl 変更
                        }

                        p.dObs = HorizontalAxisConverter.ConvertToD(p.XObs, formMain.HorizontalAxisProperty);

                        if (formMain.HorizontalAxisProperty.AxisMode == HorizontalAxis.Angle)
                        {
                            //if (formMain.HorizontalAxisProperty.TwoThetaUnit == AngleUnitEnum.Degree)
                            //    p.Weight = 1 / Math.Sin(p.XObs / 360 * Math.PI) / Math.Sin(p.XObs / 360 * Math.PI);
                            //else
                            //    p.Weight = 1 / Math.Sin(p.XObs / 2) / Math.Sin(p.XObs / 2);
                            // 261105Cl 変更: θ (rad) を横軸の単位に応じて求める。旧コードは Degree 以外をすべてラジアンとみなしたため、CentiDegree / MilliRadian では重みが sin² の振動する無意味な値になっていた
                            var theta = formMain.HorizontalAxisProperty.TwoThetaUnit switch // 261105Cl 追加
                            {
                                AngleUnitEnum.Degree => p.XObs / 360 * Math.PI, // 261105Cl
                                AngleUnitEnum.CentiDegree => p.XObs / 36000 * Math.PI, // 261105Cl
                                AngleUnitEnum.MilliRadian => p.XObs / 2000, // 261105Cl
                                _ => p.XObs / 2, // 261105Cl Radian
                            };
                            // 261105Cl 変更 (作者判断 T-1、マニュアル「付録 アルゴリズム解説 › 重みの取り方」に合わせる): 重みを 1/sin²θ から 1/sin²2θ にする。
                            //   2θ の誤差 σ_2θ が一定なら、G = 1/d² = 4sin²θ/λ² の誤差は σ_G = |∂G/∂θ|·σ_θ = (4sin2θ/λ²)·σ_2θ/2 ∝ sin2θ なので、重み (誤差の 2 乗の逆数) は 1/sin²2θ。
                            //   旧式 1/sin²θ (上のコメントアウトした行と同じ) は σ_G ∝ sinθ を仮定したことになり、相対的な重みが正しい値の cos²θ 倍 (高角の反射ほど過小) だった。
                            p.Weight = 1 / Math.Sin(2 * theta) / Math.Sin(2 * theta); // 261105Cl
                        }
                        else
                            p.Weight = 1;
                    }
                    else
                    {
                        p.observedIntensity = double.NaN;
                        p.dObs = double.NaN;
                        p.XObs = double.NaN; // 261201Cl 追加: 0 のまま残ると、0 という観測値に見える
                    }
                }
                else
                    p.dObs = double.NaN;
            }


        //formMain.toolStripStatusLabelCalcTime.Text = string.Format(PdiText.CalcTimePeakFitting, sw.ElapsedMilliseconds); //260625Cl 多言語化(旧 $"Calculating Time (Peak Fitting) : {..}ms") // 261202Cl 変更前
        formMain.toolStripStatusLabelCalcTime.Text = dp.Mode == DiffractionProfileMode.Radial ? PdiText.RadialNotUsable // 261202Cl 変更: Radial のときは、当てはめない理由
            : string.Format(PdiText.CalcTimePeakFitting, sw.ElapsedMilliseconds);

        //フィッティング結果を

        //try { FittingDiffraction(); } // 261201Cl 変更前: 失敗すると、前の測定の格子定数の候補が残った (確定できてしまう)
        //catch { }
        CellFit = CellFitKind.Failed; // 261201Cl 変更
        try { FittingDiffraction(); }
        catch { CellFit = CellFitKind.Failed; }
        if (CellFit == CellFitKind.Failed)
        {
            temp_crystal = new Crystal((0, 0, 0, 0, 0, 0), (-1, -1, -1, -1, -1, -1), 0, "", Color.Black) { Volume_err = -1 };
            SetTextBox(temp_crystal);
        }

        refleshTable();

        formMain.Draw();
    }
    #endregion

    /// <summary>261201Cl 追加: 一緒に当てはめるピークの群を作る。分離しないときは 1 本が 1 群、「個々の結晶に対して」なら結晶ごと、「全ての結晶に対して」ならまとめて、探索範囲の重なるものを 1 群にする。
    /// 広い範囲のピークが、離れた 2 本の両方に重なることがあるので、範囲の左端の順に並べ、それまでの右端の最大と比べる。
    /// 共有の FitMultiPeaksThread は、先頭と末尾の 2 本の範囲から使う点を決めるので、左端が最小のものを先頭、右端が最大のものを末尾に置く</summary>
    private PeakFunction[][] MakeGroups(IEnumerable<IEnumerable<PeakFunction>> crystals)
    {
        if (!checkBoxPatternDecomposition.Checked)
            return [.. crystals.SelectMany(c => c).Select(p => new[] { p })];
        var groups = new List<PeakFunction[]>();
        foreach (var pool in radioButtonEachCrystal.Checked ? crystals.Select(c => c.ToList()) : [crystals.SelectMany(c => c).ToList()])
        {
            var sorted = pool.OrderBy(p => p.X - p.range).ToList();
            for (int i = 0, start = 0; i < sorted.Count; i++)
            {
                var right = sorted.Skip(start).Take(i - start + 1).Max(p => p.X + p.range);
                if (i < sorted.Count - 1 && right > sorted[i + 1].X - sorted[i + 1].range) continue; // 次のピークと探索範囲が重なる間は、同じ群
                var group = sorted.GetRange(start, i - start + 1);
                var (first, last) = (group[0], group.MaxBy(p => p.X + p.range));
                var ordered = group.Where(p => p != first && p != last).OrderBy(p => p.X).Prepend(first);
                groups.Add([.. last == first ? ordered : ordered.Append(last)]);
                foreach (var p in group) p.GroupIndex = groups.Count - 1;
                start = i + 1;
            }
        }
        return [.. groups];
    }

    /// <summary>261201Cl 追加: 中心から ±halfWidth (端を含む) の中で、強度が最大の点を探す。有限の点が 2 つの位置に満たない窓と、強度が全部同じ窓では、測れなかったものとして false (peak は NaN)</summary>
    internal static bool TrySimpleMaximum(PointD[] points, double center, double halfWidth, out PointD peak)
    {
        peak = new PointD(double.NaN, double.NaN);
        double min = double.PositiveInfinity, x0 = double.NaN;
        bool twoPositions = false;
        foreach (var q in points)
            if (Math.Abs(q.X - center) <= halfWidth && double.IsFinite(q.Y))
            {
                if (double.IsNaN(x0)) x0 = q.X;
                twoPositions |= q.X != x0;
                min = Math.Min(min, q.Y);
                if (!(peak.Y >= q.Y)) peak = q; // 同じ強度なら先の点 (従来どおり)
            }
        if (twoPositions && peak.Y > min) return true;
        peak = new PointD(double.NaN, double.NaN);
        return false;
    }

    /// <summary>261201Cl 追加: 格子定数の候補が、どう求められたか。Independent = 独立に解けた、IsotropicScale = 解けないので全軸を同じ割合で伸縮した、Failed = 求められなかった</summary>
    internal enum CellFitKind { Failed, Independent, IsotropicScale }
    /// <summary>261201Cl 追加: 直前の Fitting の対象 (別の測定・別の結晶に、前の候補を確定しないため)</summary>
    private DiffractionProfile2 fittedMeasurement;
    private Crystal fittedCrystal;
    private int fittedState;
    /// <summary>261201Cl 追加: 当てはめの結果を左右するもの (曲線の点・チェックした面の位置と条件) の値から作る数。当てはめた後に測定が加工されたかどうかを、これで見分ける</summary>
    private int FittingState()
    {
        var h = new HashCode();
        foreach (var q in formMain.CurrentProfile?.Profile.Pt ?? [])
        {
            h.Add(q.X);
            h.Add(q.Y);
        }
        foreach (var p in formMain.dataSet.DataTableCrystal.CheckedItems.SelectMany(c => c.Plane).Where(p => p.IsFittingChecked))
        {
            h.Add(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p)); // 面の一覧が作り直されると、観測値は初期値に戻る
            h.Add(p.d);
            h.Add(p.SerchOption);
            h.Add(p.SerchRange);
            h.Add(p.FWHM);
        }
        h.Add(formMain.HorizontalAxisProperty); // 波長などが変わると、同じ位置でも d が変わる
        h.Add(SerchRangeFactor);
        h.Add(checkBoxPatternDecomposition.Checked);
        h.Add(radioButtonEachCrystal.Checked);
        return h.ToHashCode();
    }
    private bool IsFittedTarget => ReferenceEquals(fittedCrystal, TargetCrystal) && ReferenceEquals(fittedMeasurement, formMain.CurrentProfile) && fittedState == FittingState();

    /// <summary>261201Cl 追加: 画面が出ていて、測定などが当てはめた後に変わっていれば、当てはめ直す</summary>
    internal void RefitIfChanged()
    {
        if (Visible && TargetCrystal != null && !IsFittedTarget) Fitting();
    }

    /// <summary>261201Cl 追加: 選択中の結晶が、結晶リストでチェックされているか (チェックされていない結晶は当てはめない)</summary>
    internal bool IsTargetChecked => bindingSourceCrystals.Current is DataRowView v && v.Row[0] is true;

    /// <summary>261201Cl 追加: 直前の Fitting の、格子定数の候補 (temp_crystal) の求め方</summary>
    internal CellFitKind CellFit { get; private set; }

    #region 現在のチェック状況と空間群から最小２乗法による格子定数フィッティング
    public void FittingDiffraction()
    {
        //var p = TargetCrystal.Plane.Where(e => e.IsFittingChecked).Where(e => e.SerchOption == PeakFunctionForm.Simple || e.observedIntensity > 0).ToList(); // 261201Cl 変更前
        var p = TargetCrystal.Plane.Where(e => e.IsFittingChecked).Where(e => e.SerchOption == PeakFunctionForm.Simple || e.observedIntensity > 0)
            .Where(e => double.IsFinite(e.dObs) && e.dObs > 0 && double.IsFinite(e.Weight)).ToList(); // 261201Cl 変更: 測れなかった面は使わない

        Matrix<double> Q, A, W, C;
        double a, b, c, alfa, beta, gamma, V;
        double a_err, b_err, c_err, alpha_err, beta_err, gamma_err, V_err;
        a = b = c = alfa = beta = gamma = V = 0;
        a_err = b_err = c_err = alpha_err = beta_err = gamma_err = V_err = -1;
        int column = p.Count;

        Matrix<double> inv;

        //数学的な証明は良くわからんがサンプル数Nで誤差σiと偏差δiとの関係は、

        // N－P = Σ(δi/ σi)^2  かつ  S^2 Wi = 1 / σi^2　だから
        // S^2 = (N-P) / Σ(δi^2 Wi) 
        // σi^2 = 1/Wi/ S^2 = Σ(δi^2 Wi) / Wi / (N-P)
        //S[スケール因子] 
        //N[データ数]
        //P[パラメータ数]
        //δi [i番目のデータの偏差]
        //σi [i番目のデータの誤差]
        //Wi [i番目のデータの重み]
        Matrix<double> AlphaInverse;

        // 261105Cl 追加: 1 次の誤差伝播 σ_f = √(gᵀ·Σ·g)。g = ∂f/∂C (精密化パラメータ C の各成分での偏微分)、Σ = AlphaInverse (C の分散共分散行列)。
        //   非対角成分 (C どうしの共分散) も含める。旧コードは対角成分だけを使い、さらに V_err では偏微分係数を 2 乗しておらず次元が合わなかった。
        static double propagate(Matrix<double> cov, params double[] g)
        {
            var vec = DenseVector.OfArray(g);
            return Math.Sqrt(vec.DotProduct(cov * vec));
        }

        switch (TargetCrystal.Symmetry.CrystalSystemStr)
        {
            case "cubic":
                #region cubic
                Q = new DenseMatrix(column, 1);
                A = new DenseMatrix(column, 1);
                W = new DenseMatrix(column, column);
                for (int i = 0; i < column; i++)
                {
                    Q[i, 0] = p[i].h * p[i].h + p[i].k * p[i].k + p[i].l * p[i].l;
                    A[i, 0] = 1 / p[i].dObs / p[i].dObs;
                    W[i, i] = p[i].Weight;
                }

                if (!(Q.Transpose() * W * Q).TryInverse(out inv))
                    break;
                C = inv * Q.Transpose() * W * A;

                a = b = c = Math.Sqrt(1 / C[0, 0]);
                alfa = beta = gamma = Math.PI / 2;
                V = a * a * a;
                if (p.Count - 1 > 0)//以下は誤差を計算する部分
                {
                    var Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                    double sum = 0;
                    for (int i = 0; i < column; i++)
                        sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                    //本当の重み行列は
                    for (int i = 0; i < column; i++)
                        W[i, i] = p[i].Weight * (p.Count - 1) / sum;
                    if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse))//この行列の対角成分がパラメータCの誤差の２乗になる
                        break;

                    //最後にCの誤差を実格子の誤差に直す
                    a_err = Math.Sqrt(1 / 4.0 / C[0, 0] / C[0, 0] / C[0, 0] * AlphaInverse[0, 0]);

                    //V_err = Math.Sqrt(3) * a * a_err;
                    V_err = 3 * a * a * a_err; // 261105Cl V = a³ なので σ_V = 3a²·σ_a
                }
                break;
            #endregion
            case "tetragonal":
                #region tetragonal
                Q = new DenseMatrix(column, 2);
                A = new DenseMatrix(column, 1);
                W = new DenseMatrix(column, column);
                for (int i = 0; i < column; i++)
                {
                    Q[i, 0] = p[i].h * p[i].h + p[i].k * p[i].k;
                    Q[i, 1] = p[i].l * p[i].l;
                    A[i, 0] = 1 / p[i].dObs / p[i].dObs;
                    W[i, i] = p[i].Weight;
                }
                if (!(Q.Transpose() * W * Q).TryInverse(out inv))
                    break;
                C = inv * Q.Transpose() * W * A;
                a = Math.Sqrt(1 / C[0, 0]);
                b = a;
                c = Math.Sqrt(1 / C[1, 0]);
                alfa = Math.PI / 2;
                beta = Math.PI / 2;
                gamma = Math.PI / 2;
                V = a * a * c;

                if (p.Count - 2 > 0)//以下は誤差を計算する部分
                {
                    var Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                    double sum = 0;
                    for (int i = 0; i < column; i++)
                        sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                    //本当の重み行列は
                    for (int i = 0; i < column; i++)
                        W[i, i] = p[i].Weight * (p.Count - 2) / sum;
                    if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse))//この行列の対角成分がパラメータCの誤差の２乗になる
                        break;

                    //最後にCの誤差を実格子の誤差に直す
                    a_err = Math.Sqrt(1 / 4.0 / C[0, 0] / C[0, 0] / C[0, 0] * AlphaInverse[0, 0]);
                    c_err = Math.Sqrt(1 / 4.0 / C[1, 0] / C[1, 0] / C[1, 0] * AlphaInverse[1, 1]);

                    //V_err = Math.Sqrt(2 * a * c * a_err * a_err + a * a * c_err * c_err);
                    V_err = propagate(AlphaInverse, -V / C[0, 0], -V / 2 / C[1, 0]); // 261105Cl V = a²c = C0^(-1)·C1^(-1/2)
                }
                break;
            #endregion
            case "hexagonal":
                #region hexagonal
                Q = new DenseMatrix(column, 2);
                A = new DenseMatrix(column, 1);
                W = new DenseMatrix(column, column);
                for (int i = 0; i < column; i++)
                {
                    Q[i, 0] = 4.0 / 3.0 * (p[i].h * p[i].h + p[i].k * p[i].k + p[i].h * p[i].k);
                    Q[i, 1] = p[i].l * p[i].l;
                    A[i, 0] = 1 / p[i].dObs / p[i].dObs;
                    W[i, i] = p[i].Weight;
                }
                if (!(Q.Transpose() * W * Q).TryInverse(out inv))
                    break;
                C = inv * Q.Transpose() * W * A;
                a = Math.Sqrt(1 / C[0, 0]);
                b = a;
                c = Math.Sqrt(1 / C[1, 0]);
                alfa = Math.PI / 2;
                beta = Math.PI / 2;
                gamma = Math.PI / 1.5;

                V = a * a * c * Math.Sqrt(3) / 2;

                if (p.Count - 2 > 0)//以下は誤差を計算する部分
                {
                    var Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                    double sum = 0;
                    for (int i = 0; i < column; i++)
                        sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                    //本当の重み行列は
                    for (int i = 0; i < column; i++)
                        W[i, i] = p[i].Weight * (p.Count - 2) / sum;
                    if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse))//この行列の対角成分がパラメータCの誤差の２乗になる
                        break;

                    //最後にCの誤差を実格子の誤差に直す
                    a_err = Math.Sqrt(1 / 4.0 / C[0, 0] / C[0, 0] / C[0, 0] * AlphaInverse[0, 0]);
                    c_err = Math.Sqrt(1 / 4.0 / C[1, 0] / C[1, 0] / C[1, 0] * AlphaInverse[1, 1]);

                    //V_err = Math.Sqrt(2 * a * c * a_err * a_err + a * a * c_err * c_err) * Math.Sqrt(3) / 2; ;
                    V_err = propagate(AlphaInverse, -V / C[0, 0], -V / 2 / C[1, 0]); // 261105Cl V = (√3/2)·a²c = (√3/2)·C0^(-1)·C1^(-1/2)
                }

                break;
            #endregion
            case "trigonal":
                #region trigonal
                // 261105Cl 追加: 菱面体軸の設定 (空間群名に "Rho"。a = b = c, α = β = γ。Crystal.SetAxis と同じ判定) は、六方晶の式ではなく菱面体の観測方程式で精密化する。
                //   旧コードは菱面体指数のまま六方晶の式 4/3(h²+hk+k²), l² に入れていたため、まったく違う格子定数 (c, V は NaN になることも) を返していた。
                //   1/d² = A(h²+k²+l²) + 2B(hk+kl+lh) (A = g*11 = g*22 = g*33, B = g*12 = g*23 = g*31) を C0 = A, C1 = 2B として解き、G = (G*)⁻¹ から
                //   a² = (A+B)/((A−B)(A+2B)), cosα = −B/(A+B), V = 1/((A−B)√(A+2B))。誤差は C の分散共分散行列 (非対角も含む) で 1 次伝播 (∂/∂C1 = ½·∂/∂B)。
                if (TargetCrystal.Symmetry.SpaceGroupHMStr.Contains("Rho", StringComparison.Ordinal)) // 261105Cl 追加
                {
                    Q = new DenseMatrix(column, 2); // 261105Cl
                    A = new DenseMatrix(column, 1); // 261105Cl
                    W = new DenseMatrix(column, column); // 261105Cl
                    for (int i = 0; i < column; i++) // 261105Cl
                    {
                        Q[i, 0] = p[i].h * p[i].h + p[i].k * p[i].k + p[i].l * p[i].l; // 261105Cl
                        Q[i, 1] = p[i].h * p[i].k + p[i].k * p[i].l + p[i].l * p[i].h; // 261105Cl
                        A[i, 0] = 1 / p[i].dObs / p[i].dObs; // 261105Cl
                        W[i, i] = p[i].Weight; // 261105Cl
                    }
                    if (!(Q.Transpose() * W * Q).TryInverse(out inv)) // 261105Cl
                        break; // 261105Cl
                    C = inv * Q.Transpose() * W * A; // 261105Cl
                    double gA = C[0, 0], gB = C[1, 0] / 2; // 261105Cl
                    a = b = c = Math.Sqrt((gA + gB) / (gA - gB) / (gA + 2 * gB)); // 261105Cl
                    alfa = beta = gamma = Math.Acos(-gB / (gA + gB)); // 261105Cl
                    V = 1 / (gA - gB) / Math.Sqrt(gA + 2 * gB); // 261105Cl

                    if (p.Count - 2 > 0)//以下は誤差を計算する部分 261105Cl
                    {
                        var Dev = A - Q * C; // 261105Cl
                        double sum = 0; // 261105Cl
                        for (int i = 0; i < column; i++) // 261105Cl
                            sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight; // 261105Cl
                        for (int i = 0; i < column; i++) // 261105Cl
                            W[i, i] = p[i].Weight * (p.Count - 2) / sum; // 261105Cl
                        if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse)) // 261105Cl
                            break; // 261105Cl
                        a_err = b_err = c_err = propagate(AlphaInverse, a / 2 * (1 / (gA + gB) - 1 / (gA - gB) - 1 / (gA + 2 * gB)), a / 4 * (1 / (gA + gB) + 1 / (gA - gB) - 2 / (gA + 2 * gB))); // 261105Cl
                        alpha_err = beta_err = gamma_err = propagate(AlphaInverse, -gB / (gA + gB) / (gA + gB) / Math.Sin(alfa), gA / 2 / (gA + gB) / (gA + gB) / Math.Sin(alfa)); // 261105Cl
                        V_err = propagate(AlphaInverse, -V * (1 / (gA - gB) + 0.5 / (gA + 2 * gB)), V / 2 * (1 / (gA - gB) - 1 / (gA + 2 * gB))); // 261105Cl
                    }
                    break; // 261105Cl
                }
                // 261105Cl ここから下は従来どおり (六方晶軸の設定)
                Q = new DenseMatrix(column, 2);
                A = new DenseMatrix(column, 1);
                W = new DenseMatrix(column, column);
                for (int i = 0; i < column; i++)
                {
                    Q[i, 0] = 4.0 / 3.0 * (p[i].h * p[i].h + p[i].k * p[i].k + p[i].h * p[i].k);
                    Q[i, 1] = p[i].l * p[i].l;
                    A[i, 0] = 1 / p[i].dObs / p[i].dObs;
                    W[i, i] = p[i].Weight;
                }
                if (!(Q.Transpose() * W * Q).TryInverse(out inv))
                    break;
                C = inv * Q.Transpose() * W * A;
                a = Math.Sqrt(1 / C[0, 0]);
                b = a;
                c = Math.Sqrt(1 / C[1, 0]);
                alfa = Math.PI / 2;
                beta = Math.PI / 2;
                gamma = Math.PI / 1.5;

                V = a * a * c * Math.Sqrt(3) / 2;

                if (p.Count - 2 > 0)//以下は誤差を計算する部分
                {
                    var Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                    double sum = 0;
                    for (int i = 0; i < column; i++)
                        sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                    //本当の重み行列は
                    for (int i = 0; i < column; i++)
                        W[i, i] = p[i].Weight * (p.Count - 2) / sum;
                    if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse))//この行列の対角成分がパラメータCの誤差の２乗になる
                        break;

                    //最後にCの誤差を実格子の誤差に直す
                    a_err = Math.Sqrt(1 / 4.0 / C[0, 0] / C[0, 0] / C[0, 0] * AlphaInverse[0, 0]);
                    c_err = Math.Sqrt(1 / 4.0 / C[1, 0] / C[1, 0] / C[1, 0] * AlphaInverse[1, 1]);

                    //V_err = Math.Sqrt(2 * a * c * a_err * a_err + a * a * c_err * c_err) * Math.Sqrt(3) / 2;
                    V_err = propagate(AlphaInverse, -V / C[0, 0], -V / 2 / C[1, 0]); // 261105Cl V = (√3/2)·a²c = (√3/2)·C0^(-1)·C1^(-1/2)
                }

                break;
            #endregion
            case "orthorhombic":
                #region orthorhombic
                Q = new DenseMatrix(column, 3);
                A = new DenseMatrix(column, 1);
                W = new DenseMatrix(column, column);
                for (int i = 0; i < column; i++)
                {
                    Q[i, 0] = p[i].h * p[i].h;
                    Q[i, 1] = p[i].k * p[i].k;
                    Q[i, 2] = p[i].l * p[i].l;
                    A[i, 0] = 1 / p[i].dObs / p[i].dObs;
                    W[i, i] = p[i].Weight;
                }
                if (!(Q.Transpose() * W * Q).TryInverse(out inv))
                    break;
                C = inv * Q.Transpose() * W * A;
                a = Math.Sqrt(1 / C[0, 0]);
                b = Math.Sqrt(1 / C[1, 0]);
                c = Math.Sqrt(1 / C[2, 0]);
                alfa = Math.PI / 2;
                beta = Math.PI / 2;
                gamma = Math.PI / 2;

                V = a * b * c;

                if (p.Count - 3 > 0)//以下は誤差を計算する部分
                {
                    var Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                    double sum = 0;
                    for (int i = 0; i < column; i++)
                        sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                    //本当の重み行列は
                    for (int i = 0; i < column; i++)
                        W[i, i] = p[i].Weight * (p.Count - 3) / sum;
                    if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse))//この行列の対角成分がパラメータCの誤差の２乗になる
                        break;

                    //最後にCの誤差を実格子の誤差に直す
                    a_err = Math.Sqrt(1 / 4.0 / C[0, 0] / C[0, 0] / C[0, 0] * AlphaInverse[0, 0]);
                    b_err = Math.Sqrt(1 / 4.0 / C[1, 0] / C[1, 0] / C[1, 0] * AlphaInverse[1, 1]);
                    c_err = Math.Sqrt(1 / 4.0 / C[2, 0] / C[2, 0] / C[2, 0] * AlphaInverse[2, 2]);

                    //V_err = Math.Sqrt(b * c * a_err * a_err + c * a * b_err * b_err + a * b * c_err * c_err);
                    V_err = propagate(AlphaInverse, -V / 2 / C[0, 0], -V / 2 / C[1, 0], -V / 2 / C[2, 0]); // 261105Cl V = abc = (C0·C1·C2)^(-1/2)
                }
                break;
            #endregion
            case "monoclinic":
                #region monoclinic
                Q = new DenseMatrix(column, 4);
                A = new DenseMatrix(column, 1);
                W = new DenseMatrix(column, column);
                for (int i = 0; i < column; i++)
                {
                    Q[i, 0] = p[i].h * p[i].h;
                    Q[i, 1] = p[i].k * p[i].k;
                    Q[i, 2] = p[i].l * p[i].l;
                    A[i, 0] = 1 / p[i].dObs / p[i].dObs;
                    W[i, i] = p[i].Weight;
                }
                switch (TargetCrystal.Symmetry.MainAxis)
                {
                    case "a":
                        for (int i = 0; i < column; i++)
                            Q[i, 3] = p[i].k * p[i].l;
                        if (!(Q.Transpose() * W * Q).TryInverse(out inv))
                            break;
                        C = inv * Q.Transpose() * W * A;

                        alfa = Math.Acos(-C[3, 0] / 2 / Math.Sqrt(C[1, 0] * C[2, 0]));
                        a = Math.Sqrt(1 / C[0, 0]);
                        b = Math.Sqrt(1 / C[1, 0]) / Math.Sin(alfa);
                        c = Math.Sqrt(1 / C[2, 0]) / Math.Sin(alfa);

                        V = a * b * c * Math.Sin(alfa);

                        beta = Math.PI / 2;
                        gamma = Math.PI / 2;

                        if (p.Count - 4 > 0)//以下は誤差を計算する部分
                        {
                            var Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                            double sum = 0;
                            for (int i = 0; i < column; i++)
                                sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                            //本当の重み行列は
                            for (int i = 0; i < column; i++)
                                W[i, i] = p[i].Weight * (p.Count - 4) / sum;
                            if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse))//この行列の対角成分がパラメータCの誤差の２乗になる
                                break;

                            //最後にCの誤差を実格子の誤差に直す
                            // 261105Cl 1 次の誤差伝播を C の分散共分散行列 (AlphaInverse、非対角も含む) で行うように変更。D = 4·C1·C2 − C3²: b = 2√C2/√D, c = 2√C1/√D, cosα = −C3/(2√(C1·C2)), V = 2/√(C0·D)。
                            //   旧式は (1) 1 / Math.Sin(alfa) * Math.Sin(alfa) が 1 と評価されて sin² と 1/4 が抜け、(2) unique axis b, c の分岐でも alfa (= π/2) を使って角度の寄与が 0 になり、
                            //   (3) 角度と C の成分を独立として扱い、(4) V_err の係数を 2 乗しておらず次元が合わなかった。
                            double D = 4 * C[1, 0] * C[2, 0] - C[3, 0] * C[3, 0]; // 261105Cl 追加
                            //alpha_err = Math.Sqrt(
                                //C[3, 0] * C[3, 0] / (16 * C[1, 0] * C[1, 0] * C[1, 0] * C[2, 0] - 4 * C[1, 0] * C[1, 0] * C[3, 0] * C[3, 0]) * AlphaInverse[1, 1]
                            //+ C[3, 0] * C[3, 0] / (16 * C[1, 0] * C[2, 0] * C[2, 0] * C[2, 0] - 4 * C[2, 0] * C[2, 0] * C[3, 0] * C[3, 0]) * AlphaInverse[2, 2]
                            //+ 1 / (4 * C[1, 0] * C[2, 0] - C[3, 0] * C[3, 0]) * AlphaInverse[3, 3]
                                //);
                            alpha_err = propagate(AlphaInverse, 0, -C[3, 0] / 2 / C[1, 0] / Math.Sqrt(D), -C[3, 0] / 2 / C[2, 0] / Math.Sqrt(D), 1 / Math.Sqrt(D)); // 261105Cl

                            a_err = Math.Sqrt(1 / 4.0 / C[0, 0] / C[0, 0] / C[0, 0] * AlphaInverse[0, 0]);

                            //b_err = Math.Sqrt(
                                //1 / Math.Sin(alfa) * Math.Sin(alfa) / C[1, 0] / C[1, 0] / C[1, 0] * AlphaInverse[1, 1]
                                //+ 1 / (Math.Tan(alfa) * Math.Tan(alfa) * Math.Sin(alfa) * Math.Sin(alfa) * C[1, 0]) * alpha_err * alpha_err
                                //);
                            b_err = propagate(AlphaInverse, 0, -b * 2 * C[2, 0] / D, -b * C[3, 0] * C[3, 0] / 2 / C[2, 0] / D, b * C[3, 0] / D); // 261105Cl

                            //c_err = Math.Sqrt(
                                //1 / Math.Sin(alfa) * Math.Sin(alfa) / C[2, 0] / C[2, 0] / C[2, 0] * AlphaInverse[2, 2]
                                //+ 1 / (Math.Tan(alfa) * Math.Tan(alfa) * Math.Sin(alfa) * Math.Sin(alfa) * C[2, 0]) * alpha_err * alpha_err
                                //);
                            c_err = propagate(AlphaInverse, 0, -c * C[3, 0] * C[3, 0] / 2 / C[1, 0] / D, -c * 2 * C[1, 0] / D, c * C[3, 0] / D); // 261105Cl

                            //V_err = Math.Sqrt(
                                  //b * c * Math.Sin(alfa) * a_err * a_err
                                //+ c * a * Math.Sin(alfa) * b_err * b_err
                                //+ a * b * Math.Sin(alfa) * c_err * c_err
                                //+ a * b * c * Math.Cos(alfa) * alpha_err * alpha_err
                                //);
                            V_err = propagate(AlphaInverse, -V / 2 / C[0, 0], -2 * V * C[2, 0] / D, -2 * V * C[1, 0] / D, V * C[3, 0] / D); // 261105Cl
                        }


                        break;
                    case "b":
                        for (int i = 0; i < column; i++)
                            Q[i, 3] = p[i].l * p[i].h;

                        if (!(Q.Transpose() * W * Q).TryInverse(out inv))
                            break;
                        C = inv * Q.Transpose() * W * A;

                        beta = Math.Acos(-C[3, 0] / 2 / Math.Sqrt(C[0, 0] * C[2, 0]));
                        a = Math.Sqrt(1 / C[0, 0]) / Math.Sin(beta);
                        b = Math.Sqrt(1 / C[1, 0]);
                        c = Math.Sqrt(1 / C[2, 0]) / Math.Sin(beta);
                        alfa = Math.PI / 2;
                        gamma = Math.PI / 2;

                        V = a * b * c * Math.Sin(beta);

                        if (p.Count - 4 > 0)//以下は誤差を計算する部分
                        {
                            var Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                            double sum = 0;
                            for (int i = 0; i < column; i++)
                                sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                            //本当の重み行列は
                            for (int i = 0; i < column; i++)
                                W[i, i] = p[i].Weight * (p.Count - 4) / sum;
                            if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse))//この行列の対角成分がパラメータCの誤差の２乗になる
                                break;

                            //最後にCの誤差を実格子の誤差に直す
                            // 261105Cl 1 次の誤差伝播を C の分散共分散行列 (AlphaInverse、非対角も含む) で行うように変更。D = 4·C0·C2 − C3²: a = 2√C2/√D, c = 2√C0/√D, cosβ = −C3/(2√(C0·C2)), V = 2/√(C1·D)。
                            //   旧式は (1) 1 / Math.Sin(alfa) * Math.Sin(alfa) が 1 と評価されて sin² と 1/4 が抜け、(2) unique axis b, c の分岐でも alfa (= π/2) を使って角度の寄与が 0 になり、
                            //   (3) 角度と C の成分を独立として扱い、(4) V_err の係数を 2 乗しておらず次元が合わなかった。
                            double D = 4 * C[0, 0] * C[2, 0] - C[3, 0] * C[3, 0]; // 261105Cl 追加
                            //beta_err = Math.Sqrt(
                                //C[3, 0] * C[3, 0] / (16 * C[0, 0] * C[0, 0] * C[0, 0] * C[2, 0] - 4 * C[0, 0] * C[0, 0] * C[3, 0] * C[3, 0]) * AlphaInverse[0, 0]
                            //+ C[3, 0] * C[3, 0] / (16 * C[0, 0] * C[2, 0] * C[2, 0] * C[2, 0] - 4 * C[2, 0] * C[2, 0] * C[3, 0] * C[3, 0]) * AlphaInverse[2, 2]
                            //+ 1 / (4 * C[0, 0] * C[2, 0] - C[3, 0] * C[3, 0]) * AlphaInverse[3, 3]
                                //);
                            beta_err = propagate(AlphaInverse, -C[3, 0] / 2 / C[0, 0] / Math.Sqrt(D), 0, -C[3, 0] / 2 / C[2, 0] / Math.Sqrt(D), 1 / Math.Sqrt(D)); // 261105Cl

                            //a_err = Math.Sqrt(
                                //1 / Math.Sin(alfa) * Math.Sin(alfa) / C[0, 0] / C[0, 0] / C[0, 0] * AlphaInverse[0, 0]
                                //+ 1 / (Math.Tan(alfa) * Math.Tan(alfa) * Math.Sin(alfa) * Math.Sin(alfa) * C[0, 0]) * beta_err * beta_err
                                //);
                            a_err = propagate(AlphaInverse, -a * 2 * C[2, 0] / D, 0, -a * C[3, 0] * C[3, 0] / 2 / C[2, 0] / D, a * C[3, 0] / D); // 261105Cl

                            b_err = Math.Sqrt(1 / 4.0 / C[1, 0] / C[1, 0] / C[1, 0] * AlphaInverse[1, 1]);

                            //c_err = Math.Sqrt(
                                //1 / Math.Sin(alfa) * Math.Sin(alfa) / C[2, 0] / C[2, 0] / C[2, 0] * AlphaInverse[2, 2]
                                //+ 1 / (Math.Tan(alfa) * Math.Tan(alfa) * Math.Sin(alfa) * Math.Sin(alfa) * C[2, 0]) * beta_err * beta_err
                                //);
                            c_err = propagate(AlphaInverse, -c * C[3, 0] * C[3, 0] / 2 / C[0, 0] / D, 0, -c * 2 * C[0, 0] / D, c * C[3, 0] / D); // 261105Cl

                            //V_err = Math.Sqrt(
                                  //b * c * Math.Sin(beta) * a_err * a_err
                                //+ c * a * Math.Sin(beta) * b_err * b_err
                                //+ a * b * Math.Sin(beta) * c_err * c_err
                                //+ a * b * c * Math.Cos(beta) * beta_err * beta_err
                                //);
                            V_err = propagate(AlphaInverse, -2 * V * C[2, 0] / D, -V / 2 / C[1, 0], -2 * V * C[0, 0] / D, V * C[3, 0] / D); // 261105Cl
                        }

                        break;
                    case "c":
                        for (int i = 0; i < column; i++)
                        {
                            Q[i, 3] = p[i].h * p[i].k;
                        }
                        if (!(Q.Transpose() * W * Q).TryInverse(out inv))
                            break;
                        C = inv * Q.Transpose() * W * A;
                        gamma = Math.Acos(-C[3, 0] / 2 / Math.Sqrt(C[0, 0] * C[1, 0]));
                        a = Math.Sqrt(1 / C[0, 0]) / Math.Sin(gamma);
                        b = Math.Sqrt(1 / C[1, 0]) / Math.Sin(gamma);
                        c = Math.Sqrt(1 / C[2, 0]);
                        alfa = Math.PI / 2;
                        beta = Math.PI / 2;

                        V = a * b * c * Math.Sin(gamma);

                        if (p.Count - 4 > 0)//以下は誤差を計算する部分
                        {
                            var Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                            double sum = 0;
                            for (int i = 0; i < column; i++)
                                sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                            //本当の重み行列は
                            for (int i = 0; i < column; i++)
                                W[i, i] = p[i].Weight * (p.Count - 4) / sum;
                            if (!(Q.Transpose() * W * Q).TryInverse(out AlphaInverse))//この行列の対角成分がパラメータCの誤差の２乗になる
                                break;

                            //最後にCの誤差を実格子の誤差に直す
                            // 261105Cl 1 次の誤差伝播を C の分散共分散行列 (AlphaInverse、非対角も含む) で行うように変更。D = 4·C0·C1 − C3²: a = 2√C1/√D, b = 2√C0/√D, cosγ = −C3/(2√(C0·C1)), V = 2/√(C2·D)。
                            //   旧式は (1) 1 / Math.Sin(alfa) * Math.Sin(alfa) が 1 と評価されて sin² と 1/4 が抜け、(2) unique axis b, c の分岐でも alfa (= π/2) を使って角度の寄与が 0 になり、
                            //   (3) 角度と C の成分を独立として扱い、(4) V_err の係数を 2 乗しておらず次元が合わなかった。
                            double D = 4 * C[0, 0] * C[1, 0] - C[3, 0] * C[3, 0]; // 261105Cl 追加
                            //gamma_err = Math.Sqrt(
                                //C[3, 0] * C[3, 0] / (16 * C[0, 0] * C[0, 0] * C[0, 0] * C[1, 0] - 4 * C[0, 0] * C[0, 0] * C[3, 0] * C[3, 0]) * AlphaInverse[0, 0]
                            //+ C[3, 0] * C[3, 0] / (16 * C[0, 0] * C[1, 0] * C[1, 0] * C[1, 0] - 4 * C[1, 0] * C[1, 0] * C[3, 0] * C[3, 0]) * AlphaInverse[1, 1]
                            //+ 1 / (4 * C[0, 0] * C[1, 0] - C[3, 0] * C[3, 0]) * AlphaInverse[3, 3]
                                //);
                            gamma_err = propagate(AlphaInverse, -C[3, 0] / 2 / C[0, 0] / Math.Sqrt(D), -C[3, 0] / 2 / C[1, 0] / Math.Sqrt(D), 0, 1 / Math.Sqrt(D)); // 261105Cl

                            //a_err = Math.Sqrt(
                                //1 / Math.Sin(alfa) * Math.Sin(alfa) / C[0, 0] / C[0, 0] / C[0, 0] * AlphaInverse[0, 0]
                                //+ 1 / (Math.Tan(alfa) * Math.Tan(alfa) * Math.Sin(alfa) * Math.Sin(alfa) * C[0, 0]) * gamma_err * gamma_err
                                //);
                            a_err = propagate(AlphaInverse, -a * 2 * C[1, 0] / D, -a * C[3, 0] * C[3, 0] / 2 / C[1, 0] / D, 0, a * C[3, 0] / D); // 261105Cl

                            //b_err = Math.Sqrt(
                                //1 / Math.Sin(alfa) * Math.Sin(alfa) / C[1, 0] / C[1, 0] / C[1, 0] * AlphaInverse[1, 1]
                                //+ 1 / (Math.Tan(alfa) * Math.Tan(alfa) * Math.Sin(alfa) * Math.Sin(alfa) * C[1, 0]) * gamma_err * gamma_err
                                //);
                            b_err = propagate(AlphaInverse, -b * C[3, 0] * C[3, 0] / 2 / C[0, 0] / D, -b * 2 * C[0, 0] / D, 0, b * C[3, 0] / D); // 261105Cl

                            c_err = Math.Sqrt(1 / 4.0 / C[2, 0] / C[2, 0] / C[2, 0] * AlphaInverse[2, 2]);

                            //V_err = Math.Sqrt(
                                  //b * c * Math.Sin(gamma) * a_err * a_err
                                //+ c * a * Math.Sin(gamma) * b_err * b_err
                                //+ a * b * Math.Sin(gamma) * c_err * c_err
                                //+ a * b * c * Math.Cos(gamma) * gamma_err * gamma_err
                                //);
                            V_err = propagate(AlphaInverse, -2 * V * C[1, 0] / D, -2 * V * C[0, 0] / D, -V / 2 / C[2, 0], V * C[3, 0] / D); // 261105Cl
                        }

                        break;
                }
                break;
            #endregion
            case "triclinic":
                #region triclinic

                var constants = CrystalGeometry.GetErrorTriclinic([.. p]);
                if (constants.Length != 0)
                {
                    a = constants[0];
                    b = constants[1];
                    c = constants[2];
                    alfa = constants[3];
                    beta = constants[4];
                    gamma = constants[5];
                    V = constants[6];
                    a_err = constants[7];
                    b_err = constants[8];
                    c_err = constants[9];
                    alpha_err = constants[10];
                    beta_err = constants[11];
                    gamma_err = constants[12];
                    V_err = constants[13];
                }
                /*
                Q = new Matrix(column, 6);
                A = new Matrix(column, 1);
                W = new Matrix(column, column);
                for (int i = 0; i < column; i++)
                {
                    Q[i, 0] = p[i].h * p[i].h;
                    Q[i, 1] = p[i].k * p[i].k;
                    Q[i, 2] = p[i].l * p[i].l;
                    Q[i, 3] = p[i].k * p[i].l;
                    Q[i, 4] = p[i].l * p[i].h;
                    Q[i, 5] = p[i].h * p[i].k;
                    A[i, 0] = 1 / p[i].dObs / p[i].dObs;
                    W[i, i] = p[i].Weight;
                }
                C = (Q.Trans() * W * Q).Inv() * Q.Trans() * W * A;
                if (C.E.GetLength(0) == 0 || double.IsNaN(C[0,0])) break;

                double _A = C[0, 0], _B = C[1, 0], _C = C[2, 0], _U = C[3, 0], _V = C[4, 0], _W = C[5, 0];

                double a_star = Math.Sqrt(_A);
                double b_star = Math.Sqrt(_B);
                double c_star = Math.Sqrt(_C);
                double CosAlf_star = _U / (2 * b_star * c_star);
                double CosBet_star = _V / (2 * c_star * a_star);
                double CosGam_star = _W / (2 * a_star * b_star);
                double Alf_star = Math.Acos(CosAlf_star);
                double Bet_star = Math.Acos(CosBet_star);
                double Gam_star = Math.Acos(CosGam_star);
                double V_star = a_star * b_star * c_star
                    * Math.Sqrt(1 - CosAlf_star * CosAlf_star - CosBet_star * CosBet_star - CosGam_star * CosGam_star + 2 * CosAlf_star * CosBet_star * CosGam_star);

                

                V_star = Math.Sqrt(4 * _A * _B * _C - _A * _U * _U - _B * _V * _V - _C * _W * _W + _U * _V * _W)/2;
                V = 1 / V_star;

              //  a = b_star * c_star * Math.Sin(Alf_star) / V_star;
                a = Math.Sqrt(4 * _B * _C - _U * _U) / V_star / 2;
                //b = c_star * a_star * Math.Sin(Bet_star) / V_star;
                b = Math.Sqrt(4 * _C * _A - _V * _V) / V_star / 2;
                //c = a_star * b_star * Math.Sin(Gam_star) / V_star;
                c = Math.Sqrt(4 * _A * _B - _W * _W) / V_star / 2;
                alfa = Math.Asin(a_star / b / c / V_star);
                //alfa = Math.Asin(V_star*4/(4 * _C * _A - _V * _V) /   (4 * _A * _B - _W * _W)     );
                beta = Math.Asin(b_star / c / a / V_star);
                gamma = Math.Asin(c_star / a / b / V_star);

                if (p.Count - 6 > 0)//以下は誤差を計算する部分
                {
                    Matrix Dev = A - Q * C;//偏差を縦成分にとったベクトル Devの成分の２乗和が ピーク数 - パラメータ数になるはず
                    double sum = 0;
                    for (int i = 0; i < column; i++)
                        sum += Dev[i, 0] * Dev[i, 0] * p[i].Weight;
                    //本当の重み行列は
                    for (int i = 0; i < column; i++)
                        W[i, i] = p[i].Weight * (p.Count - 6) / sum;
                    Matrix AlphaInverse = (Q.Trans() * W * Q).Inv();//この行列の対角成分がパラメータCの誤差の２乗になる

                    double _Av = AlphaInverse[0, 0], _Bv = AlphaInverse[1, 1], _Cv = AlphaInverse[2, 2], _Uv = AlphaInverse[3, 3], _Vv = AlphaInverse[4, 4], _Wv = AlphaInverse[5, 5];

                    //最後にCの誤差を実格子の誤差に直す
                    double a_star_err = Math.Sqrt(_Av / 4.0 / _A);// a* = _A^1/2   =>  　σ(a*)^2 =  ( σ(A)^2 /2/_A) 
                    double b_star_err = Math.Sqrt(_Bv / 4.0 / _B);
                    double c_star_err = Math.Sqrt(_Cv / 4.0 / _C );

                    double CosAlf_star_err = Math.Sqrt(
                          _Uv / (b_star * c_star) / (b_star * c_star)
                    + _U * _U / (b_star * b_star * c_star) / (b_star * b_star * c_star) * b_star_err * b_star_err
                    + _U * _U / (b_star * c_star * c_star) / (b_star * c_star * c_star) * c_star_err * c_star_err
                    );

                    double CosBet_star_err = Math.Sqrt(
                          _Vv / (c_star * a_star) / (c_star * a_star) 
                    + _V * _V / (c_star * c_star * a_star) / (c_star * c_star * a_star) * c_star_err * c_star_err
                    + _V * _V / (c_star * a_star * a_star) / (c_star * a_star * a_star) * a_star_err * a_star_err
                    );

                    double CosGam_star_err = Math.Sqrt(
                          _Wv / (a_star * b_star) / (a_star * b_star)
                    + _W * _W / (a_star * a_star * b_star) / (a_star * a_star * b_star) * a_star_err * a_star_err
                    + _W * _W / (a_star * b_star * b_star) / (a_star * b_star * b_star) * b_star_err * b_star_err
                    );

                    double Alf_star_err = 1 / Math.Sqrt(1 - CosAlf_star * CosAlf_star) * CosAlf_star_err;
                    double Bet_star_err = 1 / Math.Sqrt(1 - CosBet_star * CosBet_star) * CosBet_star_err;
                    double Gam_star_err = 1 / Math.Sqrt(1 - CosGam_star * CosGam_star) * CosGam_star_err;

                    double aa = a_star * a_star;
                    double bb = b_star * b_star;
                    double cc = c_star * c_star;
                    double CosAA = CosAlf_star * CosAlf_star;
                    double CosBB = CosBet_star * CosBet_star;
                    double CosGG = CosGam_star * CosGam_star;

                    double CosABG = CosAlf_star * CosBet_star * CosGam_star;
                    double VV = V_star * V_star;
                    double V_star_err = Math.Sqrt(
                        +bb * cc * (1 - CosAA - CosBB - CosGG + 2 * CosABG) * a_star_err * a_star_err
                        + aa * cc * (1 - CosAA - CosBB - CosGG + 2 * CosABG) * b_star_err * b_star_err
                        + bb * aa * (1 - CosAA - CosBB - CosGG + 2 * CosABG) * c_star_err * c_star_err

                        + aa * bb * cc * (CosAlf_star - CosBet_star * CosGam_star) * (CosAlf_star - CosBet_star * CosGam_star)
                        / (1 - CosAA - CosBB - CosGG + 2 * CosABG) * CosAlf_star_err * CosAlf_star_err

                        + aa * bb * cc * (CosBet_star - CosAlf_star * CosGam_star) * (CosBet_star - CosAlf_star * CosGam_star)
                        / (1 - CosAA - CosBB - CosGG + 2 * CosABG) * CosBet_star_err * CosBet_star_err

                        + aa * bb * cc * (CosGam_star - CosBet_star * CosAlf_star) * (CosGam_star - CosBet_star * CosAlf_star)
                        / (1 - CosAA - CosBB - CosGG + 2 * CosABG) * CosAlf_star_err * CosAlf_star_err
                    );
                    double SinAA = Math.Sin(Alf_star) * Math.Sin(Alf_star);
                    double SinBB = Math.Sin(Bet_star) * Math.Sin(Bet_star);
                    double SinGG = Math.Sin(Gam_star) * Math.Sin(Gam_star);

                    //ここより下の式は多分、間違い
                    a_err = Math.Sqrt(
                        cc * SinAA / VV * b_star_err * b_star_err
                       + bb * SinAA / VV * c_star_err * c_star_err
                       + bb * cc * CosAA / VV * Alf_star_err * Alf_star_err
                       + bb * cc * SinAA / VV / VV * V_star_err * V_star_err
                    );

                    b_err = Math.Sqrt(
                        cc * SinBB / VV * a_star_err * a_star_err
                       + aa * SinBB / VV * c_star_err * c_star_err
                       + aa * cc * CosBB / VV * Bet_star_err * Bet_star_err
                       + aa * cc * SinBB / VV / VV * V_star_err * V_star_err
                    );

                    c_err = Math.Sqrt(
                        cc * SinGG / VV * a_star_err * a_star_err
                       + aa * SinGG / VV * c_star_err * c_star_err
                       + aa * cc * CosGG / VV * Gam_star_err * Gam_star_err
                       + aa * cc * SinGG / VV / VV * V_star_err * V_star_err
                    );

                    //ここより下の式は、間違い
                    alpha_err = Math.Sqrt(
                        1 / (b * b * c * c * VV - aa) * a_star_err * a_star_err
                    + aa / (b * b * b * b * c * c * VV - b * b * aa) * b_err * b_err
                    + aa / (b * b * c * c * c * c * VV - c * c * aa) * c_err * c_err
                    + aa / (b * b * c * c * VV - aa) / VV * V_star_err * V_star_err);

                    beta_err = Math.Sqrt(
                        1 / (a * a * c * c * VV - aa) * a_star_err * a_star_err
                    + bb / (a * a * a * a * c * c * VV - a * a * bb) * a_err * a_err
                    + bb / (a * a * c * c * c * c * VV - c * c * bb) * c_err * c_err
                    + bb / (a * a * c * c * VV - aa) / VV * V_star_err * V_star_err);

                    gamma_err = Math.Sqrt(
                        1 / (b * b * a * a * VV - aa) * a_star_err * a_star_err
                    + cc / (b * b * b * b * a * a * VV - b * b * cc) * b_err * b_err
                    + cc / (b * b * a * a * a * a * VV - a * a * cc) * a_err * a_err
                    + cc / (b * b * a * a * VV - aa) / VV * V_star_err * V_star_err);

                    V_err = V_star_err / V_star / V_star;
                }

                if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alfa)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                    && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alfa) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alfa))) < 0.0000000001
                    && Math.Abs(CosGam_star - (Math.Cos(alfa) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alfa) * Math.Sin(beta))) < 0.0000000001)
                {

                }
                else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alfa)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                    && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alfa) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alfa))) < 0.0000000001
                    && Math.Abs(CosGam_star - (-Math.Cos(alfa) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alfa) * Math.Sin(beta))) < 0.0000000001)
                {
                    alfa = Math.PI - alfa;
                }
                else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alfa)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                    && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alfa) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alfa))) < 0.0000000001
                    && Math.Abs(CosGam_star - (-Math.Cos(alfa) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alfa) * Math.Sin(beta))) < 0.0000000001)
                {
                    beta = Math.PI - beta;
                }
                else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alfa)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                    && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alfa) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alfa))) < 0.0000000001
                    && Math.Abs(CosGam_star - (Math.Cos(alfa) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alfa) * Math.Sin(beta))) < 0.0000000001)
                {
                    gamma = Math.PI - gamma;
                }
                else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alfa)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                    && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alfa) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alfa))) < 0.0000000001
                    && Math.Abs(CosGam_star - (-Math.Cos(alfa) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alfa) * Math.Sin(beta))) < 0.0000000001)
                {
                    beta = Math.PI - beta; gamma = Math.PI - gamma;
                }
                else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alfa)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                    && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alfa) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alfa))) < 0.0000000001
                    && Math.Abs(CosGam_star - (-Math.Cos(alfa) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alfa) * Math.Sin(beta))) < 0.0000000001)
                {
                    alfa = Math.PI - alfa; gamma = Math.PI - gamma;
                }
                else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alfa)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                    && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alfa) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alfa))) < 0.0000000001
                    && Math.Abs(CosGam_star - (Math.Cos(alfa) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alfa) * Math.Sin(beta))) < 0.0000000001)
                {
                    alfa = Math.PI - alfa; beta = Math.PI - beta;
                }
                else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alfa)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                    && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alfa) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alfa))) < 0.0000000001
                    && Math.Abs(CosGam_star - (Math.Cos(alfa) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alfa) * Math.Sin(beta))) < 0.0000000001)
                {
                    alfa = Math.PI - alfa; beta = Math.PI - beta; gamma = Math.PI - gamma;
                }*/
                break;
                #endregion
        }

        //解けなかった場合は、格子定数を定数倍したものを求める 2020/10/16
        var kind = a != 0 ? CellFitKind.Independent : p.Count > 0 ? CellFitKind.IsotropicScale : CellFitKind.Failed; // 261201Cl 追加
        if (a == 0 && p.Count > 0)
        {
            double coeff = p.Sum(e => e.Weight * e.d * e.dObs) / p.Sum(e => e.Weight * e.d * e.d);
            a = coeff * TargetCrystal.A;
            b = coeff * TargetCrystal.B;
            c = coeff * TargetCrystal.C;
            alfa = TargetCrystal.Alpha;
            beta = TargetCrystal.Beta;
            gamma = TargetCrystal.Gamma;
        }

        temp_crystal = new Crystal((a, b, c, alfa, beta, gamma), (a_err, b_err, c_err, alpha_err, beta_err, gamma_err), 0, "", Color.Black);
        temp_crystal.Volume_err = V_err;
        if (new[] { a, b, c, alfa, beta, gamma, temp_crystal.Volume }.Any(v => !(double.IsFinite(v) && v > 0))) kind = CellFitKind.Failed; // 261201Cl 追加
        CellFit = kind; // 261201Cl 追加
        SetTextBox(temp_crystal);
    }
    #endregion

    # region Confirmを押したときの動作
    private void buttonConfirm_Click(object sender, EventArgs e) => Confirm(true);

    public void Confirm(bool copy = true)
    {
        if (double.IsNaN(temp_crystal.Volume) || double.IsInfinity(temp_crystal.Volume) || temp_crystal.Volume == 0)
            return;
        if (!IsFittedTarget) Fitting(); // 261201Cl 追加: この画面を隠している間に測定や結晶を替えたときは、いまの対象に当てはめ直す
        if (CellFit == CellFitKind.Failed || !IsFittedTarget || !IsTargetChecked) return; // 261201Cl 追加

        TargetCrystal.A = temp_crystal.A;
        TargetCrystal.B = temp_crystal.B;
        TargetCrystal.C = temp_crystal.C;
        TargetCrystal.A_err = temp_crystal.A_err;
        TargetCrystal.B_err = temp_crystal.B_err;
        TargetCrystal.C_err = temp_crystal.C_err;

        TargetCrystal.Alpha = temp_crystal.Alpha;
        TargetCrystal.Beta = temp_crystal.Beta;
        TargetCrystal.Gamma = temp_crystal.Gamma;
        TargetCrystal.Alpha_err = temp_crystal.Alpha_err;
        TargetCrystal.Beta_err = temp_crystal.Beta_err;
        TargetCrystal.Gamma_err = temp_crystal.Gamma_err;

        TargetCrystal.SetAxis();
        TargetCrystal.Volume_err = temp_crystal.Volume_err;
        formMain.ChangeCrystalFromFitting();
        if (copy)
            CopyClipboard();
    }
    #endregion

    #region 最適格子定数をクリップボードコピー
    //private void buttonCopyClipboard_Click(object sender, EventArgs e) => CopyClipboard(); // 261201Cl 変更前
    private void buttonCopyClipboard_Click(object sender, EventArgs e) // 261201Cl 変更: 前の測定の格子定数をコピーしない
    {
        RefitIfChanged();
        if (IsFittedTarget && IsTargetChecked) CopyClipboard();
    }

    public void CopyClipboard()
    {
        //クリップボードに転送
        var sb = new StringBuilder();
        if (textBoxA.Text != "0.000000")
        {
            // 260712Cl 記法近代化: + 連結 → 文字列補間
            sb.Append($"{textBoxA.Text}\t{textBoxA_err.Text}\t");
            sb.Append($"{textBoxB.Text}\t{textBoxB_err.Text}\t");
            sb.Append($"{textBoxC.Text}\t{textBoxC_err.Text}\t");
            sb.Append($"{textBoxAlpha.Text}\t{textBoxAlpha_err.Text}\t");
            sb.Append($"{textBoxBeta.Text}\t{textBoxBeta_err.Text}\t");
            sb.Append($"{textBoxGamma.Text}\t{textBoxGamma_err.Text}\t");
            sb.Append($"{textBoxV.Text}\t{textBoxV_err.Text}\t");
            try { Clipboard.SetDataObject(sb.ToString(), true); }
            catch { }
        }
    }
    #endregion

    #region dataGridViewPlanes関連のイベント

    /// <summary>
    /// 現在選択されている結晶の面をdataGridViewPlaneListに加える
    /// </summary>
    /// <param name="IsTargetCrystalChanged">
    /// ターゲットが変更された場合はTrue　このときはdataGridViewを全消去したあと、加える
    /// </param>
    public void SetPlanes(bool IsTargetCrystalChanged)
    {
        if (bindingSourceCrystals.Count is 0 || !(bool)((DataRowView)bindingSourceCrystals.Current).Row[0]) //260317Cl == 0 → is 0
        {
            dataSet.DataTablePeakFitting.Clear();
            return;
        }
        IsCheckedListBoxSelectIndexChangeEventSkip = true;

        if (IsTargetCrystalChanged)
        {
            dataSet.DataTablePeakFitting.Clear();
            foreach (var p in TargetCrystal.Plane)
                dataSet.DataTablePeakFitting.Add(p);
        }
        else
        {
            if (TargetCrystal.FlexibleMode) //flexモードの時
            {
                for (int i = 0; i < TargetCrystal.Plane.Count; i++)
                {
                    if (dataSet.DataTablePeakFitting.Rows.Count >= i + 1)
                        dataSet.DataTablePeakFitting.Replace(i, TargetCrystal.Plane[i]);
                    else
                        dataSet.DataTablePeakFitting.Add(TargetCrystal.Plane[i]);
                }
                while (dataSet.DataTablePeakFitting.Rows.Count > TargetCrystal.Plane.Count)
                    dataSet.DataTablePeakFitting.RemoveAt(dataSet.DataTablePeakFitting.Rows.Count - 1);

            }
            else//通常結晶モードの時
            {
                //まず、チェックされている面指数をリストアップする
                //List<string> checkedItems = []; //260317Cl new List<string>() → []
                HashSet<string> checkedItems = []; // 261111Cl 変更: 面ごとの Contains を O(1) に (List.Contains と同じく序数比較・null 可)
                for (int i = 0; i < dataSet.DataTablePeakFitting.Rows.Count; i++)
                {
                    var r = dataSet.DataTablePeakFitting.GetRow(i);
                    if (r.Check)
                        checkedItems.Add(r.HKL);
                }

                for (int i = 0; i < TargetCrystal.Plane.Count; i++)
                {
                    if (dataSet.DataTablePeakFitting.Rows.Count >= i + 1)
                    {
                        //チェックされている面指数かどうかを判定して、IsFittingCheckedに反映させる
                        TargetCrystal.Plane[i].IsFittingChecked = checkedItems.Contains(TargetCrystal.Plane[i].strHKL); //260712Cl Any(ラムダ) → Contains
                        dataSet.DataTablePeakFitting.Replace(i, TargetCrystal.Plane[i]);
                    }
                    else
                        dataSet.DataTablePeakFitting.Add(TargetCrystal.Plane[i]);
                }
                while (dataSet.DataTablePeakFitting.Rows.Count > TargetCrystal.Plane.Count)
                    dataSet.DataTablePeakFitting.RemoveAt(dataSet.DataTablePeakFitting.Rows.Count - 1);
                Application.DoEvents();

            }
        }
        IsCheckedListBoxSelectIndexChangeEventSkip = false;
    }

    /// <summary>261201Cl 追加: 面の一覧の表を、結晶の面の状態 (チェック・探索の条件・観測値) に合わせる (面の数は変えない)</summary>
    internal void SyncPlaneTable()
    {
        IsCheckedListBoxSelectIndexChangeEventSkip = true;
        for (int i = 0; i < TargetCrystal.Plane.Count && i < dataSet.DataTablePeakFitting.Rows.Count; i++)
            dataSet.DataTablePeakFitting.Replace(i, TargetCrystal.Plane[i]);
        IsCheckedListBoxSelectIndexChangeEventSkip = false;
    }

    private void refleshTable()
    {
        dataGridViewPlaneList.DataSource = null;
        dataSet.DataTablePeakFitting.Refresh();
        dataGridViewPlaneList.DataSource = bindingSourcePlanes;
    }
    private void dataGridViewPlanes_CellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        try
        {
            if (e.ColumnIndex == 0 && e.RowIndex >= 0)
            {
                var view = (DataGridView)sender;
                if (e.ColumnIndex < view.ColumnCount && e.RowIndex < view.RowCount)
                {
                    var editedFormattedValue = view[e.ColumnIndex, e.RowIndex].EditedFormattedValue;
                    if (editedFormattedValue is bool flag) //260712Cl 冗長なnullチェック削除
                    {
                        TargetCrystal.Plane[e.RowIndex].IsFittingChecked = flag;
                        Fitting();
                    }
                }
            }
                dataGridViewPlaneList_SelectionChanged(sender, EventArgs.Empty); //260712Cl new object()/new EventArgs() → sender/EventArgs.Empty
        }

        catch { }
    }

    public void dataGridViewPlaneList_SelectionChanged(object sender, EventArgs e)
    {
        if (IsCheckedListBoxSelectIndexChangeEventSkip || TargetCrystal == null) return;
        if (bindingSourcePlanes.Position >= 0)
        {
            var n = bindingSourcePlanes.Position;
            formMain.SelectedPlaneIndex = n;
            if (TargetCrystal.Plane.Count <= n)
                return;
            formMain.Draw();
            IsRadioButtonChangeEventSkip = true;
            switch (TargetCrystal.Plane[n].SerchOption)
            {
                case PeakFunctionForm.Simple: radioButtonSimple.Checked = true; break;
                case PeakFunctionForm.PseudoVoigt: radioButtonPseudoVoigt.Checked = true; break;
                case PeakFunctionForm.Peason: radioButtonSymmetricPearson.Checked = true; break;
                case PeakFunctionForm.SplitPearson: radioButtonSplitPearson.Checked = true; break;
                case PeakFunctionForm.SplitPseudoVoigt: radioButtonSplitPseudoVoigt.Checked = true; break;
            }
            IsRadioButtonChangeEventSkip = false;

            IsSkipChangeEvent = true;
            numericBoxSearchRange.Value = TargetCrystal.Plane[n].SerchRange * SerchRangeFactor;
            numericBoxInitialFWHM.Value = TargetCrystal.Plane[n].FWHM * SerchRangeFactor;
            IsSkipChangeEvent = false;
        }
    }
    #endregion

    #region dataGridViewCrystalsのイベント (formMainに転送)
    private void dataGridViewCrystals_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e) => formMain.dataGridViewCrystals_CellMouseClick(sender, e);
    private void dataGridViewCrystals_KeyDown(object sender, KeyEventArgs e) => formMain.dataGridViewCrystals_KeyDown(sender, e);
    #endregion 

    #region 最適格子定数の設定
    private void SetTextBox(Crystal c)
    {
        OptimizedCellConstants = (c.A, c.B, c.C, c.Alpha, c.Beta, c.Gamma, c.Volume);
        OptimizedCellConstants_Err = (c.A_err, c.B_err, c.C_err, c.Alpha_err, c.Beta_err, c.Gamma_err, c.Volume_err);

        textBoxA.Text = (c.A * 10).ToString("f6");
        textBoxB.Text = (c.B * 10).ToString("f6");
        textBoxC.Text = (c.C * 10).ToString("f6");
        textBoxAlpha.Text = (c.Alpha * 180 / Math.PI).ToString("f5");
        textBoxBeta.Text = (c.Beta * 180 / Math.PI).ToString("f5");
        textBoxGamma.Text = (c.Gamma * 180 / Math.PI).ToString("f5");

        textBoxA_err.Text = (c.A_err > -1) ? (c.A_err * 10).ToString("f6") : "NA";
        textBoxB_err.Text = (c.B_err > -1) ? (c.B_err * 10).ToString("f6") : "NA";
        textBoxC_err.Text = (c.C_err > -1) ? (c.C_err * 10).ToString("f6") : "NA";
        textBoxAlpha_err.Text = (c.Alpha_err > -1) ? (c.Alpha_err * 180 / Math.PI).ToString("f5") : "NA";
        textBoxBeta_err.Text = (c.Beta_err > -1) ? (c.Beta_err * 180 / Math.PI).ToString("f5") : "NA";
        textBoxGamma_err.Text = (c.Gamma_err > -1) ? (c.Gamma_err * 180 / Math.PI).ToString("f5") : "NA";

        textBoxV.Text = (c.Volume * 1000).ToString("f6");
        textBoxV_err.Text = (c.Volume_err > -1) ? (c.Volume_err * 1000).ToString("f6") : "NA";
    }

    private void textBoxA_TextChanged(object sender, System.EventArgs e)
    {
        buttonConfirm.Enabled = buttonCopyCellConstantsToClipboard.Enabled = temp_crystal.A > 0;

        buttonResetTakeoffAngle.Enabled = temp_crystal.A > 0;
    }
    #endregion

    #region ピーク関数、半値幅、検索範囲などの設定
    private void radioButton_CheckedChanged(object sender, EventArgs e)
    {
        if (IsRadioButtonChangeEventSkip) return;
        if (dataGridViewCrystals.RowCount > 0 && dataGridViewCrystals.SelectedRows[0].Index > -1 && ((System.Windows.Forms.RadioButton)sender).Checked)
        {
            int n = dataGridViewPlaneList.SelectedRows[0].Index;
            if (radioButtonSimple.Checked)
                TargetCrystal.Plane[n].SerchOption = TargetCrystal.Plane[n].peakFunction.Option = PeakFunctionForm.Simple;
            else if (radioButtonPseudoVoigt.Checked)
                TargetCrystal.Plane[n].SerchOption = TargetCrystal.Plane[n].peakFunction.Option = PeakFunctionForm.PseudoVoigt;
            else if (radioButtonSymmetricPearson.Checked)
                TargetCrystal.Plane[n].SerchOption = TargetCrystal.Plane[n].peakFunction.Option = PeakFunctionForm.Peason;
            else if (radioButtonSplitPseudoVoigt.Checked)
                TargetCrystal.Plane[n].SerchOption = TargetCrystal.Plane[n].peakFunction.Option = PeakFunctionForm.SplitPseudoVoigt;
            else if (radioButtonSplitPearson.Checked)
                TargetCrystal.Plane[n].SerchOption = TargetCrystal.Plane[n].peakFunction.Option = PeakFunctionForm.SplitPearson;

            Fitting();
            IsCheckedListBoxSelectIndexChangeEventSkip = true;
            dataGridViewPlaneList.Rows[n].Selected = true;
            IsCheckedListBoxSelectIndexChangeEventSkip = false;
            formMain.Draw();
        }
    }

    private void numericUpDownSearchRange_ValueChanged(object sender, EventArgs e)
    {
        if (IsSkipChangeEvent) return;
        if (dataGridViewPlaneList.SelectedRows[0].Index < 0) return;
        int n = dataGridViewPlaneList.SelectedRows[0].Index;
        TargetCrystal.Plane[n].SerchRange = numericBoxSearchRange.Value / SerchRangeFactor;
        if (checkBoxUseInitialFWHM.Checked)
            TargetCrystal.Plane[n].FWHM = numericBoxInitialFWHM.Value / SerchRangeFactor;
        else
            TargetCrystal.Plane[n].FWHM = TargetCrystal.Plane[n].SerchRange / 2.0;

        Fitting();
        IsCheckedListBoxSelectIndexChangeEventSkip = true;
        dataGridViewPlaneList.Rows[n].Selected = true;
        IsCheckedListBoxSelectIndexChangeEventSkip = false;
    }

    private void buttonApplyRangeToAll_Click(object sender, EventArgs e)
    {
        for (int i = 0; i < TargetCrystal.Plane.Count; i++)
            TargetCrystal.Plane[i].SerchRange = numericBoxSearchRange.Value / SerchRangeFactor; //260712Cl 冗長な(double)キャスト削除
        Fitting();
    }

    private void buttonApplyFWHMToAll_Click(object sender, EventArgs e)
    {
        for (int i = 0; i < TargetCrystal.Plane.Count; i++)
            TargetCrystal.Plane[i].FWHM = numericBoxInitialFWHM.Value / SerchRangeFactor;
        Fitting();
    }

    private void buttonApplyFunctionToAll_Click(object sender, EventArgs e)
    {
        PeakFunctionForm form;
        if (radioButtonSimple.Checked)
            form = PeakFunctionForm.Simple;
        else if (radioButtonPseudoVoigt.Checked)
            form = PeakFunctionForm.PseudoVoigt;
        else if (radioButtonSplitPseudoVoigt.Checked)
            form = PeakFunctionForm.SplitPseudoVoigt;
        else if (radioButtonSymmetricPearson.Checked)
            form = PeakFunctionForm.Peason;
        else
            form = PeakFunctionForm.SplitPearson;

        for (int i = 0; i < TargetCrystal.Plane.Count; i++)
            TargetCrystal.Plane[i].SerchOption = form;
        Fitting();
    }
    private void checkBoxPatternDecomposition_CheckedChanged(object sender, EventArgs e)
    {
        flowLayoutPanelPatternDecomposition.Enabled = checkBoxPatternDecomposition.Checked;
        Fitting();
    }

    private void radioButtonEachCrystal_CheckedChanged(object sender, EventArgs e) => Fitting();

    private void checkBoxUseInitialFWHM_CheckedChanged(object sender, EventArgs e)
    {
        panelFWHM.Enabled = checkBoxUseInitialFWHM.Checked;
        numericUpDownSearchRange_ValueChanged(sender, e);
    }

    #endregion

    #region その他イベント
    private void FormFitting_KeyDown(object sender, KeyEventArgs e) => formMain.FormMain_KeyDown(sender, e);
    private void FormFitting_VisibleChanged(object sender, EventArgs e)
    {
        if (TargetCrystal != null)
            buttonClearPeaks.Visible = TargetCrystal.FlexibleMode;

        if (Visible)
        {
            //dataGridViewの色の設定
            for (int i = 0; i < dataGridViewCrystals.Rows.Count; i++)
                dataGridViewCrystals.Rows[i].DefaultCellStyle = formMain.dataGridViewCrystals.Rows[i].DefaultCellStyle;
            SetPlanes(true);
            RefitIfChanged(); // 261201Cl 追加: 隠している間に測定などが変わったとき
        }
    }

    private void NumericBoxEffectiveDigit_ValueChanged(object sender, EventArgs e)
        => dataGridViewPlaneList.DefaultCellStyle.Format = $"g{numericBoxEffectiveDigit.ValueInteger}"; //260712Cl 冗長な.ToString()削除

    private void buttonResetTakeoffAngle_Click(object sender, EventArgs e)
    {
        if (formMain.AxisMode == HorizontalAxis.EnergyXray)
        {
            var dp = (DiffractionProfile2)((DataRowView)formMain.bindingSourceProfile.Current).Row[1];
            //dp.SrcTakeoffAngle = xAxisUserControl.TakeoffAngle;
            formMain.horizontalAxisUserControl_AxisPropertyChanged();
        }
    }
    #endregion

    #region formMainから横軸単位が変更されたとき
    internal void ChangeHorizontalAxis()
    {
        //1.00 nm ~ 1.05 nm を基準とする 

        var val1 = HorizontalAxisConverter.ConvertFromD(1.00, formMain.HorizontalAxisProperty);
        var val2 = HorizontalAxisConverter.ConvertFromD(1.06, formMain.HorizontalAxisProperty);

        // 1.0, 2.0, 5.0 * 10^n　の中で近い数字にする。

        var dif = Math.Abs(val2 - val1) *8;

        int n, x;

        n = (int)Math.Floor(Math.Log10(dif));
        x = (int)Math.Round( dif/Math.Pow(10, n));

        SerchRangeFactor = x*Math.Pow(10, n);

        if (n <3)
        {
            numericBoxSearchRange.DecimalPlaces = 3 - n;
            numericBoxInitialFWHM.DecimalPlaces = 3 - n;
        }
        else
        {
            numericBoxSearchRange.DecimalPlaces = -1;
            numericBoxInitialFWHM.DecimalPlaces = -1;
        }
        SetPlanes(false);
        RefitIfChanged(); // 261201Cl 追加: 面が作り直されていれば (観測値が初期値に戻っている)、当てはめ直す
    }
    #endregion

    #region CellFinderに情報を転送
    private void buttonSendToCellFinder_Click(object sender, EventArgs e)
    {
        // 261124Cl 追加: フィットはチェックした結晶だけを計算するので、チェックを外した結晶の (古い) 実測値は送らない
        if (TargetCrystal == null || !formMain.dataSet.DataTableCrystal.CheckedItems.Contains(TargetCrystal))
            return;
        RefitIfChanged(); // 261201Cl 追加
        if (!IsFittedTarget) return; // 261201Cl 追加

        //formMain.formCellFinder.dataSet1.Tables[0].Rows.Clear(); // 261201Cl 変更前: 送るものが無くても、両方の表を先に消していた (Simple だけのときは、原子位置探索の手入力が消えた)
        //formMain.formAtomicPositionFinder.dataSet.DataTableDiffractionData.Rows.Clear();
        List<object[]> cellRows = [], atomRows = []; // 261201Cl 追加: 先に送る行を作り、1 行以上ある送り先だけを置き換える
        for (int i = 0; i < TargetCrystal.Plane.Count; i++)
        {
            // 261124Cl 変更前: 理論値 d を送っていた (実測のずれが指数付けに現れない)。また前回の正の強度が残ったチェック解除行も送られていた
            //if (TargetCrystal.Plane[i].IsFittingChecked && TargetCrystal.Plane[i].SerchOption == PeakFunctionForm.Simple || TargetCrystal.Plane[i].observedIntensity > 0)
            //{
            //    formMain.formCellFinder.dataSet1.Tables[0].Rows.Add(TargetCrystal.Plane[i].d * 10, "High", true, null, null, null, null, null, TargetCrystal.Plane[i].observedIntensity);
            //    formMain.formAtomicPositionFinder.dataSet.DataTableDiffractionData.Rows.Add(true, TargetCrystal.Plane[i].d * 10, TargetCrystal.Plane[i].observedIntensity);
            //}
            // 261124Cl 変更: 今回チェックされ、フィットで実測 d (nm) が得られた面だけを、実測 d (Å) で送る
            var plane = TargetCrystal.Plane[i];
            if (plane.IsFittingChecked && double.IsFinite(plane.dObs) && plane.dObs > 0)
            {
                //formMain.formCellFinder.dataSet1.Tables[0].Rows.Add(plane.dObs * 10, "High", true, null, null, null, null, null, plane.observedIntensity); // 261201Cl 変更前
                cellRows.Add([plane.dObs * 10, "High", true, null, null, null, null, null, double.IsFinite(plane.observedIntensity) && !formMain.IsLogIntensity ? plane.observedIntensity : 0.0]); // 261201Cl 変更 (Simple の強度は従来どおり 0)
                //formMain.formAtomicPositionFinder.dataSet.DataTableDiffractionData.Rows.Add(true, plane.dObs * 10, plane.observedIntensity); // 261124Cl 変更前
                if (!formMain.IsLogIntensity) // 261201Cl 追加: 対数表示での強度は対数の曲線の面積なので、原子位置探索には送らない
                if (double.IsFinite(plane.observedIntensity) && plane.observedIntensity > 0) // 261124Cl 変更: 原子位置探索には強度が測れた面だけ (Simple モードは強度 0、負の積分強度も除く)
                    //formMain.formAtomicPositionFinder.dataSet.DataTableDiffractionData.Rows.Add(true, plane.dObs * 10, plane.observedIntensity); // 261201Cl 変更前
                    atomRows.Add([true, plane.dObs * 10, plane.observedIntensity]); // 261201Cl 変更
            }
        }
        // 261201Cl 追加
        foreach (var (table, rows) in new (DataTable, List<object[]>)[] { (formMain.formCellFinder.dataSet1.Tables[0], cellRows), (formMain.formAtomicPositionFinder.dataSet.DataTableDiffractionData, atomRows) })
            if (rows.Count > 0)
            {
                table.Rows.Clear();
                foreach (var row in rows)
                    table.Rows.Add(row);
            }
        // dataSet1.Tables[0].Rows.Add(new object[] { numericalTextBox1.Value,comboBoxReliability.Text,true });
    }
    #endregion

    #region RemovePeaks機能

    #region 261201Cl 変更前
    //private void buttonRemovePeaks_Click(object sender, EventArgs e)
    //{
    //    if (TargetCrystal == null || TargetProfile == null) return;
    //
    //    var p = new Profile();
    //    p.Pt.AddRange(TargetProfile.Pt); //260712Cl [.. TargetProfile.Pt] の中間コピーを削除
    //    if (TargetCrystal.Plane != null)
    //        foreach (Plane plane in TargetCrystal.Plane)
    //            if (plane.IsFittingChecked && plane.SerchOption != PeakFunctionForm.Simple)
    //            {
    //                PeakFunction pvp = plane.peakFunction;
    //                pvp.RenewParameter();
    //                double startTheta = plane.XCalc - plane.SerchRange * SerchRangeFactor;
    //                double endTheta = plane.XCalc + plane.SerchRange * SerchRangeFactor;
    //                if (pvp.Hk != 0 && !double.IsNaN(pvp.X))
    //                    for (int k = 0; k < p.Pt.Count && p.Pt[k].X < endTheta; k++)
    //                        if (p.Pt[k].X > startTheta)
    //                            //p.Pt[k].Y  -= pvp.GetValue(p.Pt[k].X, false);
    //                            p.Pt[k] -= new PointD(0, pvp.GetValue(p.Pt[k].X, false));
    //            }
    //
    //    // 261201Cl 追加: 対数表示ではピークを対数の強度に当てはめているので、引いた残りも対数の値。SourceProfile にはリニアの強度を入れる
    //    //   (追加のときに画面の設定で対数に変換されるので、表示は上で引いた残りと同じになる。以前は対数の値をリニアの強度として入れていた)
    //    if (formMain.IsLogIntensity)
    //        for (int k = 0; k < p.Pt.Count; k++)
    //            p.Pt[k] = new PointD(p.Pt[k].X, Math.Pow(10, p.Pt[k].Y));
    //
    //    var output = new DiffractionProfile2
    //    {
    //        SourceProfile = p,
    //        Name = RemovedProfileName,
    //        ColorARGB = formMain.generateRandomColor().ToArgb(),
    //        SrcProperty = formMain.HorizontalAxisProperty
    //    };
    //
    //    formMain.AddProfileToCheckedListBox(output, true, true);
    //}
    #endregion

    // 261201Cl 変更 (作者の決定): 対数表示でも、リニアの強度に当て直して引く
    private void buttonRemovePeaks_Click(object sender, EventArgs e)
    {
        if (TargetCrystal == null || formMain.bindingSourceProfile.Position < 0) return;
        if (TryCreatePeakRemoved((DiffractionProfile2)((DataRowView)formMain.bindingSourceProfile.Current).Row[1], out var output, out var reason))
            formMain.AddProfileToCheckedListBox(output, true, true);
        else
            MessageBox.Show(this, reason, buttonRemovePeaks.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    /// <summary>261201Cl 追加: 点列 (リニアの強度) に、選択中の結晶のチェックされたピークを当てる。重なりの推定には、チェックされた他の結晶のピークも使う。
    /// 画面の当てはめの結果は使わず、変えない。1 本でも当てられないときは、理由を返す (一部だけの結果は作らない)。Simple 法のピークは、最大の位置だけで、Function は null</summary>
    internal bool TryFitLinear(List<PointD> points, HorizontalAxisProperty axis, out List<(Plane Plane, double XCalc, double XObs, PeakFunction Function)> result, out string reason)
    {
        result = [];
        reason = null;
        // 初期値は、画面の当てはめの結果ではなく、面の d と探索の条件から作る
        var seeds = formMain.dataSet.DataTableCrystal.CheckedItems.Select(c => c.Plane.Where(p => p.IsFittingChecked && p.SerchOption != PeakFunctionForm.Simple)
            .Select(p => (Target: ReferenceEquals(c, TargetCrystal), Plane: p, Function: new PeakFunction { X = HorizontalAxisConverter.ConvertFromD(p.d, axis), range = p.SerchRange * SerchRangeFactor, Hk = p.FWHM * SerchRangeFactor, Option = p.SerchOption }))
            .Where(t => t.Target || double.IsFinite(t.Function.X)).ToArray()).ToArray(); // 選択中の結晶のピークは、測定できない位置のものも残し、下で調べる
        var targets = seeds.SelectMany(c => c).Where(t => t.Target).Select(t => (t.Plane, t.Function, XCalc: t.Function.X)).ToArray();
        var targetSet = new HashSet<PeakFunction>(targets.Select(t => t.Function), ReferenceEqualityComparer.Instance);

        var outside = targets.Count(t => !(double.IsFinite(t.XCalc) && t.Function.range > 0 && t.Function.Hk > 0) || points.Count(q => Math.Abs(q.X - t.XCalc) <= t.Function.range) < 3);
        if (outside > 0)
        {
            reason = Crystallography.Localization.Loc(en: $"{outside} of the checked peaks are outside of the measured range.", ja: $"チェックされたピークのうち {outside} 本が、測定の範囲にありません。",
                de: $"{outside} der markierten Reflexe liegen außerhalb des gemessenen Bereichs.", fr: $"{outside} des pics cochés sont hors de la plage mesurée.", es: $"{outside} de los picos marcados están fuera del rango medido.",
                pt: $"{outside} dos picos marcados estão fora da faixa medida.", it: $"{outside} dei picchi spuntati sono fuori dall'intervallo misurato.", ru: $"Отмеченных пиков вне измеренного диапазона: {outside}.",
                zhHans: $"勾选的峰中有 {outside} 个在测量范围之外。", zhHant: $"勾選的峰中有 {outside} 個在量測範圍之外。", ko: $"체크한 피크 중 {outside}개가 측정 범위 밖에 있습니다.");
            return false;
        }

        var groups = MakeGroups(seeds.Select(c => c.Select(t => t.Function))).Where(g => g.Any(targetSet.Contains)).ToArray(); // 選択中の結晶のピークを含む群だけ
        var failed = new bool[groups.Length];
        Parallel.For(0, groups.Length, i =>
        {
            try
            {
                var g = groups[i].ToArray();
                FittingPeak.FitMultiPeaksThread(points, true, 0, ref g);
                failed[i] = !g.Zip(groups[i]).All(t => ReferenceEquals(t.First, t.Second) && t.First.Success && double.IsFinite(t.First.X) && double.IsFinite(t.First.Hk) && t.First.Hk > 0);
            }
            catch { failed[i] = true; }
        });
        var bad = targets.Where(t => groups.Where((_, i) => failed[i]).Any(g => g.Contains(t.Function, ReferenceEqualityComparer.Instance))).ToArray();
        if (bad.Length > 0)
        {
            reason = Crystallography.Localization.Loc(en: $"Some peaks could not be fitted: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}", ja: $"当てはめられないピークがあります: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}",
                de: $"Einige Reflexe konnten nicht angepasst werden: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}", fr: $"Certains pics n'ont pas pu être ajustés : {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}", es: $"Algunos picos no se pudieron ajustar: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}",
                pt: $"Alguns picos não puderam ser ajustados: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}", it: $"Alcuni picchi non sono stati fittati: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}", ru: $"Не удалось подогнать некоторые пики: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}",
                zhHans: $"有些峰无法拟合: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}", zhHant: $"有些峰無法擬合: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}", ko: $"피팅할 수 없는 피크가 있습니다: {string.Join(", ", bad.Take(6).Select(t => $"{t.XCalc:g6}"))}");
            return false;
        }
        result.AddRange(targets.Select(t => (t.Plane, t.XCalc, t.Function.X, t.Function)));

        var array = points.ToArray();
        foreach (var p in TargetCrystal.Plane.Where(p => p.IsFittingChecked && p.SerchOption == PeakFunctionForm.Simple))
            if (HorizontalAxisConverter.ConvertFromD(p.d, axis) is var x && TrySimpleMaximum(array, x, p.SerchRange * SerchRangeFactor, out var peak))
                result.Add((p, x, peak.X, null));
        return true;
    }

    /// <summary>261201Cl 追加: 測定 1 本から、選択中の結晶のチェックされたピーク (Simple を除く) を引いたプロファイルを作る。画面の当てはめの結果は使わず、リニアの強度に当て直す
    /// (重なりの推定には、チェックされた他の結晶のピークも使う)。画面の状態は変えない。作れないときは理由を返す</summary>
    internal bool TryCreatePeakRemoved(DiffractionProfile2 measurement, out DiffractionProfile2 output, out string reason)
    {
        output = null;
        if (measurement.Mode == DiffractionProfileMode.Radial) // 261202Cl 追加: 方位角 χ のプロファイルからは、2θ・d の位置のピークを引かない (結果も同心円積分とされていた)
        {
            reason = PdiText.RadialNotUsable;
            return false;
        }
        var crystals = formMain.dataSet.DataTableCrystal.CheckedItems;
        if (!crystals.Contains(TargetCrystal))
        {
            reason = Crystallography.Localization.Loc(en: "The selected crystal is not checked in the crystal list.", ja: "選択中の結晶が、結晶リストでチェックされていません。",
                de: "Der ausgewählte Kristall ist in der Kristallliste nicht aktiviert.", fr: "Le cristal sélectionné n'est pas coché dans la liste des cristaux.", es: "El cristal seleccionado no está marcado en la lista de cristales.",
                pt: "O cristal selecionado não está marcado na lista de cristais.", it: "Il cristallo selezionato non è spuntato nell'elenco dei cristalli.", ru: "Выбранный кристалл не отмечен в списке кристаллов.",
                zhHans: "所选晶体在晶体列表中未勾选。", zhHant: "所選結晶在結晶清單中未勾選。", ko: "선택한 결정이 결정 목록에서 체크되어 있지 않습니다.");
            return false;
        }
        var axis = formMain.HorizontalAxisProperty;
        if (!LinearProfiles.TryCreate(formMain.dataSet.DataTableProfile.Items, [measurement], axis, out var linear, out reason)) return false;
        var profile = linear[measurement].Profile;

        if (!TryFitLinear(profile.Pt, axis, out var fitted, out reason)) return false;
        var targets = fitted.Where(f => f.Function != null).Select(f => f.Function).ToArray();
        var centers = fitted.Where(f => f.Function != null).ToDictionary(f => f.Function, f => f.XCalc, (IEqualityComparer<PeakFunction>)ReferenceEqualityComparer.Instance);
        if (targets.Length == 0)
        {
            reason = Crystallography.Localization.Loc(en: "No peak to be subtracted is checked (peaks of the Simple method cannot be subtracted).", ja: "引くピークがチェックされていません (Simple 法のピークは引けません)。",
                de: "Kein abzuziehender Reflex ist markiert (Reflexe der Simple-Methode können nicht abgezogen werden).", fr: "Aucun pic à soustraire n'est coché (les pics de la méthode Simple ne peuvent pas être soustraits).", es: "No hay ningún pico marcado para restar (los picos del método Simple no se pueden restar).",
                pt: "Nenhum pico a subtrair está marcado (picos do método Simple não podem ser subtraídos).", it: "Nessun picco da sottrarre è spuntato (i picchi del metodo Simple non possono essere sottratti).", ru: "Не отмечено ни одного пика для вычитания (пики метода Simple вычесть нельзя).",
                zhHans: "没有勾选要扣除的峰 (Simple 法的峰无法扣除)。", zhHant: "沒有勾選要扣除的峰 (Simple 法的峰無法扣除)。", ko: "제거할 피크가 체크되어 있지 않습니다 (Simple 방법의 피크는 제거할 수 없습니다).");
            return false;
        }

        var pt = profile.Pt.ToArray();
        var err = profile.Err != null && profile.Err.Count == pt.Length ? profile.Err.ToArray() : null;
        foreach (var p in targets)
        {
            p.RenewParameter();
            for (int k = 0; k < pt.Length; k++)
                if (pt[k].X > centers[p] - p.range && pt[k].X < centers[p] + p.range)
                {
                    pt[k] = new PointD(pt[k].X, pt[k].Y - p.GetValue(pt[k].X, false));
                    if (err != null) err[k] = new PointD(err[k].X, double.NaN); // 引いた曲線は同じ測定から求めたので、残りの誤差は分からない
                }
        }
        if (!pt.All(q => double.IsFinite(q.Y)))
        {
            reason = Crystallography.Localization.Loc(en: "The result contains values that are not finite.", ja: "引いた結果に、有限でない値があります。",
                de: "Das Ergebnis enthält nicht endliche Werte.", fr: "Le résultat contient des valeurs non finies.", es: "El resultado contiene valores no finitos.",
                pt: "O resultado contém valores não finitos.", it: "Il risultato contiene valori non finiti.", ru: "Результат содержит неконечные значения.",
                zhHans: "结果中含有非有限的值。", zhHant: "結果中含有非有限的值。", ko: "결과에 유한하지 않은 값이 있습니다.");
            return false;
        }
        if (formMain.IsLogIntensity && !pt.Any(q => q.Y > 0))
        {
            reason = Crystallography.Localization.Loc(en: "No positive intensity remains, so the result cannot be shown on the logarithmic axis. Please run this with the linear intensity axis.",
                ja: "引いた残りに正の強度が無く、対数では表示できません。縦軸をリニアにして実行してください。",
                de: "Es bleibt keine positive Intensität übrig, daher kann das Ergebnis nicht logarithmisch dargestellt werden. Bitte mit linearer Intensitätsachse ausführen.", fr: "Il ne reste aucune intensité positive : le résultat ne peut pas être affiché sur l'axe logarithmique. Veuillez utiliser l'axe d'intensité linéaire.", es: "No queda ninguna intensidad positiva, por lo que el resultado no se puede mostrar en el eje logarítmico. Ejecútelo con el eje de intensidad lineal.",
                pt: "Não resta nenhuma intensidade positiva, portanto o resultado não pode ser mostrado no eixo logarítmico. Execute com o eixo de intensidade linear.", it: "Non rimane alcuna intensità positiva, quindi il risultato non può essere mostrato sull'asse logaritmico. Eseguire con l'asse di intensità lineare.", ru: "Положительной интенсивности не осталось, поэтому результат нельзя показать на логарифмической оси. Выполните это с линейной осью интенсивности.",
                zhHans: "没有剩下正的强度，无法用对数显示。请将纵轴设为线性后执行。", zhHant: "沒有剩下正的強度，無法以對數顯示。請將縱軸設為線性後執行。", ko: "양의 강도가 남지 않아 로그 축으로 표시할 수 없습니다. 세로축을 선형으로 하고 실행하십시오.");
            return false;
        }

        // SourceProfile は生のカウント。CPS で計算したときは露出時間を掛けて戻す (表示のときに 1 回だけ割られる)
        var time = linear[measurement].IsCPS && measurement.ExposureTime > 0 ? measurement.ExposureTime : 1;
        var source = new Profile { Pt = [.. pt.Select(q => new PointD(q.X, q.Y * time))] };
        if (err != null) source.Err = [.. err.Select(q => new PointD(q.X, q.Y * time))];
        output = new DiffractionProfile2
        {
            SourceProfile = source,
            Name = RemovedProfileName,
            ColorARGB = formMain.generateRandomColor().ToArgb(),
            SrcProperty = axis,
            ExposureTime = measurement.ExposureTime,
        };
        return true;
    }
    #endregion

    #region Flexibleモードの時に、全ピークを削除する
    /// <summary>
    /// Flexibleモードの時に、全ピークを削除する
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void buttonClearPeaks_Click(object sender, EventArgs e)
    {
        if (TargetCrystal != null && TargetCrystal.FlexibleMode)
        {
            TargetCrystal.Plane.Clear();
            SetPlanes(false);
            formMain.Draw();
        }
    }

    #endregion
}
