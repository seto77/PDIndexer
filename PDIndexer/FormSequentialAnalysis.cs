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
    private void buttonExecute_Click(object sender, EventArgs e)
    {
        if (formMain == null || formMain.formFitting == null || formMain.formFitting.Visible == false)
        {
            MessageBox.Show(PdiText.OpenFittingForm); //260625Cl 多言語化(旧 日英混在 + Difraction typo を英語 canonical 化)
            return;
        }
        if (formMain.dataSet.DataTableProfile.Items.Count < 4)
            return;

        sw.Restart();
        var crystal = formMain.formFitting.TargetCrystal;
        //ストレス解析モードかどうか。
        var stressMode = formMain.dataSet.DataTableProfile.Rows[0][1].ToString().EndsWith("whole");
        //Flexibleモードかどうか
        var flex = crystal.FlexibleMode;


        double initV = crystal.Volume;//初期ボリューム
        var initCellValue = crystal.CellValue;//初期格子定数
        var initXCalc = crystal.Plane.Select(p => p.XCalc).ToArray();



        List<string> indexStr = []; //260317Cl new List<string>() → []
        List<List<PointD>> results = []; //260317Cl new List<List<PointD>>() → []

        var text = stressMode ? "Degree | Index" : "Profile Name | Index";
        var plane = formMain.formFitting.TargetCrystal.Plane.ToArray();

        int m = 0;
        foreach (var p in plane.Where(e => e.IsFittingChecked))
        {
            if (flex)//flexible crystalを選択している場合
            {
                text += $"\tPeak No.{m}";
                indexStr.Add($"\tPeak No.{m++}");
            }
            else//一般の crystalを選択している場合
            {
                text += "\t" + p.strHKL;
                indexStr.Add(p.strHKL);
            }
            results.Add([]); //260317Cl new List<PointD>() → []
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

        if (eos == null)
            textBoxPressure.Text = $"{(stressMode ? "Degree" : "Profile Name")}\tPressure\r\n";
        else
        {
            textBoxPressure.Text = stressMode ? "Degree" : "Profile Name";
            foreach (var (researcher, _) in eos()) //260712Cl Select→タプル分解
                textBoxPressure.AppendText("\t" + researcher);
            textBoxPressure.AppendText("\r\n");

            formMain.toolStripButtonEquationOfState.Checked = true;
        }

        var total = formMain.dataSet.DataTableProfile.Items.Count;

        List<int> targetList = []; //260317Cl new List<int>() → []
        for (int i = checkBoxStartNumber.Checked ? numericBoxStartNumber.ValueInteger : 0; i < total; i++)
            targetList.Add(i);
        if (checkBoxStartNumber.Checked && checkBoxLoop.Checked)
            targetList.AddRange(Enumerable.Range(0, numericBoxStartNumber.ValueInteger));
        if (stressMode)
            targetList.Remove(0);

        var initialPosition = formMain.bindingSourceProfile.Position;

        //現在のプロファイルチェック状況を保存後、全てチェック外す
        List<bool> checkStates = []; //260317Cl new List<bool>() → []
        for (int i = 0; i < total; i++)
            checkStates.Add(formMain.dataSet.DataTableProfile.GetItemChecked(i));
        formMain.dataSet.DataTableProfile.AllUnchecked = true;

        formMain.Enabled = false;

        //ここから、メインのループ
        foreach (var i in targetList)
        {
            formMain.SkipDrawing = true;//メイン画面の描画をキャンセル
            formMain.bindingSourceProfile.Position = i;

            formMain.dataSet.DataTableProfile.SetItemChecked(formMain.bindingSourceProfile.Position, true);

            var tolerance = true;
            //最小二乗法フィッティングを二回実行
            for (int n = 0; n < 2; n++)
            {
                formMain.formFitting.SkipFitting = false;
                formMain.formFitting.Fitting();
                formMain.formFitting.SkipFitting = true;

                if (flex)
                {
                    foreach (var p in crystal.Plane.Where(p => p.IsFittingChecked && p.XObs != 0))
                    {
                        p.XCalc = p.XObs;
                        p.d = formMain.ConvToDspacing(new PointD(p.XObs, 0)).X;
                    }
                }
                else if (formMain.formFitting.textBoxA.Text != "0.000000")//最小2乗法がうまくいった場合は
                {
                    if (checkBoxToleranceFactor.Checked)//許容係数が有効な場合
                    {
                        var r = formMain.formFitting.OptimizedCellConstants.volume / initV;
                        if (r > 1 + 0.01 * numericBoxToleranceFactor.Value || r < 1 - 0.01 * numericBoxToleranceFactor.Value)
                        {
                            tolerance = false;
                            break;
                        }
                    }
                    formMain.formFitting.Confirm(false);
                }
                //Thread.Sleep(100);
            }

            formMain.SkipDrawing = false;
            formMain.Draw();

            var profileName = ((DiffractionProfile2)((DataRowView)formMain.bindingSourceProfile.Current).Row[1]).Name;
            var angle = 0.0;
            if (stressMode)
            {
                profileName = profileName[(profileName.LastIndexOf('-') + 1)..]; //260712Cl Split('-')[^1]→範囲演算子
                //if (!double.TryParse(profileName, out angle)) // 261124Cl 変更前: 現在のカルチャだけで読んでいた (小数点がカンマの環境で "30.5" が読めず、解析が黙って止まった)
                //    return;
                // 261124Cl 変更: 不変カルチャ ("30.5") と現在のカルチャ ("30,5") の両方で試す
                if (!double.TryParse(profileName, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out angle)
                    && !double.TryParse(profileName, out angle))
                    return;
                angle = angle / 180 * Math.PI;
            }

            textBox2theta.AppendText(profileName);
            textBoxDspacing.AppendText(profileName);
            textBoxFWHM.AppendText(profileName);
            textBoxIntensity.AppendText(profileName);
            textBoxPressure.AppendText(profileName);
            textBoxCellConstants.AppendText(profileName);

            m = 0;
            if (tolerance)//toleranceがtrueの場合
            {
                StringBuilder sb2theta = new(), sbDspacing = new(), sbIntensity = new(), sbFWHM = new();
                foreach (var p in crystal.Plane.Where(e => e.IsFittingChecked))
                {
                    // 261124Cl 変更前: 表示中の X を常に 2θ(度) とみなしていた (d・ラジアン・センチ度表示では 2θ の列と d が誤り)。Simple モードでは実測の最大位置 (XObs) ではなく初期中心を書いていた
                    //sb2theta.Append($"\t{p.peakFunction.X:f10}");
                    //sbDspacing.Append($"\t{(formMain.WaveLength * 10 / 2 / Math.Sin(p.peakFunction.X / 180 * Math.PI / 2)):f10}");
                    // 261124Cl 変更: 観測位置 x (表示単位) から d を横軸の換算で求め、2θ の列は度に換算して書く。2θ 以外の横軸 (エネルギー・TOF など) では 2θ の列は NaN
                    var x = p.SerchOption == PeakFunctionForm.Simple ? p.XObs : p.peakFunction.X;
                    var dNm = double.IsNaN(x) ? double.NaN : HorizontalAxisConverter.ConvertToD(x, formMain.HorizontalAxisProperty);
                    var twoThetaDeg = formMain.HorizontalAxisProperty.AxisMode != HorizontalAxis.Angle ? double.NaN : formMain.HorizontalAxisProperty.TwoThetaUnit switch
                    {
                        AngleUnitEnum.Degree => x,
                        AngleUnitEnum.CentiDegree => x / 100,
                        AngleUnitEnum.Radian => x / Math.PI * 180,
                        AngleUnitEnum.MilliRadian => x / 1000 / Math.PI * 180,
                        _ => double.NaN
                    };
                    sb2theta.Append($"\t{twoThetaDeg:f10}");
                    sbDspacing.Append($"\t{dNm * 10:f10}");
                    sbIntensity.Append($"\t{p.peakFunction.GetIntegral():g10}");
                    sbFWHM.Append($"\t{p.peakFunction.Hk:f8}");

                    //if (stressMode && !double.IsNaN(p.peakFunction.X)) // 261124Cl 変更前
                    //    results[m].Add(new PointD(angle, formMain.WaveLength / 2 / Math.Sin(p.peakFunction.X / 180 * Math.PI / 2)));
                    if (stressMode && double.IsFinite(dNm)) // 261124Cl 変更: 上と同じ d (nm) を使う
                        results[m].Add(new PointD(angle, dNm));
                    m++;
                }
                textBox2theta.AppendText(sb2theta.Append("\r\n").ToString()); //260712Cl ToString+連結の二重確保を1回に
                textBoxDspacing.AppendText(sbDspacing.Append("\r\n").ToString());
                textBoxIntensity.AppendText(sbIntensity.Append("\r\n").ToString());
                textBoxFWHM.AppendText(sbFWHM.Append("\r\n").ToString());

                textBoxCellConstants.AppendText($"\t{crystal.Volume * 1000:f8}\t{crystal.Volume_err * 1000:f8}" +
                    $"\t{crystal.A * 10:f10}\t{crystal.A_err * 10:f10}" +
                    $"\t{crystal.B * 10:f10}\t{crystal.B_err * 10:f10}" +
                    $"\t{crystal.C * 10:f10}\t{crystal.C_err * 10:f10}" +
                    $"\t{crystal.Alpha / Math.PI * 180:g10}\t{crystal.Alpha_err / Math.PI * 180:g10}" +
                    $"\t{crystal.Beta / Math.PI * 180:g10}\t{crystal.Beta_err / Math.PI * 180:g10}" +
                    $"\t{crystal.Gamma / Math.PI * 180:g10}\t{crystal.Gamma_err / Math.PI * 180:g10}" +
                    $"\r\n");

                if (eos != null)
                {
                    foreach (var (_, pressure) in eos()) //260712Cl Select→タプル分解
                        textBoxPressure.AppendText($"\t{pressure:f8}");
                    textBoxPressure.AppendText("\r\n");
                }
                else
                    textBoxPressure.AppendText($"\t{crystal.EOSCondition.GetPressure(crystal.Volume * 1000):f8}\r\n");
            }
            else//toleranceがfalseの場合
            {
                StringBuilder sb = new();
                var nan = double.NaN.ToString();
                foreach (var p in crystal.Plane.Where(e => e.IsFittingChecked))
                    sb.Append($"\t{nan}");
                var row = sb.Append("\r\n").ToString(); //260712Cl 共有sbのToString×4を1回に
                textBox2theta.AppendText(row);
                textBoxDspacing.AppendText(row);
                textBoxIntensity.AppendText(row);
                textBoxFWHM.AppendText(row);
                textBoxCellConstants.AppendText($"\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\t{nan}\r\n");
                textBoxPressure.AppendText($"\t{nan}\r\n");
            }

            formMain.dataSet.DataTableProfile.SetItemChecked(formMain.bindingSourceProfile.Position, false);//チェック状態を解除

            toolStripStatusLabel1.Text = $"{100.0 * i / total:f1} % completed.  Elapsed time: {sw.ElapsedMilliseconds / 1000.0:f1} sec";
            Application.DoEvents();
        }

        for (int i = 0; i < total; i++)
            formMain.dataSet.DataTableProfile.SetItemChecked(i, checkStates[i]);

        Application.DoEvents();
        formMain.Enabled = true;
        formMain.formFitting.SkipFitting = false;

        Clipboard.SetDataObject(
            $"2theta\r\n{textBox2theta.Text}\r\n\r\n" +
            $"d-spacing\r\n{textBoxDspacing.Text}\r\n\r\n" +
            $"FWHM\r\n{textBoxFWHM.Text}\r\n\r\n" +
            $"Intensity\r\n{textBoxIntensity.Text}\r\n\r\n"
            );

        if (stressMode)
            RefineSinghEquation(indexStr, results);

        if (flex)
        {
            for (int i = 0; i < crystal.Plane.Count; i++)
            {
                crystal.Plane[i].XCalc = initXCalc[i];
                crystal.Plane[i].d = formMain.ConvToDspacing(new PointD(initXCalc[i], 0)).X;
            }
        }

        formMain.formFitting.TargetCrystal.CellValue = initCellValue;
        formMain.formFitting.TargetCrystal.SetAxis();
        formMain.bindingSourceProfile.Position = initialPosition;

        if (!flex)
            formMain.ChangeCrystalFromFitting();

        AutoSave();

        toolStripStatusLabel1.Text = $"100 % Completed!  Elapsed time: {sw.ElapsedMilliseconds / 1000.0:f1} sec";
    }
    #endregion

    #region AutoSave
    public void AutoSave()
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

        var names = new string[formMain.dataSet.DataTableProfile.Rows.Count];
        for (int i = 0; i < names.Length; i++)
            names[i] = formMain.dataSet.DataTableProfile.Rows[i][1].ToString().Replace(" ", "");
        var name = "";
        var minLength = names.Min(n => n.Length); //260712Cl ループ不変のためホイスト
        for (int i = 0; i < minLength; i++)
        {
            name += names[0][i];
            if (names.Any(n => !n.StartsWith(name, StringComparison.Ordinal))) //260712Cl IronPython拡張→BCL
                break;
        }
        name = name[..^1];
        if (name.EndsWith('-') || name.EndsWith('#')) //260712Cl IronPython拡張→BCL
            name = name[..^1];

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
                if (convert && double.TryParse(cell, System.Globalization.NumberStyles.Float, culture, out var v))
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
