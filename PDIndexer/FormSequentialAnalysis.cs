#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Crystallography;
using IronPython.Runtime.Operations;
using MathNet.Numerics.LinearAlgebra.Double;
//using static IronPython.Modules._ast; //260712Cl 未使用のため削除
#endregion

namespace PDIndexer;

public partial class FormSequentialAnalysis : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
{
    #region プロパティ、フィールド、イベント
    public FormMain formMain;

    private readonly Stopwatch sw = new();
    #endregion

    #region コンストラクタ、オープン、クローズ
    public FormSequentialAnalysis()
    {
        InitializeComponent();
        HelpPage = "7-sequential-analysis"; //260604Cl 追加: F1で該当オンラインマニュアルを開く
        numericBoxStartNumber.ReadOnly = true;
        numericBoxToleranceFactor.ReadOnly = true;
    }

    private void FormStressAnalysis_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.FormOwnerClosing) return; // 261201Cl 追加: 主画面が閉じるときは主画面に任せる (終了を取り消したときに、この画面だけ隠れないように)
        e.Cancel = true;
        formMain.toolStripButtonSequentialAnalysis.Checked = false;
    }
    #endregion

    #region 解析
    #region 261201Cl 変更前
    //private void buttonExecute_Click(object sender, EventArgs e)
    //{
    //    if (formMain == null || formMain.formFitting == null || formMain.formFitting.Visible == false)
    //    {
    //        MessageBox.Show(PdiText.OpenFittingForm); //260625Cl 多言語化(旧 日英混在 + Difraction typo を英語 canonical 化)
    //        return;
    //    }
    //    if (formMain.dataSet.DataTableProfile.Items.Count < 4)
    //        return;
    //
    //    sw.Restart();
    //    var crystal = formMain.formFitting.TargetCrystal;
    //    //ストレス解析モードかどうか。
    //    var stressMode = formMain.dataSet.DataTableProfile.Rows[0][1].ToString().EndsWith("whole");
    //    //Flexibleモードかどうか
    //    var flex = crystal.FlexibleMode;
    //
    //
    //    double initV = crystal.Volume;//初期ボリューム
    //    var initCellValue = crystal.CellValue;//初期格子定数
    //    var initXCalc = crystal.Plane.Select(p => p.XCalc).ToArray();
    //
    //
    //
    //    List<string> indexStr = []; //260317Cl new List<string>() → []
    //    List<List<PointD>> results = []; //260317Cl new List<List<PointD>>() → []
    //
    //    var text = stressMode ? "Degree | Index" : "Profile Name | Index";
    //    var plane = formMain.formFitting.TargetCrystal.Plane.ToArray();
    //
    //    int m = 0;
    //    foreach (var p in plane.Where(e => e.IsFittingChecked))
    //    {
    //        if (flex)//flexible crystalを選択している場合
    //        {
    //            text += $"\tPeak No.{m}";
    //            indexStr.Add($"\tPeak No.{m++}");
    //        }
    //        else//一般の crystalを選択している場合
    //        {
    //            text += "\t" + p.strHKL;
    //            indexStr.Add(p.strHKL);
    //        }
    //        results.Add([]); //260317Cl new List<PointD>() → []
    //    }
    //
    //    textBox2theta.Text = textBoxDspacing.Text = textBoxFWHM.Text = textBoxIntensity.Text = $"{text}\r\n";
    //    if (!stressMode) { textBoxSingh.Text = ""; graphControl1.ClearProfile(); } // 261124Cl 追加: 前回の応力解析の Singh 結果が残り、今回の試料名で自動保存されていた
    //    textBoxCellConstants.Text = $"{(stressMode ? "Degree" : "Profile Name")}\tV\tV_err\tA\tA_err\tB\tB_err\tC\tC_err\tAlpha\tAlpha_err\tBeta\tBeta_err\tGamma\tGamma_err\r\n";
    //
    //    Func<(string Researcher, double Pressure)[]> eos = formMain.bindingSourceCrystal.Position switch
    //    {
    //        1 => formMain.formEOS.Gold,
    //        2 => formMain.formEOS.Pt,
    //        3 => formMain.formEOS.NaClB1,
    //        4 => formMain.formEOS.NaClB2,
    //        5 => formMain.formEOS.MgO,
    //        6 => formMain.formEOS.Corundum,
    //        7 => formMain.formEOS.Ar,
    //        8 => formMain.formEOS.Re,
    //        9 => formMain.formEOS.Mo,
    //        10 => formMain.formEOS.Pb,
    //        _ => null
    //    };
    //
    //    if (eos == null)
    //        textBoxPressure.Text = $"{(stressMode ? "Degree" : "Profile Name")}\tPressure\r\n";
    //    else
    //    {
    //        textBoxPressure.Text = stressMode ? "Degree" : "Profile Name";
    //        foreach (var (researcher, _) in eos()) //260712Cl Select→タプル分解
    //            textBoxPressure.AppendText("\t" + researcher);
    //        textBoxPressure.AppendText("\r\n");
    //
    //        formMain.toolStripButtonEquationOfState.Checked = true;
    //    }
    //
    //    var total = formMain.dataSet.DataTableProfile.Items.Count;
    //
    //    List<int> targetList = []; //260317Cl new List<int>() → []
    //    for (int i = checkBoxStartNumber.Checked ? numericBoxStartNumber.ValueInteger : 0; i < total; i++)
    //        targetList.Add(i);
    //    if (checkBoxStartNumber.Checked && checkBoxLoop.Checked)
    //        targetList.AddRange(Enumerable.Range(0, numericBoxStartNumber.ValueInteger));
    //    if (stressMode)
    //        targetList.Remove(0);
    //
    //    var initialPosition = formMain.bindingSourceProfile.Position;
    //
    //    //現在のプロファイルチェック状況を保存後、全てチェック外す
    //    List<bool> checkStates = []; //260317Cl new List<bool>() → []
    //    for (int i = 0; i < total; i++)
    //        checkStates.Add(formMain.dataSet.DataTableProfile.GetItemChecked(i));
    //    formMain.dataSet.DataTableProfile.AllUnchecked = true;
    //
    //    formMain.Enabled = false;
    //
    //    //ここから、メインのループ
    //    foreach (var i in targetList)
    //    {
    //        formMain.SkipDrawing = true;//メイン画面の描画をキャンセル
    //        formMain.bindingSourceProfile.Position = i;
    //
    //        formMain.dataSet.DataTableProfile.SetItemChecked(formMain.bindingSourceProfile.Position, true);
    //
    //        var tolerance = true;
    //        //最小二乗法フィッティングを二回実行
    //        for (int n = 0; n < 2; n++)
    //        {
    //            formMain.formFitting.SkipFitting = false;
    //            formMain.formFitting.Fitting();
    //            formMain.formFitting.SkipFitting = true;
    //
    //            if (flex)
    //            {
    //                foreach (var p in crystal.Plane.Where(p => p.IsFittingChecked && p.XObs != 0))
    //                {
    //                    p.XCalc = p.XObs;
    //                    p.d = formMain.ConvToDspacing(new PointD(p.XObs, 0)).X;
    //                }
    //            }
    //            else if (formMain.formFitting.textBoxA.Text != "0.000000")//最小2乗法がうまくいった場合は
    //            {
    //                if (checkBoxToleranceFactor.Checked)//許容係数が有効な場合
    //                {
    //                    var r = formMain.formFitting.OptimizedCellConstants.volume / initV;
    //                    if (r > 1 + 0.01 * numericBoxToleranceFactor.Value || r < 1 - 0.01 * numericBoxToleranceFactor.Value)
    //                    {
    //                        tolerance = false;
    //                        break;
    //                    }
    //                }
    //                formMain.formFitting.Confirm(false);
    //            }
    //            //Thread.Sleep(100);
    //        }
    //
    //        formMain.SkipDrawing = false;
    //        formMain.Draw();
    //
    //        var profileName = ((DiffractionProfile2)((DataRowView)formMain.bindingSourceProfile.Current).Row[1]).Name;
    //        var angle = 0.0;
    //        if (stressMode)
    //        {
    //            profileName = profileName[(profileName.LastIndexOf('-') + 1)..]; //260712Cl Split('-')[^1]→範囲演算子
    //            //if (!double.TryParse(profileName, out angle)) // 261124Cl 変更前: 現在のカルチャだけで読んでいた (小数点がカンマの環境で "30.5" が読めず、解析が黙って止まった)
    //            //    return;
    //            // 261124Cl 変更: 不変カルチャ ("30.5") と現在のカルチャ ("30,5") の両方で試す
    //            if (!double.TryParse(profileName, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out angle)
    //                && !double.TryParse(profileName, out angle))
    //                return;
    //            angle = angle / 180 * Math.PI;
    //        }
    //
    //        textBox2theta.AppendText(profileName);
    //        textBoxDspacing.AppendText(profileName);
    //        textBoxFWHM.AppendText(profileName);
    //        textBoxIntensity.AppendText(profileName);
    //        textBoxPressure.AppendText(profileName);
    //        textBoxCellConstants.AppendText(profileName);
    //
    //        m = 0;
    //        if (tolerance)//toleranceがtrueの場合
    //        {
    //            StringBuilder sb2theta = new(), sbDspacing = new(), sbIntensity = new(), sbFWHM = new();
    //            foreach (var p in crystal.Plane.Where(e => e.IsFittingChecked))
    //            {
    //                // 261124Cl 変更前: 表示中の X を常に 2θ(度) とみなしていた (d・ラジアン・センチ度表示では 2θ の列と d が誤り)。Simple モードでは実測の最大位置 (XObs) ではなく初期中心を書いていた
    //                //sb2theta.Append($"\t{p.peakFunction.X:f10}");
    //                //sbDspacing.Append($"\t{(formMain.WaveLength * 10 / 2 / Math.Sin(p.peakFunction.X / 180 * Math.PI / 2)):f10}");
    //                // 261124Cl 変更: 観測位置 x (表示単位) から d を横軸の換算で求め、2θ の列は度に換算して書く。2θ 以外の横軸 (エネルギー・TOF など) では 2θ の列は NaN
    //                var x = p.SerchOption == PeakFunctionForm.Simple ? p.XObs : p.peakFunction.X;
    //                var dNm = double.IsNaN(x) ? double.NaN : HorizontalAxisConverter.ConvertToD(x, formMain.HorizontalAxisProperty);
    //                var twoThetaDeg = formMain.HorizontalAxisProperty.AxisMode != HorizontalAxis.Angle ? double.NaN : formMain.HorizontalAxisProperty.TwoThetaUnit switch
    //                {
    //                    AngleUnitEnum.Degree => x,
    //                    AngleUnitEnum.CentiDegree => x / 100,
    //                    AngleUnitEnum.Radian => x / Math.PI * 180,
    //                    AngleUnitEnum.MilliRadian => x / 1000 / Math.PI * 180,
    //                    _ => double.NaN
    //                };
    //                sb2theta.Append($"\t{twoThetaDeg:f10}");
    //                sbDspacing.Append($"\t{dNm * 10:f10}");
    //                sbIntensity.Append($"\t{p.peakFunction.GetIntegral():g10}");
    //                sbFWHM.Append($"\t{p.peakFunction.Hk:f8}");
    //
    //                //if (stressMode && !double.IsNaN(p.peakFunction.X)) // 261124Cl 変更前
    //                //    results[m].Add(new PointD(angle, formMain.WaveLength / 2 / Math.Sin(p.peakFunction.X / 180 * Math.PI / 2)));
    //                if (stressMode && double.IsFinite(dNm)) // 261124Cl 変更: 上と同じ d (nm) を使う
    //                    results[m].Add(new PointD(angle, dNm));
    //                m++;
    //            }
    //            textBox2theta.AppendText(sb2theta.Append("\r\n").ToString()); //260712Cl ToString+連結の二重確保を1回に
    //            textBoxDspacing.AppendText(sbDspacing.Append("\r\n").ToString());
    //            textBoxIntensity.AppendText(sbIntensity.Append("\r\n").ToString());
    //            textBoxFWHM.AppendText(sbFWHM.Append("\r\n").ToString());
    //
    //            textBoxCellConstants.AppendText($"\t{crystal.Volume * 1000:f8}\t{crystal.Volume_err * 1000:f8}" +
    //                $"\t{crystal.A * 10:f10}\t{crystal.A_err * 10:f10}" +
    //                $"\t{crystal.B * 10:f10}\t{crystal.B_err * 10:f10}" +
    //                $"\t{crystal.C * 10:f10}\t{crystal.C_err * 10:f10}" +
    //                $"\t{crystal.Alpha / Math.PI * 180:g10}\t{crystal.Alpha_err / Math.PI * 180:g10}" +
    //                $"\t{crystal.Beta / Math.PI * 180:g10}\t{crystal.Beta_err / Math.PI * 180:g10}" +
    //                $"\t{crystal.Gamma / Math.PI * 180:g10}\t{crystal.Gamma_err / Math.PI * 180:g10}" +
    //                $"\r\n");
    //
    //            if (eos != null)
    //            {
    //                foreach (var (_, pressure) in eos()) //260712Cl Select→タプル分解
    //                    textBoxPressure.AppendText($"\t{pressure:f8}");
    //                textBoxPressure.AppendText("\r\n");
    //            }
    //            else
    //                textBoxPressure.AppendText($"\t{crystal.EOSCondition.GetPressure(crystal.Volume * 1000):f8}\r\n");
    //        }
    //        else//toleranceがfalseの場合
    //        {
    //            StringBuilder sb = new();
    //            var nan = double.NaN.ToString();
    //            foreach (var p in crystal.Plane.Where(e => e.IsFittingChecked))
    //                sb.Append($"\t{nan}");
    //            var row = sb.Append("\r\n").ToString(); //260712Cl 共有sbのToString×4を1回に
    //            textBox2theta.AppendText(row);
    //            textBoxDspacing.AppendText(row);
    //            textBoxIntensity.AppendText(row);
    //            textBoxFWHM.AppendText(row);
    //            textBoxCellConstants.AppendText($"\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\r\n");
    //            textBoxPressure.AppendText($"\t{nan}\r\n");
    //        }
    //
    //        formMain.dataSet.DataTableProfile.SetItemChecked(formMain.bindingSourceProfile.Position, false);//チェック状態を解除
    //
    //        toolStripStatusLabel1.Text = $"{100.0 * i / total:f1} % completed.  Elapsed time: {sw.ElapsedMilliseconds / 1000.0:f1} sec";
    //        Application.DoEvents();
    //    }
    //
    //    for (int i = 0; i < total; i++)
    //        formMain.dataSet.DataTableProfile.SetItemChecked(i, checkStates[i]);
    //
    //    Application.DoEvents();
    //    formMain.Enabled = true;
    //    formMain.formFitting.SkipFitting = false;
    //
    //    Clipboard.SetDataObject(
    //        $"2theta\r\n{textBox2theta.Text}\r\n\r\n" +
    //        $"d-spacing\r\n{textBoxDspacing.Text}\r\n\r\n" +
    //        $"FWHM\r\n{textBoxFWHM.Text}\r\n\r\n" +
    //        $"Intensity\r\n{textBoxIntensity.Text}\r\n\r\n"
    //        );
    //
    //    if (stressMode)
    //        RefineSinghEquation(indexStr, results);
    //
    //    if (flex)
    //    {
    //        for (int i = 0; i < crystal.Plane.Count; i++)
    //        {
    //            crystal.Plane[i].XCalc = initXCalc[i];
    //            crystal.Plane[i].d = formMain.ConvToDspacing(new PointD(initXCalc[i], 0)).X;
    //        }
    //    }
    //
    //    formMain.formFitting.TargetCrystal.CellValue = initCellValue;
    //    formMain.formFitting.TargetCrystal.SetAxis();
    //    formMain.bindingSourceProfile.Position = initialPosition;
    //
    //    if (!flex)
    //        formMain.ChangeCrystalFromFitting();
    //
    //    AutoSave();
    //
    //    toolStripStatusLabel1.Text = $"100 % Completed!  Elapsed time: {sw.ElapsedMilliseconds / 1000.0:f1} sec";
    //}
    #endregion

    // 261201Cl 追加: 開始時に固定する列 (反射 1 つ)。通常の結晶では構成するすべての指数の組、フレキシブル結晶では面そのもので見分ける
    private record Column(string Key, Plane Flex, string Header, PeakFunctionForm Option, double SearchRange, double FWHM);

    /// <summary>261201Cl 追加: 1 回の当てはめで得た、1 つの反射の観測値 (X は表示の横軸、D は nm)。測れなかった値は NaN</summary>
    private readonly record struct Observation(double X, double D, double FWHM, double Intensity)
    {
        public static readonly Observation None = new(double.NaN, double.NaN, double.NaN, double.NaN);
    }

    /// <summary>261201Cl 追加: 結合した反射の順が変わっても同じになる、指数の組の文字列</summary>
    private static string IndexKey(string hkl) => string.Join("+", (hkl ?? "").Split('+').Select(t => string.Join(" ", t.Split(' ', StringSplitOptions.RemoveEmptyEntries))).Order(StringComparer.Ordinal));

    private bool running; // 261201Cl 追加
    /// <summary>261201Cl 追加: 直前の解析が最後まで終わったか (マクロが、実行できなかったことを知るため)</summary>
    internal bool Completed;
    /// <summary>261201Cl 追加: 解析の途中か (途中では、監視フォルダーの読み込みを待たせる)</summary>
    internal bool Running => running;

    /// <summary>261201Cl 追加: 解析の途中で、格子を開始時のものに戻す (途中で Windows が終了するとき、結晶リストを保存する前に呼ぶ)。解析していないときは null</summary>
    internal Action RestoreCell;

    private void buttonExecute_Click(object sender, EventArgs e)
    {
        if (running) return; // 261201Cl 追加: 解析の途中 (Application.DoEvents) の再実行を防ぐ
        // 261201Cl 変更: 本体を分けた。結果を保存し終わるまでを解析の途中として扱い、その間に届いた測定などは、終わってから受け取る
        try { Execute(); }
        finally
        {
            running = false;
            RestoreCell = null;
            if (formMain is { IsHandleCreated: true, IsDisposed: false })
                formMain.BeginInvoke(formMain.ProcessClipboardQueue);
        }
    }

    private void Execute()
    {
        if (formMain == null || formMain.formFitting == null || formMain.formFitting.Visible == false)
        {
            MessageBox.Show(PdiText.OpenFittingForm); //260625Cl 多言語化(旧 日英混在 + Difraction typo を英語 canonical 化)
            return;
        }
        if (formMain.dataSet.DataTableProfile.Items.Count < 4)
            return;

        if (formMain.IsLogIntensity) // 261201Cl 追加
        {
            MessageBox.Show(Crystallography.Localization.Loc(
                en: "On the logarithmic intensity axis, peaks are fitted to the logarithm of the intensity, so the widths and the intensities are not correct. Please switch to the linear axis and run again.",
                ja: "縦軸が対数のときは、強度の対数にピークを当てはめているので、半値幅と強度が正しく求まりません。縦軸をリニアにして実行してください。",
                de: "Auf der logarithmischen Intensitätsachse werden die Reflexe an den Logarithmus der Intensität angepasst, sodass Breiten und Intensitäten nicht korrekt sind. Bitte auf die lineare Achse umschalten und erneut ausführen.", fr: "Sur l'axe d'intensité logarithmique, les pics sont ajustés au logarithme de l'intensité : les largeurs et les intensités ne sont pas correctes. Veuillez passer à l'axe linéaire et recommencer.", es: "En el eje de intensidad logarítmico, los picos se ajustan al logaritmo de la intensidad, por lo que las anchuras y las intensidades no son correctas. Cambie al eje lineal y ejecute de nuevo.",
                pt: "No eixo de intensidade logarítmico, os picos são ajustados ao logaritmo da intensidade, portanto as larguras e as intensidades não são corretas. Mude para o eixo linear e execute novamente.", it: "Sull'asse di intensità logaritmico i picchi vengono fittati sul logaritmo dell'intensità, quindi larghezze e intensità non sono corrette. Passare all'asse lineare ed eseguire di nuovo.", ru: "На логарифмической оси интенсивности пики подгоняются к логарифму интенсивности, поэтому ширины и интенсивности неверны. Переключитесь на линейную ось и запустите снова.",
                zhHans: "纵轴为对数时，峰是对强度的对数进行拟合的，因此半高宽和强度不正确。请切换为线性后重新执行。", zhHant: "縱軸為對數時，峰是對強度的對數進行擬合的，因此半高寬與強度不正確。請切換為線性後重新執行。", ko: "세로축이 로그일 때는 강도의 로그에 피크를 피팅하므로 폭과 강도가 올바르지 않습니다. 선형으로 바꾸고 다시 실행하십시오."));
            return;
        }

        if (!formMain.formFitting.IsTargetChecked) // 261201Cl 追加: チェックされていない結晶は当てはめないので、前の観測値が並んでしまう
        {
            MessageBox.Show(Crystallography.Localization.Loc(en: "The selected crystal is not checked in the crystal list.", ja: "選択中の結晶が、結晶リストでチェックされていません。",
                de: "Der ausgewählte Kristall ist in der Kristallliste nicht aktiviert.", fr: "Le cristal sélectionné n'est pas coché dans la liste des cristaux.", es: "El cristal seleccionado no está marcado en la lista de cristales.",
                pt: "O cristal selecionado não está marcado na lista de cristais.", it: "Il cristallo selezionato non è spuntato nell'elenco dei cristalli.", ru: "Выбранный кристалл не отмечен в списке кристаллов.",
                zhHans: "所选晶体在晶体列表中未勾选。", zhHant: "所選結晶在結晶清單中未勾選。", ko: "선택한 결정이 결정 목록에서 체크되어 있지 않습니다."));
            return;
        }

        sw.Restart();
        var crystal = formMain.formFitting.TargetCrystal;
        //ストレス解析モードかどうか。
        //var stressMode = formMain.dataSet.DataTableProfile.Rows[0][1].ToString().EndsWith("whole"); // 261201Cl 変更前: 並べ替えで全体の積分が先頭から動くと、応力解析にならなかった
        // 261201Cl 変更: 全体の積分 (名前が whole で終わるもの) が先頭にあるか、先頭でなくても、ほかがすべて角度の付いた名前のとき
        var profiles = formMain.dataSet.DataTableProfile.Items.ToArray();
        // 最後の '-' の後の数値 (負の角度 "sample--30.5"、指数 "sample-1e-3" も)
        static string angleText(string name)
        {
            var match = System.Text.RegularExpressions.Regex.Match(name, @"-\s*([+-]?\d+(?:[.,]\d+)?(?:[eE][+-]?\d+)?)\s*$");
            return match.Success ? match.Groups[1].Value : name[(name.LastIndexOf('-') + 1)..];
        }
        // 261124Cl 不変カルチャ ("30.5") と現在のカルチャ ("30,5") の両方で試す
        static bool tryAngle(string name, out double angle)
            => double.TryParse(angleText(name), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out angle) || double.TryParse(angleText(name), out angle);
        var whole = Array.FindIndex(profiles, d => d.ToString().EndsWith("whole"));
        var stressMode = whole == 0 || whole > 0 && profiles.Where((_, i) => i != whole).All(d => tryAngle(d.Name, out _));
        //Flexibleモードかどうか
        var flex = crystal.FlexibleMode;

        // 261201Cl 変更: 列は、開始時にチェックされている面で固定する (途中で面の一覧が作り直されても、別の反射の値が入らない)
        Column[] columns = [.. crystal.Plane.Where(p => p.IsFittingChecked)
            .Select((p, m) => new Column(IndexKey(p.strHKL), flex ? p : null, flex ? $"Peak No.{m}" : p.strHKL, p.SerchOption, p.SerchRange, p.FWHM))];
        var results = columns.Select(_ => new List<PointD>()).ToList();
        var text = (stressMode ? "Degree | Index" : "Profile Name | Index") + string.Concat(columns.Select(c => "\t" + c.Header));

        var total = formMain.dataSet.DataTableProfile.Items.Count;
        List<int> targetList = []; //260317Cl new List<int>() → []
        for (int i = checkBoxStartNumber.Checked ? numericBoxStartNumber.ValueInteger : 0; i < total; i++)
            targetList.Add(i);
        if (checkBoxStartNumber.Checked && checkBoxLoop.Checked)
            targetList.AddRange(Enumerable.Range(0, numericBoxStartNumber.ValueInteger));
        if (stressMode)
            targetList.RemoveAll(i => i == whole); // 261201Cl ← targetList.Remove(0)
        targetList.RemoveAll(i => i < 0 || i >= total); // 261201Cl 追加: 開始番号がプロファイルの数を超えるとき
        if (targetList.Count == 0) return; // 261201Cl 追加

        // 261201Cl 変更: 応力解析の角度は、画面の状態を変える前に全部読む (以前は途中で読めないと、主画面が使えないまま黙って終わった)
        var names = targetList.ToDictionary(i => i, i => profiles[i].Name);
        var angles = new Dictionary<int, double>();
        if (stressMode)
            foreach (var i in targetList)
            {
                if (!tryAngle(profiles[i].Name, out var angle))
                {
                    MessageBox.Show(Crystallography.Localization.Loc(
                        en: $"The angle could not be read from the profile name: {profiles[i].Name}",
                        ja: $"プロファイルの名前から角度を読めませんでした: {profiles[i].Name}",
                        de: $"Der Winkel konnte nicht aus dem Profilnamen gelesen werden: {profiles[i].Name}", fr: $"L'angle n'a pas pu être lu dans le nom du profil : {profiles[i].Name}", es: $"No se pudo leer el ángulo del nombre del perfil: {profiles[i].Name}",
                        pt: $"Não foi possível ler o ângulo no nome do perfil: {profiles[i].Name}", it: $"Impossibile leggere l'angolo dal nome del profilo: {profiles[i].Name}", ru: $"Не удалось прочитать угол из имени профиля: {profiles[i].Name}",
                        zhHans: $"无法从谱图名称中读取角度: {profiles[i].Name}", zhHant: $"無法從譜圖名稱中讀取角度: {profiles[i].Name}", ko: $"프로파일 이름에서 각도를 읽을 수 없습니다: {profiles[i].Name}"));
                    return;
                }
                names[i] = angleText(profiles[i].Name);
                angles[i] = angle / 180 * Math.PI;
            }

        textBox2theta.Text = textBoxDspacing.Text = textBoxFWHM.Text = textBoxIntensity.Text = $"{text}\r\n";
        if (!stressMode) { textBoxSingh.Text = ""; graphControl1.ClearProfile(); } // 261124Cl 追加: 前回の応力解析の Singh 結果が残り、今回の試料名で自動保存されていた
        textBoxCellConstants.Text = $"{(stressMode ? "Degree" : "Profile Name")}\tV\tV_err\tA\tA_err\tB\tB_err\tC\tC_err\tAlpha\tAlpha_err\tBeta\tBeta_err\tGamma\tGamma_err\r\n";

        Func<(string Researcher, double Pressure)[]> eos = formMain.bindingSourceCrystal.Position switch
        {
            1 => formMain.formEOS.Gold,
            2 => formMain.formEOS.Pt,
            3 => formMain.formEOS.NaClB1,
            4 => formMain.formEOS.NaClB2,
            5 => formMain.formEOS.MgO,
            6 => formMain.formEOS.Corundum,
            7 => formMain.formEOS.Ar,
            8 => formMain.formEOS.Re,
            9 => formMain.formEOS.Mo,
            10 => formMain.formEOS.Pb,
            _ => null
        };
        var pressureCount = 1; // 261201Cl 追加: 圧力の列の数 (棄却した行も同じ数だけ書く)
        if (eos == null)
            textBoxPressure.Text = $"{(stressMode ? "Degree" : "Profile Name")}\tPressure\r\n";
        else
        {
            var sources = eos();
            pressureCount = sources.Length;
            textBoxPressure.Text = (stressMode ? "Degree" : "Profile Name") + string.Concat(sources.Select(q => "\t" + q.Researcher)) + "\r\n";
        }

        // 261201Cl 変更: 終わったとき・例外で中断したときに、必ず元に戻すもの
        var initV = crystal.Volume;//初期ボリューム
        var initCell = CellState.Of(crystal);
        var initPlanes = crystal.Plane.Select(p => (Plane: p, p.XCalc, p.d)).ToArray();
        var initSettings = crystal.Plane.GroupBy(p => IndexKey(p.strHKL)).Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => (g.First().IsFittingChecked, g.First().SerchOption, g.First().SerchRange, g.First().FWHM)); // チェックしていない面の条件も戻す
        var (initEnabled, initSkipDrawing, initSkipFitting, initProfileEnabled) = (formMain.Enabled, formMain.SkipDrawing, formMain.formFitting.SkipFitting, formMain.formProfile.Enabled);
        var initialPosition = formMain.bindingSourceProfile.Position;
        var checkStates = Enumerable.Range(0, total).Select(formMain.dataSet.DataTableProfile.GetItemChecked).ToArray();
        var completed = false;

        Plane find(Column c) => flex ? (crystal.Plane.Contains(c.Flex) ? c.Flex : null)
            : crystal.Plane.Where(p => IndexKey(p.strHKL) == c.Key).ToArray() is [var only] ? only : null; // 対応が 1 つに決まらないときは欠測
        // 面の一覧が作り直された後に、開始時のチェックと探索の条件を入れ直す
        void reapply()
        {
            if (flex) return;
            foreach (var p in crystal.Plane) p.IsFittingChecked = false;
            foreach (var c in columns)
                if (find(c) is { } p)
                    (p.IsFittingChecked, p.SerchOption, p.SerchRange, p.FWHM) = (true, c.Option, c.SearchRange, c.FWHM);
            formMain.formFitting.SyncPlaneTable();
        }
        Observation observe(Column c)
        {
            if (find(c) is not { IsFittingChecked: true } p || !p.peakFunction.Success) return Observation.None;
            var simple = p.SerchOption == PeakFunctionForm.Simple;
            var x = simple ? p.XObs : p.peakFunction.X;
            if (!double.IsFinite(x)) return Observation.None;
            return new(x, HorizontalAxisConverter.ConvertToD(x, formMain.HorizontalAxisProperty), simple ? double.NaN : p.peakFunction.Hk, simple ? double.NaN : p.peakFunction.GetIntegral());
        }
        void restore(CellState state)
        {
            state.SetTo(crystal);
            formMain.ChangeCrystalFromFitting();
            reapply();
        }

        running = true;
        RestoreCell = () =>
        {
            initCell.SetTo(crystal);
            if (flex)
                foreach (var (p, x, d) in initPlanes)
                    (p.XCalc, p.d) = (x, d);
        };
        var seriesName = SeriesName(); // 261201Cl 追加: 自動保存の名前は、開始時の一覧から決める
        try
        {
            if (eos != null) formMain.toolStripButtonEquationOfState.Checked = true;
            formMain.dataSet.DataTableProfile.AllUnchecked = true; //現在のプロファイルのチェックを全て外す
            formMain.Enabled = formMain.formProfile.Enabled = false; // 261201Cl 変更: プロファイルの設定の画面からも、一覧を変えられないようにする
            //ここから、メインのループ
            foreach (var i in targetList)
            {
                formMain.SkipDrawing = true;//メイン画面の描画をキャンセル
                if (formMain.dataSet.DataTableProfile.Rows.Count != total || !ReferenceEquals(formMain.dataSet.DataTableProfile.Rows[i][1], profiles[i])) // 261201Cl 追加: 開始時の測定でないものを、その名前で記録しない
                    throw new InvalidOperationException(Crystallography.Localization.Loc(
                        en: "The sequential analysis was stopped, because the profile list was changed.", ja: "プロファイルの一覧が変わったので、連続分析を中断しました。",
                        de: "Die serielle Analyse wurde abgebrochen, weil die Profilliste geändert wurde.", fr: "L'analyse séquentielle a été arrêtée, car la liste des profils a changé.", es: "El análisis secuencial se detuvo, porque cambió la lista de perfiles.",
                        pt: "A análise sequencial foi interrompida, porque a lista de perfis mudou.", it: "L'analisi sequenziale è stata interrotta, perché l'elenco dei profili è cambiato.", ru: "Серийный анализ остановлен, так как список профилей изменился.",
                        zhHans: "由于谱图列表发生变化，连续分析已中断。", zhHant: "由於譜圖清單發生變化，連續解析已中斷。", ko: "프로파일 목록이 바뀌어 연속 해석을 중단했습니다."));
                formMain.bindingSourceProfile.Position = i;
                formMain.dataSet.DataTableProfile.SetItemChecked(formMain.bindingSourceProfile.Position, true);

                var start = CellState.Of(crystal); // この測定の開始時の格子 (棄却・失敗のときに戻す)
                bool accepted = true, cellOk = false;
                var observations = Enumerable.Repeat(Observation.None, columns.Length).ToArray();
                //最小二乗法フィッティングを二回実行
                for (int n = 0; n < 2; n++)
                {
                    formMain.formFitting.SkipFitting = false;
                    formMain.formFitting.Fitting();
                    formMain.formFitting.SkipFitting = true;
                    observations = [.. columns.Select(observe)]; // 確定 (Confirm) すると面の一覧が作り直されるので、その前に値を控える

                    if (flex)
                    {
                        for (int m = 0; m < columns.Length; m++)
                            if (find(columns[m]) is { } p && double.IsFinite(observations[m].D) && observations[m].D > 0)
                                (p.XCalc, p.d) = (observations[m].X, observations[m].D);
                    }
                    else if (cellOk = formMain.formFitting.CellFit != FormFitting.CellFitKind.Failed)//最小2乗法がうまくいった場合は
                    {
                        if (checkBoxToleranceFactor.Checked)//許容係数が有効な場合
                        {
                            var r = formMain.formFitting.OptimizedCellConstants.volume / initV;
                            if (!(r <= 1 + 0.01 * numericBoxToleranceFactor.Value && r >= 1 - 0.01 * numericBoxToleranceFactor.Value))
                            {
                                accepted = false;
                                break;
                            }
                        }
                        formMain.formFitting.Confirm(false);
                        reapply();
                    }
                }
                if (!accepted || !flex && !cellOk) // 途中まで確定していても、次の測定は、この測定の前の格子から始める
                    restore(start);

                formMain.SkipDrawing = false;
                formMain.Draw();

                // 棄却した測定は全部 NaN。格子だけが求められなかった測定は、観測値は残し、格子と圧力を NaN にする
                StringBuilder sb2theta = new(names[i]), sbDspacing = new(names[i]), sbIntensity = new(names[i]), sbFWHM = new(names[i]), sbCell = new(names[i]), sbPressure = new(names[i]);
                for (int m = 0; m < columns.Length; m++)
                {
                    var o = accepted ? observations[m] : Observation.None;
                    // 261124Cl 観測位置 x (表示単位) から d を横軸の換算で求め、2θ の列は度に換算して書く。2θ 以外の横軸 (エネルギー・TOF など) では 2θ の列は NaN
                    var twoThetaDeg = formMain.HorizontalAxisProperty.AxisMode != HorizontalAxis.Angle ? double.NaN : formMain.HorizontalAxisProperty.TwoThetaUnit switch
                    {
                        AngleUnitEnum.Degree => o.X,
                        AngleUnitEnum.CentiDegree => o.X / 100,
                        AngleUnitEnum.Radian => o.X / Math.PI * 180,
                        AngleUnitEnum.MilliRadian => o.X / 1000 / Math.PI * 180,
                        _ => double.NaN
                    };
                    sb2theta.Append($"\t{twoThetaDeg:f10}");
                    sbDspacing.Append($"\t{o.D * 10:f10}");
                    sbIntensity.Append($"\t{o.Intensity:g10}");
                    sbFWHM.Append($"\t{o.FWHM:f8}");
                    if (stressMode && double.IsFinite(o.D) && o.D > 0) // 261124Cl 変更: 上と同じ d (nm) を使う
                        results[m].Add(new PointD(angles[i], o.D));
                }
                if (accepted && cellOk)
                {
                    static double err(double v) => v >= 0 ? v : double.NaN; // 求められなかった誤差 (−1) は NaN
                    sbCell.Append($"\t{crystal.Volume * 1000:f8}\t{err(crystal.Volume_err) * 1000:f8}" +
                        $"\t{crystal.A * 10:f10}\t{err(crystal.A_err) * 10:f10}" +
                        $"\t{crystal.B * 10:f10}\t{err(crystal.B_err) * 10:f10}" +
                        $"\t{crystal.C * 10:f10}\t{err(crystal.C_err) * 10:f10}" +
                        $"\t{crystal.Alpha / Math.PI * 180:g10}\t{err(crystal.Alpha_err) / Math.PI * 180:g10}" +
                        $"\t{crystal.Beta / Math.PI * 180:g10}\t{err(crystal.Beta_err) / Math.PI * 180:g10}" +
                        $"\t{crystal.Gamma / Math.PI * 180:g10}\t{err(crystal.Gamma_err) / Math.PI * 180:g10}");
                    if (eos != null)
                        foreach (var (_, pressure) in eos()) //260712Cl Select→タプル分解
                            sbPressure.Append($"\t{pressure:f8}");
                    else
                        sbPressure.Append($"\t{(crystal.EOSCondition.Z == 0 ? double.NaN : crystal.EOSCondition.GetPressure(crystal.Volume * 1000)):f8}"); // 状態方程式が設定されていない (Z = 0) ときは NaN (共有の計算は 0 を返す)
                }
                else
                {
                    sbCell.Append(string.Concat(Enumerable.Repeat($"\t{double.NaN}", 14)));
                    sbPressure.Append(string.Concat(Enumerable.Repeat($"\t{double.NaN}", pressureCount)));
                }
                foreach (var (box, sb) in new (TextBox, StringBuilder)[] { (textBox2theta, sb2theta), (textBoxDspacing, sbDspacing), (textBoxIntensity, sbIntensity), (textBoxFWHM, sbFWHM), (textBoxCellConstants, sbCell), (textBoxPressure, sbPressure) })
                    box.AppendText(sb.Append("\r\n").ToString());

                formMain.dataSet.DataTableProfile.SetItemChecked(formMain.bindingSourceProfile.Position, false);//チェック状態を解除

                toolStripStatusLabel1.Text = $"{100.0 * i / total:f1} % completed.  Elapsed time: {sw.ElapsedMilliseconds / 1000.0:f1} sec";
                Application.DoEvents();
            }
            completed = true;
        }
        finally
        {
            try
            {
                for (int i = 0; i < total && i < formMain.dataSet.DataTableProfile.Rows.Count; i++)
                    formMain.dataSet.DataTableProfile.SetItemChecked(i, checkStates[i]);
                formMain.formFitting.SkipFitting = true;
                if (flex)
                    foreach (var (p, x, d) in initPlanes)
                        (p.XCalc, p.d) = (x, d);
                else
                {
                    restore(initCell);
                    foreach (var p in crystal.Plane)
                        if (initSettings.TryGetValue(IndexKey(p.strHKL), out var q))
                            (p.IsFittingChecked, p.SerchOption, p.SerchRange, p.FWHM) = q;
                    formMain.formFitting.SyncPlaneTable();
                }
                formMain.bindingSourceProfile.Position = initialPosition;
            }
            finally // 戻す途中で例外になっても、画面は使えるようにする
            {
                (formMain.Enabled, formMain.SkipDrawing, formMain.formFitting.SkipFitting, formMain.formProfile.Enabled) = (initEnabled, initSkipDrawing, initSkipFitting, initProfileEnabled);
                if (!completed)
                    toolStripStatusLabel1.Text = "Aborted";
            }
            formMain.formFitting.ChangeCrystalFromMainForm(); // 元の測定と格子で、当てはめ直す
            formMain.Draw();
        }

        try // 261201Cl 追加: ほかのアプリがクリップボードを使っていても、自動保存は行う
        {
        Clipboard.SetDataObject(
            $"2theta\r\n{textBox2theta.Text}\r\n\r\n" +
            $"d-spacing\r\n{textBoxDspacing.Text}\r\n\r\n" +
            $"FWHM\r\n{textBoxFWHM.Text}\r\n\r\n" +
            $"Intensity\r\n{textBoxIntensity.Text}\r\n\r\n"
            );
        }
        catch (System.Runtime.InteropServices.ExternalException) { }

        if (stressMode)
            RefineSinghEquation([.. columns.Select(c => c.Header)], results);

        AutoSave(seriesName);

        toolStripStatusLabel1.Text = $"100 % Completed!  Elapsed time: {sw.ElapsedMilliseconds / 1000.0:f1} sec";
        Completed = true; // 261201Cl 追加
    }

    /// <summary>261201Cl 追加: 格子定数と誤差の控え</summary>
    private readonly record struct CellState((double A, double B, double C, double Alpha, double Beta, double Gamma) Value, double[] Errors)
    {
        public static CellState Of(Crystal c) => new(c.CellValue, [c.A_err, c.B_err, c.C_err, c.Alpha_err, c.Beta_err, c.Gamma_err, c.Volume_err]);
        public void SetTo(Crystal c)
        {
            c.CellValue = Value;
            c.SetAxis(); // 対称性に合わせて誤差も書き換えるので、誤差はこの後に戻す
            (c.A_err, c.B_err, c.C_err, c.Alpha_err, c.Beta_err, c.Gamma_err, c.Volume_err) = (Errors[0], Errors[1], Errors[2], Errors[3], Errors[4], Errors[5], Errors[6]);
        }
    }
    #endregion

    #region AutoSave
    /// <summary>261201Cl 追加 (AutoSave から分けた): 一覧の名前に共通する先頭の部分</summary>
    private string SeriesName()
    {
        var names = new string[formMain.dataSet.DataTableProfile.Rows.Count];
        for (int i = 0; i < names.Length; i++)
            names[i] = formMain.dataSet.DataTableProfile.Rows[i][1].ToString().Replace(" ", "");
        var name = "";
        var minLength = names.Min(n => n.Length); //260712Cl ループ不変のためホイスト
        for (int i = 0; i < minLength; i++)
        {
            //name += names[0][i]; // 261201Cl 変更前: 一番短い名前の終わりまで一致したとき (S1, S1-1, …) も、最後の 1 文字を削っていた (S1 の系列と S2 の系列が同じ名前になる)
            var next = name + names[0][i]; // 261201Cl 変更
            if (names.Any(n => !n.StartsWith(next, StringComparison.Ordinal))) //260712Cl IronPython拡張→BCL
                break;
            name = next;
        }
        if (name.EndsWith('-') || name.EndsWith('#')) //260712Cl IronPython拡張→BCL
            name = name[..^1];
        return name;
    }

    //public void AutoSave() // 261201Cl 変更前: 保存先を選んでいる間に一覧が替わると、別の測定の名前で保存した
    public void AutoSave(string name = null)
    {
        if (!checkBoxAutoSaveCell.Checked &&
            !checkBoxAutoSaveD.Checked &&
            !checkBoxAutoSaveFWHM.Checked &&
            !checkBoxAutoSaveInt.Checked &&
            !checkBoxAutoSavePressure.Checked &&
            !checkBoxAutoSaveSingh.Checked &&
            !checkBoxAutoSaveTwoTheta.Checked)
            return;//何もチェックされていなかったら終了

        if (!Path.Exists(textBoxDirectory.Text))
        {
            buttonSetDirectory_Click(this, EventArgs.Empty); //260712Cl new object()/new EventArgs()→this/Empty
            if (!Path.Exists(textBoxDirectory.Text))
                return;
        }
        var path = textBoxDirectory.Text + "\\";

        name ??= SeriesName(); // 261201Cl 変更: 名前を決めるところを分けた

        static void save(string filename, string contents)
        {
            //var sw = new StreamWriter(filename); // (260624Ch) 旧: 例外時に Close されない
            using var sw = new StreamWriter(filename); // (260624Ch)
            sw.Write(contents);
            //sw.Flush(); // (260624Ch) Dispose 時に flush される
            //sw.Close(); // (260624Ch) using var に移行
        }

        if (checkBoxAutoSaveCell.Checked)
            save(path + name + "_cell.csv", ToInvariantCsv(textBoxCellConstants.Text)); // 261124Cl 変更: 旧 textBoxCellConstants.Text.Replace('\t', ',') (小数点が ',' の環境で列が壊れた)
        if (checkBoxAutoSaveD.Checked)
            save(path + name + "_d.csv", ToInvariantCsv(textBoxDspacing.Text)); // 261124Cl 変更: 旧 textBoxDspacing.Text.Replace('\t', ',') (小数点が ',' の環境で列が壊れた)
        if (checkBoxAutoSaveFWHM.Checked)
            save(path + name + "_fwhm.csv", ToInvariantCsv(textBoxFWHM.Text)); // 261124Cl 変更: 旧 textBoxFWHM.Text.Replace('\t', ',') (小数点が ',' の環境で列が壊れた)
        if (checkBoxAutoSaveInt.Checked)
            save(path + name + "_intensity.csv", ToInvariantCsv(textBoxIntensity.Text)); // 261124Cl 変更: 旧 textBoxIntensity.Text.Replace('\t', ',') (小数点が ',' の環境で列が壊れた)
        if (checkBoxAutoSavePressure.Checked)
            save(path + name + "_pressure.csv", ToInvariantCsv(textBoxPressure.Text)); // 261124Cl 変更: 旧 textBoxPressure.Text.Replace('\t', ',') (小数点が ',' の環境で列が壊れた)
        //if (checkBoxAutoSaveSingh.Checked) // 261124Cl 変更前
        if (checkBoxAutoSaveSingh.Checked && textBoxSingh.Text.Length > 0) // 261124Cl 変更: 今回 Singh の結果を作ったときだけ保存
            save(path + name + "_Singh.csv", ToInvariantCsv(textBoxSingh.Text)); // 261124Cl 変更: 旧 textBoxSingh.Text.Replace('\t', ',') (小数点が ',' の環境で列が壊れた)
        if (checkBoxAutoSaveTwoTheta.Checked)
            save(path + name + "_2theta.csv", ToInvariantCsv(textBox2theta.Text)); // 261124Cl 変更: 旧 textBox2theta.Text.Replace('\t', ',') (小数点が ',' の環境で列が壊れた)
    }

    private void buttonSetDirectory_Click(object sender, EventArgs e)
    {
        //var dlg = new FolderBrowserDialog(); // (260624Ch) 旧: Dialog が未破棄
        using var dlg = new FolderBrowserDialog(); // (260624Ch)
        if(Path.Exists(textBoxDirectory.Text)) 
            dlg.SelectedPath = textBoxDirectory.Text;
        textBoxDirectory.Text = dlg.ShowDialog() == DialogResult.OK ? dlg.SelectedPath : "";
    }
    #endregion

    #region Singhの式の最適化
    private void RefineSinghEquation(List<string> indexStr, List<List<PointD>> results)
    {
        var profiles = new Profile[results.Count];
        var text = new string[results.Count];

        Parallel.For(0, results.Count, i =>
        //for (int i = 0; i < results.Count; i++)//マルカールの方法でPseudoVoigtをとく。高速になるはず
        {
            List<PointD> d = results[i];
            if (d.Select(q => Math.Round(Math.IEEERemainder(q.X, Math.PI), 6)).Select(x => Math.Abs(Math.Abs(x) - Math.PI / 2) < 1E-5 ? Math.PI / 2 : x).Distinct().Count() < 4) // 261201Cl 追加: 未知数 3 つに対して角度が足りない列は、求めない (以前は例外か、意味のない値)。180° 違いは同じ方向
            {
                text[i] = $"{indexStr[i]}\td0:\t{double.NaN}\tΨmax:\t{double.NaN}\t t/6Ghkl:\t{double.NaN}\r\n";
                return;
            }
            double alpha = -0.5, d0 = 0, psiMax = 0;
            double alpha_New, d0_New, psiMax_New;
            //範囲内で一番d値が小さい点を見つける
            double minD = double.PositiveInfinity;
            double maxD = double.NegativeInfinity;
            for (int j = 0; j < d.Count / 2; j++)
            {
                if (minD > d[j].Y)
                {
                    minD = d[j].Y;
                    psiMax = d[j].X;
                }
                maxD = Math.Max(d[j].Y, maxD);
            }
            d0 = (minD + maxD) / 2;

            double[,] diff = new double[3, d.Count];
            var Alpha = new DenseMatrix(3, 3);
            var Beta = new DenseMatrix(3, 1);
            double[] ResidualCurrent = new double[d.Count], ResidualNew = new double[d.Count];
            int count = 0;

            //現在の残差を計算
            double ResidualSquareCurrent = 0;
            for (int j = 0; j < d.Count; j++)
            {
                ResidualCurrent[j] = dValue(d0, alpha, d[j].X, psiMax, d0) - d[j].Y;
                ResidualSquareCurrent += ResidualCurrent[j] * ResidualCurrent[j];
            }

            double ramda = 1;
            double diff_D0 = 0.0001;
            double diff_alpha = 0.0001;
            double diff_psiMax = 0.0001;

            while (ramda < 1000000000 && count < 300)
            {
                count++;
                for (int j = 0; j < d.Count; j++)//偏微分を作る
                {
                    diff[0, j] = (dValue(d0 + diff_D0, alpha, d[j].X, psiMax, d0) - dValue(d0 - diff_D0, alpha, d[j].X, psiMax, d0)) / diff_D0 / 2;  //∂F/∂d0 
                    diff[1, j] = (dValue(d0, alpha + diff_alpha, d[j].X, psiMax, d0) - dValue(d0, alpha - diff_alpha, d[j].X, psiMax, d0)) / diff_alpha / 2;    //∂F/∂alpha 
                    diff[2, j] = (dValue(d0, alpha, d[j].X, psiMax + diff_psiMax, d0) - dValue(d0, alpha, d[j].X, psiMax - diff_psiMax, d0)) / diff_psiMax / 2;//∂F/∂psiMax
                }

                //行列Alpha, Betaを作る
                for (int k = 0; k < 3; k++)
                {
                    for (int l = 0; l < 3; l++)
                    {
                        Alpha[k, l] = 0;
                        for (int j = 0; j < d.Count; j++)
                            Alpha[k, l] += diff[k, j] * diff[l, j];
                        if (k == l)
                            Alpha[k, l] *= (1 + ramda);
                    }
                    Beta[k, 0] = 0;
                    for (int j = 0; j < d.Count; j++)
                        Beta[k, 0] += ResidualCurrent[j] * diff[k, j];
                }
                var alphaInv = Alpha.TryInverse();
                if (alphaInv == null)
                    break;
                var delta = alphaInv * Beta;

                d0_New = d0 - delta[0, 0];
                alpha_New = alpha - delta[1, 0];
                psiMax_New = psiMax - delta[2, 0];

                //あたらしいパラメータでの残差を計算
                var ResidualSquareNew = 0.0;
                for (int j = 0; j < d.Count; j++)
                {
                    ResidualNew[j] = dValue(d0_New, alpha_New, d[j].X, psiMax_New, d0_New) - d[j].Y; ;
                    ResidualSquareNew += ResidualNew[j] * ResidualNew[j];
                }
                if (ResidualSquareCurrent > ResidualSquareNew)
                    if (Math.Abs(ResidualSquareCurrent - ResidualSquareNew) / ResidualSquareCurrent > 0.0000000001)
                    {
                        ResidualSquareCurrent = ResidualSquareNew;
                        ramda *= 0.2;
                        for (int j = 0; j < d.Count; j++)
                            ResidualCurrent[j] = ResidualNew[j];
                        alpha = alpha_New; d0 = d0_New; psiMax = psiMax_New;
                    }
                    else
                        break;
                else
                    ramda *= 5;
            }
            text[i] = $"{indexStr[i]}\td0:\t{d0 * 10:g6}\tΨmax:\t{psiMax / Math.PI * 180:g6}\t t/6Ghkl:\t{alpha:g6}\r\n";

            profiles[i] = new Profile();
            for (int j = 0; j < 360; j++)
                profiles[i].Pt.Add(new PointD(j, 10 * dValue(d0, alpha, j / 180.0 * Math.PI, psiMax, d0)));

        }
        );
        graphControl1.ClearProfile();
        textBoxSingh.Text = "";
        for (int i = 0; i < results.Count; i++)
        {
            if (profiles[i] != null) // 261201Cl 条件を追加
                graphControl1.AddProfile(profiles[i]);


            textBoxSingh.AppendText(text[i]);
        }
    }

    /// <summary>
    /// RefineSinghEquationから呼ばれる関数
    /// </summary>
    /// <param name="d0"></param>
    /// <param name="alpha"></param>
    /// <param name="psi"></param>
    /// <param name="psiMax"></param>
    /// <param name="initD"></param>
    /// <returns></returns>
    private double dValue(double d0, double alpha, double psi, double psiMax, double initD)
    {
        double step = 0.1;
        double range = 1;

        double ramda2 = formMain.WaveLength * formMain.WaveLength;
        double cos = Math.Cos(psi - psiMax);

        double minDiv = double.PositiveInfinity;
        double bestD = initD;

        for (int n = 0; n < 30; n++)
        {
            for (double d = initD - range; d <= initD + range && d + step != d; d += step)
            {
                double f = Math.Abs(d0 * (1 + alpha - 3 * alpha * (1 - ramda2 / 4 / d / d) * cos * cos) - d);
                if (f < minDiv)
                {
                    minDiv = f;
                    bestD = d;
                }
            }
            initD = bestD;

            if (Math.Abs(initD - bestD) < range * 0.5)
            {
                step *= 0.4;
                range *= 0.4;
            }
        }
        return bestD;
    }

    #endregion

    #region Copy, Save

    private void buttonCopy_Click(object sender, EventArgs e)
    {
        Clipboard.SetDataObject(GetText(false));
    }

    private void buttonSave_Click(object sender, EventArgs e)
    {
        //var dlg = new SaveFileDialog() { Filter = "*.csv|*.csv" }; // (260624Ch) 旧: Dialog が未破棄
        using var dlg = new SaveFileDialog() { Filter = "*.csv|*.csv" }; // (260624Ch)
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            //var sw = new StreamWriter(dlg.FileName); // (260624Ch) 旧: 例外時に Close されない
            using var sw = new StreamWriter(dlg.FileName); // (260624Ch)
            sw.Write(GetText());
            //sw.Close(); // (260624Ch) using var に移行
        }
    }

    /// <summary>
    /// 計算結果をタブ区切りあるいはカンマ区切りテキストとして得る。
    /// index = -1:アクティブなタブ, 0: 2θ, 1: d, 2: 半値幅, 3: 強度, 4: 格子定数, 5: 圧力, 6: Singh
    /// </summary>
    /// <param name="CSV"></param>
    /// <param name="index"></param>
    /// <returns></returns>
    public string GetText(bool CSV = true, int index = -1)
    {
        if (index == -1)
            index = tabControl.SelectedIndex;

        var txt = index switch
        {
            0 => textBox2theta.Text,
            1 => textBoxDspacing.Text,
            2 => textBoxFWHM.Text,
            3 => textBoxIntensity.Text,
            4 => textBoxCellConstants.Text,
            5 => textBoxPressure.Text,
            6 => textBoxSingh.Text,
            _ => ""
        };
        //return CSV ? txt.Replace('\t', ',') : txt; // 261124Cl 変更前: 表示文字列のタブを ',' に置換するだけ (小数点が ',' の環境で列が壊れた)
        return CSV ? ToInvariantCsv(txt) : txt; // 261124Cl 変更
    }

    /// <summary>
    /// 261124Cl 追加: タブ区切りの表示テキストを CSV にする。小数点が '.' でないカルチャでは、現在のカルチャの数値として読めるセルを
    /// 不変カルチャ ('.' の小数点) で書き直す。',' や '"' を含むセル (試料名など) は引用符で囲む。画面の表示はそのまま保つ。
    /// 261201Cl: 先頭の列は試料名なので、数値に見えても変えない ("001" が 1 になっていた)。
    /// </summary>
    public static string ToInvariantCsv(string tabText)
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var convert = culture.NumberFormat.NumberDecimalSeparator != ".";
        var sb = new StringBuilder(tabText.Length);
        var lines = tabText.Split('\n');
        for (int l = 0; l < lines.Length; l++)
        {
            var cells = lines[l].TrimEnd('\r').Split('\t');
            for (int c = 0; c < cells.Length; c++)
            {
                var cell = cells[c];
                if (convert && c > 0 && double.TryParse(cell, System.Globalization.NumberStyles.Float, culture, out var v))
                    cell = v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                else if (cell.Contains(',') || cell.Contains('"'))
                    cell = "\"" + cell.Replace("\"", "\"\"") + "\"";
                if (c > 0) sb.Append(',');
                sb.Append(cell);
            }
            if (l < lines.Length - 1) sb.Append("\r\n");
        }
        return sb.ToString();
    }
    #endregion

    #region その他イベント
    private void checkBoxStartNumber_CheckedChanged(object sender, EventArgs e)
    {
        numericBoxStartNumber.ReadOnly = !checkBoxStartNumber.Checked;
        checkBoxLoop.Enabled = checkBoxStartNumber.Checked;
        numericBoxToleranceFactor.ReadOnly = !checkBoxToleranceFactor.Checked;
    }
    #endregion

}
