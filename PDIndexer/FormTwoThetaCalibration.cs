using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Crystallography;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;


namespace PDIndexer
{

    public partial class FormTwoThetaCalibration : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
    {
        //public FormMain formMain = new FormMain(); // (260624Ch) 旧: 子フォーム生成時に不要な FormMain を生成していた
        public FormMain formMain; // (260624Ch)

        //double coeff0_old = double.NaN, coeff1_old = double.NaN, coeff2_old = double.NaN; // 261201Cl 変更前: どの測定のものかを覚えていなかった

        public FormTwoThetaCalibration()
        {
            InitializeComponent();
            HelpPage = "4-profile-parameter"; //260604Cl 追加: F1で該当オンラインマニュアルを開く
            //260625Cl 追加: 動的ラベルの初期表示を現 UI カルチャ訳で確定 (buttonCalibrate は実行中 NowCalibrating にトグル)。
            buttonCalibrate.Text = PdiText.Calibrate;
            numericUpDownOrder_ValueChanged(this, EventArgs.Empty); // labelEquation を現在の次数で初期化
        }

        private void FormTwoThetaCalibration_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.FormOwnerClosing) return; // 261201Cl 追加: 主画面が閉じるときは主画面に任せる (終了を取り消したときに、この画面だけ隠れないように)
            e.Cancel = true;
            this.Visible = false;
        }

        private void FormTwoThetaCalibration_VisibleChanged(object sender, EventArgs e)
        {
            
        }

        private void FormTwoThetaCalibration_MouseMove(object sender, MouseEventArgs e)
        {
           buttonCalibrate.Enabled = formMain.formFitting.Visible;
        }

        private void numericUpDownOrder_ValueChanged(object sender, EventArgs e)
        {
            labelEquation.Text = string.Format(PdiText.ShiftFunction, numericUpDownOrder.Value switch //260712Cl switch式に集約 (式は不変、"Shift function:" のみ訳)
            {
                3 => "Δ(2θ) = a1 + a2 tan(θ) + a3 tan^2(θ) ",
                2 => "Δ(2θ) = a1 + a2 tan(θ)",
                _ => "Δ(2θ) = a1",
            });
        }

        #region 261201Cl 変更前
        //private void buttonCalibrate_Click(object sender, EventArgs e)
        //{
        //    //まず、現在のcoeffを保存
        //    DiffractionProfile2 dp = (DiffractionProfile2)((DataRowView)formMain.bindingSourceProfile.Current).Row[1];
        //    coeff0_old = dp.TwoThetaOffsetCoeff0;
        //    coeff1_old = dp.TwoThetaOffsetCoeff1;
        //    coeff2_old = dp.TwoThetaOffsetCoeff2;
        //
        //    buttonCalibrate.Text = PdiText.NowCalibrating; //260625Cl 多言語化(旧 "Now calibrationg..." typo修正)
        //    this.Enabled = false;
        //
        //    for (int n = 0; n < 8; n++)
        //    {
        //        formMain.formFitting.Fitting();
        //
        //        List<double> twoThetaObs = []; //260317Cl new List<double>() → []
        //        List<double> twoThetaCalc = []; //260317Cl new List<double>() → []
        //
        //        foreach (var p in formMain.formFitting.TargetCrystal.Plane)
        //            if (p.IsFittingChecked && !double.IsNaN(p.XObs) && !double.IsNaN(p.XCalc))
        //            {
        //                twoThetaObs.Add(p.XObs);
        //                twoThetaCalc.Add(p.XCalc);
        //            }
        //        int count = twoThetaCalc.Count;
        //        if (count == 0) break; //260712Cl バグ修正: 旧 return はループ末尾の Enabled=true/ボタン文言復元(下)を飛ばしフォームが操作不能のまま残った。break で復元経路へ抜ける
        //
        //        int order = Math.Min((int)numericUpDownOrder.Value, count);
        //
        //        var X = new DenseMatrix(count, order);
        //        var Y = new DenseMatrix(count, 1);
        //        for (int i = 0; i < count; i++)
        //        {
        //            double tan = Math.Tan(twoThetaCalc[i] / 360.0 * Math.PI);
        //            double pow = 1; //260712Cl Math.Pow(tan, j) を逐次乗算に (Pow は指数を double 扱いで低速)
        //            for (int j = 0; j < order; j++, pow *= tan)
        //                X[i, j] = pow;
        //            Y[i, 0] = Math.Tan(twoThetaCalc[i] - twoThetaObs[i]);
        //        }
        //        var inv = (X.Transpose() * X).TryInverse();
        //        if (inv != null)
        //        {
        //            var A = inv * X.Transpose() * Y;
        //            if (order > 0)
        //                formMain.formProfile.TwoThetaOffsetCoeff0 += A[0, 0] * 0.9;
        //            else
        //                formMain.formProfile.TwoThetaOffsetCoeff0 = 0;
        //            if (order > 1)
        //                formMain.formProfile.TwoThetaOffsetCoeff1 += A[1, 0] * 0.9;
        //            else
        //                formMain.formProfile.TwoThetaOffsetCoeff1 = 0;
        //
        //            if (order > 2)
        //                formMain.formProfile.TwoThetaOffsetCoeff2 += A[2, 0] * 0.9;
        //            else
        //                formMain.formProfile.TwoThetaOffsetCoeff2 = 0;
        //        }
        //    }
        //
        //    buttonCalibrate.Text = PdiText.Calibrate; //260625Cl 多言語化(旧 "Calibrate")
        //    this.Enabled = true;
        //}
        //
        //private void buttonRevert_Click(object sender, EventArgs e)
        //{
        //    if (!double.IsNaN(coeff0_old))
        //    {
        //        formMain.formProfile.TwoThetaOffsetCoeff0 = coeff0_old;
        //        formMain.formProfile.TwoThetaOffsetCoeff1 = coeff1_old;
        //        formMain.formProfile.TwoThetaOffsetCoeff2 = coeff2_old;
        //    }
        //}
        #endregion

        // 261201Cl 追加: 元に戻すための控え (較正した測定と、その前の設定)
        private (DiffractionProfile2 Profile, bool Does, double C0, double C1, double C2)? undo;

        private void buttonCalibrate_Click(object sender, EventArgs e)
        {
            if (formMain.CurrentProfile is not { } dp) return;
            buttonCalibrate.Text = PdiText.NowCalibrating; //260625Cl 多言語化(旧 "Now calibrationg..." typo修正)
            Enabled = false;
            string reason;
            bool ok;
            (double C0, double C1, double C2) coeff;
            try
            {
                ok = TryCalibrate(dp, (int)numericUpDownOrder.Value, out coeff, out _, out _, out reason);
            }
            finally
            {
                buttonCalibrate.Text = PdiText.Calibrate; //260625Cl 多言語化(旧 "Calibrate")
                Enabled = true;
            }
            if (!ok)
            {
                MessageBox.Show(this, reason, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            undo = (dp, dp.DoesTwoThetaOffset, dp.TwoThetaOffsetCoeff0, dp.TwoThetaOffsetCoeff1, dp.TwoThetaOffsetCoeff2);
            formMain.formProfile.ApplyTwoThetaOffset(dp, true, coeff.C0, coeff.C1, coeff.C2);
        }

        private void buttonRevert_Click(object sender, EventArgs e)
        {
            if (undo is not { } u) return;
            if (!ReferenceEquals(formMain.CurrentProfile, u.Profile)) // 別の測定に、前の測定の係数を書かない
            {
                MessageBox.Show(this, Crystallography.Localization.Loc(
                    en: $"The last calibration was applied to \"{u.Profile.Name}\". Please select it in the profile list to revert.",
                    ja: $"直前の較正は「{u.Profile.Name}」に対するものです。プロファイルの一覧で選んでから、元に戻してください。"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            formMain.formProfile.ApplyTwoThetaOffset(u.Profile, u.Does, u.C0, u.C1, u.C2);
            undo = null;
        }

        /// <summary>261201Cl 追加: 選択中の結晶 (標準) のチェックされたピークで、2θ の補正の係数を求める。測定・画面・当てはめの結果は変えない。
        /// 補正は、横軸のシフトをした後・補正をする前の角度 u (度) に対して 2θ = u + c0 + c1·tan(u/2) + c2·tan²(u/2) (共有の SetConvertedProfile と同じ式)。
        /// 残差 (計算 − 観測、度) が小さくなる間だけ、係数を 0.9 倍ずつ動かす</summary>
        internal bool TryCalibrate(DiffractionProfile2 dp, int parameters, out (double C0, double C1, double C2) coeff, out double rmsBefore, out double rmsAfter, out string reason)
        {
            coeff = default;
            rmsBefore = rmsAfter = double.NaN;
            var axis = formMain.HorizontalAxisProperty;
            if (axis.AxisMode != HorizontalAxis.Angle || axis.TwoThetaUnit != AngleUnitEnum.Degree || dp.Mode != DiffractionProfileMode.Concentric
                || dp.SrcProperty.AxisMode != HorizontalAxis.Angle || dp.SrcProperty.WaveLength != axis.WaveLength)
            {
                reason = Crystallography.Localization.Loc(
                    en: "The 2θ calibration requires the horizontal axis to be 2θ in degrees at the wavelength of the measurement.",
                    ja: "2θ の較正には、横軸を、測定した波長の 2θ (度) にしてください。");
                return false;
            }
            if (!formMain.formFitting.IsTargetChecked)
            {
                reason = Crystallography.Localization.Loc(en: "The selected crystal is not checked in the crystal list.", ja: "選択中の結晶が、結晶リストでチェックされていません。");
                return false;
            }
            if (!LinearProfiles.TryCreate(formMain.dataSet.DataTableProfile.Items, [dp], axis, out var linear, out reason)) return false;
            var work = linear[dp];

            // 261201Cl 追加: 補正の前の角度 (横軸のシフトの後)
            work.DoesTwoThetaOffset = false;
            work.SetConvertedProfile(axis);
            double[] before = [.. work.ConvertedProfile.Pt.Select(p => p.X)];
            static double apply(double u, double[] c)
            {
                var t = Math.Tan(u / 360 * Math.PI);
                return u + c[0] + c[1] * t + c[2] * t * t;
            }

            // 次数より上の係数は使わない (画面の式のとおり)
            double[] c = dp.DoesTwoThetaOffset ? [dp.TwoThetaOffsetCoeff0, parameters > 1 ? dp.TwoThetaOffsetCoeff1 : 0, parameters > 2 ? dp.TwoThetaOffsetCoeff2 : 0] : [0, 0, 0];
            bool observe(double[] c, out List<(Plane Plane, double XCalc, double XObs, PeakFunction Function)> peaks, out string why)
            {
                work.DoesTwoThetaOffset = true;
                (work.TwoThetaOffsetCoeff0, work.TwoThetaOffsetCoeff1, work.TwoThetaOffsetCoeff2) = (c[0], c[1], c[2]);
                work.SetConvertedProfile(axis);
                peaks = [];
                //for (int i = 1; i < work.Profile.Pt.Count; i++) // 補正で角度の順が入れ替わる係数は使わない // 261201Cl 変更前: 変換の中で並べ替えられた後なので、入れ替わりが分からなかった
                //    if (!(work.Profile.Pt[i].X > work.Profile.Pt[i - 1].X))
                for (int i = 1; i < before.Length; i++) // 261201Cl 変更: 補正の前の角度の順に、補正の式の値を調べる
                    if (before[i] > before[i - 1] && !(apply(before[i], c) > apply(before[i - 1], c)))
                    {
                        why = Crystallography.Localization.Loc(en: "The calibration function is not monotonic in the measured range.", ja: "補正の式が、測定の範囲で単調になりません。");
                        return false;
                    }
                return formMain.formFitting.TryFitLinear(work.Profile.Pt, axis, out peaks, out why);
            }
            static double rms(List<(Plane Plane, double XCalc, double XObs, PeakFunction Function)> p) => Math.Sqrt(p.Average(q => (q.XCalc - q.XObs) * (q.XCalc - q.XObs)));

            // 261201Cl 追加: 較正前の残差は、いま使っている係数の全部で求める (次数を下げたときに、いまより悪い係数を採用しないように)
            List<(Plane Plane, double XCalc, double XObs, PeakFunction Function)> currentPeaks = null;
            if (dp.DoesTwoThetaOffset && !observe([dp.TwoThetaOffsetCoeff0, dp.TwoThetaOffsetCoeff1, dp.TwoThetaOffsetCoeff2], out currentPeaks, out reason)) return false;

            if (!observe(c, out var peaks, out reason)) return false;
            if (peaks.Select(p => Math.Round(p.XCalc, 6)).Distinct().Count() < parameters)
            {
                reason = Crystallography.Localization.Loc(
                    en: $"{parameters} reflections at different angles are required ({peaks.Count} were observed).",
                    ja: $"角度の違う反射が {parameters} 本以上必要です (観測できたのは {peaks.Count} 本)。");
                return false;
            }
            var planes = peaks.Select(p => p.Plane).ToArray();
            rmsBefore = rmsAfter = rms(peaks);

            for (int n = 0; n < 60; n++)
            {
                // 観測した角度 (補正の後) から、補正の前の角度 u を求める
                double undoOffset(double x)
                {
                    var u = x;
                    for (int k = 0; k < 50; k++)
                    {
                        var t = Math.Tan(u / 360 * Math.PI);
                        u = x - (c[0] + c[1] * t + c[2] * t * t);
                    }
                    return u;
                }
                var tans = peaks.Select(p => Math.Tan(undoOffset(p.XObs) / 360 * Math.PI)).ToArray();
                var scale = Math.Max(tans.Max(Math.Abs), 1E-12); // 列の大きさを揃える
                var X = DenseMatrix.Create(peaks.Count, parameters, (i, j) => Math.Pow(tans[i] / scale, j));
                var Y = DenseVector.Create(peaks.Count, i => peaks[i].XCalc - peaks[i].XObs);
                var svd = X.Svd();
                if (svd.S[parameters - 1] < svd.S[0] * 1E-9)
                {
                    reason = Crystallography.Localization.Loc(en: "The angles of the reflections are too close to determine the coefficients.", ja: "反射の角度が近すぎて、係数を決められません。");
                    return false;
                }
                var delta = svd.Solve(Y);
                var next = (double[])c.Clone();
                for (int j = 0; j < parameters; j++)
                    next[j] += 0.9 * delta[j] / Math.Pow(scale, j);

                // 同じ反射がすべて観測でき、残差が小さくなったときだけ進む
                if (!observe(next, out var nextPeaks, out _) || !nextPeaks.Select(p => p.Plane).SequenceEqual(planes) || !(rms(nextPeaks) < rmsAfter))
                    break;
                var improved = rmsAfter - rms(nextPeaks);
                (c, peaks, rmsAfter) = (next, nextPeaks, rms(nextPeaks));
                if (improved < 1E-9) break;
            }
            if (!(rmsAfter <= rmsBefore) || c.Any(v => !double.IsFinite(v)) || (rmsAfter == rmsBefore && rmsBefore > 1E-6))
            {
                reason = Crystallography.Localization.Loc(en: "The residual could not be made smaller.", ja: "残差を小さくできませんでした。");
                return false;
            }
            if (currentPeaks != null) // 261201Cl 追加
            {
                var common = currentPeaks.Select(p => p.Plane).ToHashSet();
                var after = peaks.Where(p => common.Contains(p.Plane)).ToList();
                rmsBefore = rms(currentPeaks);
                if (after.Count < common.Count || rms(after) > rmsBefore + 1E-9)
                {
                    reason = Crystallography.Localization.Loc(
                        en: $"The coefficients in use give a smaller residual ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°), so they were kept. To start again, turn off the 2θ calibration first.",
                        ja: $"いまの係数の方が残差が小さいので、変えませんでした ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°)。やり直すときは、先に 2θ の補正をオフにしてください。");
                    return false;
                }
            }
            coeff = (c[0], c[1], c[2]);
            return true;
        }
    }
}
