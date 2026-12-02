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
                    ja: $"直前の較正は「{u.Profile.Name}」に対するものです。プロファイルの一覧で選んでから、元に戻してください。",
                    de: $"Die letzte Kalibrierung betraf \"{u.Profile.Name}\". Zum Rückgängigmachen bitte dieses Profil in der Liste auswählen.", fr: $"Le dernier étalonnage a été appliqué à « {u.Profile.Name} ». Sélectionnez-le dans la liste des profils pour l'annuler.", es: $"La última calibración se aplicó a \"{u.Profile.Name}\". Selecciónelo en la lista de perfiles para deshacerla.",
                    pt: $"A última calibração foi aplicada a \"{u.Profile.Name}\". Selecione-o na lista de perfis para desfazer.", it: $"L'ultima calibrazione è stata applicata a \"{u.Profile.Name}\". Selezionarlo nell'elenco dei profili per annullarla.", ru: $"Последняя калибровка применена к «{u.Profile.Name}». Чтобы отменить её, выберите этот профиль в списке.",
                    zhHans: $"上一次校准应用于“{u.Profile.Name}”。要还原，请在谱图列表中选择它。", zhHant: $"上一次校正套用於「{u.Profile.Name}」。要還原，請在譜圖清單中選擇它。", ko: $"마지막 보정은 \"{u.Profile.Name}\"에 적용되었습니다. 되돌리려면 프로파일 목록에서 선택하십시오."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            formMain.formProfile.ApplyTwoThetaOffset(u.Profile, u.Does, u.C0, u.C1, u.C2);
            undo = null;
        }

        /// <summary>261201Cl 追加: 選択中の結晶 (標準) のチェックされたピークで、2θ の補正の係数を求める。測定・画面・当てはめの結果は変えない。
        /// 補正は、測定した角度 u (測定した波長の 2θ、度。横軸のシフトの前) に対して F(u) = u + c0 + c1·tan(u/2) + c2·tan²(u/2) (共有の convertMeasuredX と同じ式)。
        /// 261202Cl 変更 (Crystallography 533aa07): 補正は横軸のシフトの前に行われるので、当てはめ・残差・逆算はすべてシフトの無い角度で行う (シフトを c0 が吸収しないように)。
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
                    ja: "2θ の較正には、横軸を、測定した波長の 2θ (度) にしてください。",
                    de: "Für die 2θ-Kalibrierung muss die horizontale Achse 2θ in Grad bei der Messwellenlänge sein.", fr: "L'étalonnage 2θ nécessite un axe horizontal en 2θ en degrés, à la longueur d'onde de la mesure.", es: "La calibración de 2θ requiere que el eje horizontal sea 2θ en grados con la longitud de onda de la medición.",
                    pt: "A calibração de 2θ requer que o eixo horizontal seja 2θ em graus no comprimento de onda da medição.", it: "La calibrazione 2θ richiede che l'asse orizzontale sia 2θ in gradi alla lunghezza d'onda della misura.", ru: "Для калибровки 2θ горизонтальная ось должна быть 2θ в градусах на длине волны измерения.",
                    zhHans: "进行 2θ 校准时，横轴必须是测量波长下的 2θ (度)。", zhHant: "進行 2θ 校正時，水平軸必須是量測波長下的 2θ (度)。", ko: "2θ 보정을 하려면 가로축이 측정 파장의 2θ(도)여야 합니다.");
                return false;
            }
            if (!formMain.formFitting.IsTargetChecked)
            {
                reason = Crystallography.Localization.Loc(en: "The selected crystal is not checked in the crystal list.", ja: "選択中の結晶が、結晶リストでチェックされていません。",
                    de: "Der ausgewählte Kristall ist in der Kristallliste nicht aktiviert.", fr: "Le cristal sélectionné n'est pas coché dans la liste des cristaux.", es: "El cristal seleccionado no está marcado en la lista de cristales.",
                    pt: "O cristal selecionado não está marcado na lista de cristais.", it: "Il cristallo selezionato non è spuntato nell'elenco dei cristalli.", ru: "Выбранный кристалл не отмечен в списке кристаллов.",
                    zhHans: "所选晶体在晶体列表中未勾选。", zhHant: "所選結晶在結晶清單中未勾選。", ko: "선택한 결정이 결정 목록에서 체크되어 있지 않습니다.");
                return false;
            }
            if (!LinearProfiles.TryCreate(formMain.dataSet.DataTableProfile.Items, [dp], axis, out var linear, out reason)) return false;
            var work = linear[dp];

            // 261201Cl 追加: 補正の前の角度 (横軸のシフトの後) // 261202Cl 変更: シフトの前 (測定した角度)
            // 261202Cl 追記 (作者の判断、ReciPro の便り r11 の ②): 横軸のシフトは v.4.465 と同じく「解析にも効く位置の直し」として扱う。
            //   ピークは表示の位置 (シフトの後) で測り、それが標準の線に合うように係数を決める (シフトの分は a0 に入る)。
            //   補正の式は測定した角度 u に掛かる (共有の Profile: 補正 → 換算 → シフト) ので、単調性の確認と逆算は、シフトの前の u で行う
            var shift = work.IsShiftX ? work.ShiftX : 0; // 261202Cl 追加
            work.DoesTwoThetaOffset = false;
            work.SetConvertedProfile(axis);
            double[] before = [.. work.ConvertedProfile.Pt.Select(p => p.X - shift)];
            static double apply(double u, double[] c)
            {
                var t = Math.Tan(u / 360 * Math.PI);
                return u + c[0] + c[1] * t + c[2] * t * t;
            }
            static double slope(double u, double[] c) // 261202Cl 追加: F′(u)
            {
                var t = Math.Tan(u / 360 * Math.PI);
                return 1 + Math.PI / 360 * (c[1] + 2 * c[2] * t) * (1 + t * t);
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
                //for (int i = 1; i < before.Length; i++) // 261201Cl 変更: 補正の前の角度の順に、補正の式の値を調べる // 261202Cl 変更前
                //    if (before[i] > before[i - 1] && !(apply(before[i], c) > apply(before[i - 1], c)))
                if (before.Any(u => !(slope(u, c) > 0))) // 261202Cl 変更: 測定した角度での傾き F′ で調べる
                    {
                        why = Crystallography.Localization.Loc(en: "The calibration function is not monotonic in the measured range.", ja: "補正の式が、測定の範囲で単調になりません。",
                            de: "Die Verschiebungsfunktion ist im gemessenen Bereich nicht monoton.", fr: "La fonction de décalage n'est pas monotone dans la plage mesurée.", es: "La función de desplazamiento no es monótona en el rango medido.",
                            pt: "A função de deslocamento não é monótona na faixa medida.", it: "La funzione di shift non è monotona nell'intervallo misurato.", ru: "Функция сдвига не монотонна в измеренном диапазоне.",
                            zhHans: "位移函数在测量范围内不是单调的。", zhHant: "偏移函數在量測範圍內不是單調的。", ko: "시프트 함수가 측정 범위에서 단조롭지 않습니다.");
                        return false;
                    }
                //return formMain.formFitting.TryFitLinear(work.Profile.Pt, axis, out peaks, out why); // 261202Cl 変更前
                //return formMain.formFitting.TryFitLinear([.. work.Profile.Pt.Select(p => new PointD(p.X - shift, p.Y))], axis, out peaks, out why); // 261202Cl 変更: 表示のシフトを引いてから当てはめる // 261202Cl 変更前 (シフトに依らない係数にしていた)
                return formMain.formFitting.TryFitLinear(work.Profile.Pt, axis, out peaks, out why); // 261202Cl 変更: 表示の位置 (シフトの後) で測る (v.4.465 と同じ)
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
                    ja: $"角度の違う反射が {parameters} 本以上必要です (観測できたのは {peaks.Count} 本)。",
                    de: $"{parameters} Reflexe bei verschiedenen Winkeln sind erforderlich ({peaks.Count} wurden beobachtet).", fr: $"{parameters} réflexions à des angles différents sont nécessaires ({peaks.Count} ont été observées).", es: $"Se requieren {parameters} reflexiones a ángulos distintos (se observaron {peaks.Count}).",
                    pt: $"São necessárias {parameters} reflexões em ângulos diferentes ({peaks.Count} foram observadas).", it: $"Sono necessarie {parameters} riflessioni ad angoli diversi (ne sono state osservate {peaks.Count}).", ru: $"Требуется отражений под разными углами: {parameters} (наблюдалось: {peaks.Count}).",
                    zhHans: $"需要 {parameters} 个不同角度的反射 (观测到 {peaks.Count} 个)。", zhHant: $"需要 {parameters} 個不同角度的反射 (觀測到 {peaks.Count} 個)。", ko: $"각도가 다른 반사가 {parameters}개 이상 필요합니다 (관측된 것은 {peaks.Count}개).");
                return false;
            }
            var planes = peaks.Select(p => p.Plane).ToArray();
            rmsBefore = rmsAfter = rms(peaks);

            for (int n = 0; n < 60; n++)
            {
                // 観測した角度 (補正の後) から、補正の前の角度 u を求める
                double undoOffset(double x)
                {
                    //var u = x; // 261202Cl 変更前: 反復が収束しないことがあった
                    //for (int k = 0; k < 50; k++)
                    //{
                    //    var t = Math.Tan(u / 360 * Math.PI);
                    //    u = x - (c[0] + c[1] * t + c[2] * t * t);
                    //}
                    //return u;
                    // 261202Cl 変更: 測定の範囲で単調に増える (observe で確かめた) ので、区間を半分ずつ狭める
                    double lo = before.Min(), hi = before.Max();
                    for (int k = 0; k < 100; k++)
                    {
                        var mid = (lo + hi) / 2;
                        if (apply(mid, c) < x) lo = mid;
                        else hi = mid;
                    }
                    return (lo + hi) / 2;
                }
                //var tans = peaks.Select(p => Math.Tan(undoOffset(p.XObs) / 360 * Math.PI)).ToArray(); // 261202Cl 変更前
                var tans = peaks.Select(p => Math.Tan(undoOffset(p.XObs - shift) / 360 * Math.PI)).ToArray(); // 261202Cl 変更: XObs は表示の位置 (シフトの後) なので、シフトを引いてから測定した角度に戻す
                var scale = Math.Max(tans.Max(Math.Abs), 1E-12); // 列の大きさを揃える
                var X = DenseMatrix.Create(peaks.Count, parameters, (i, j) => Math.Pow(tans[i] / scale, j));
                var Y = DenseVector.Create(peaks.Count, i => peaks[i].XCalc - peaks[i].XObs);
                var svd = X.Svd();
                if (svd.S[parameters - 1] < svd.S[0] * 1E-9)
                {
                    reason = Crystallography.Localization.Loc(en: "The angles of the reflections are too close to determine the coefficients.", ja: "反射の角度が近すぎて、係数を決められません。",
                        de: "Die Winkel der Reflexe liegen zu nah beieinander, um die Koeffizienten zu bestimmen.", fr: "Les angles des réflexions sont trop proches pour déterminer les coefficients.", es: "Los ángulos de las reflexiones están demasiado próximos para determinar los coeficientes.",
                        pt: "Os ângulos das reflexões são próximos demais para determinar os coeficientes.", it: "Gli angoli delle riflessioni sono troppo vicini per determinare i coefficienti.", ru: "Углы отражений слишком близки, чтобы определить коэффициенты.",
                        zhHans: "反射的角度过于接近，无法确定系数。", zhHant: "反射的角度過於接近，無法決定係數。", ko: "반사의 각도가 너무 가까워 계수를 결정할 수 없습니다.");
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
                reason = Crystallography.Localization.Loc(en: "The residual could not be made smaller.", ja: "残差を小さくできませんでした。",
                    de: "Das Residuum konnte nicht verkleinert werden.", fr: "Le résidu n'a pas pu être réduit.", es: "No se pudo reducir el residuo.",
                    pt: "Não foi possível reduzir o resíduo.", it: "Non è stato possibile ridurre il residuo.", ru: "Не удалось уменьшить невязку.",
                    zhHans: "无法减小残差。", zhHant: "無法減小殘差。", ko: "잔차를 줄일 수 없습니다.");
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
                        ja: $"いまの係数の方が残差が小さいので、変えませんでした ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°)。やり直すときは、先に 2θ の補正をオフにしてください。",
                        de: $"Die aktuellen Koeffizienten ergeben ein kleineres Residuum ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°) und wurden beibehalten. Für einen Neubeginn zuerst den 2θ-Offset ausschalten.", fr: $"Les coefficients actuels donnent un résidu plus faible ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°) ; ils ont été conservés. Pour recommencer, désactivez d'abord l'offset 2θ.", es: $"Los coeficientes actuales dan un residuo menor ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°), por lo que se conservaron. Para empezar de nuevo, desactive primero el desfase de 2θ.",
                        pt: $"Os coeficientes atuais dão um resíduo menor ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°), portanto foram mantidos. Para recomeçar, desative primeiro o offset de 2θ.", it: $"I coefficienti attuali danno un residuo minore ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°) e sono stati mantenuti. Per ricominciare, disattivare prima l'offset 2θ.", ru: $"Текущие коэффициенты дают меньшую невязку ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°), поэтому они сохранены. Чтобы начать заново, сначала отключите 2θ-смещение.",
                        zhHans: $"当前系数的残差更小 ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°)，因此保持不变。要重新开始，请先关闭 2θ 偏移。", zhHant: $"目前係數的殘差更小 ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°)，因此保持不變。要重新開始，請先關閉 2θ 偏移。", ko: $"현재 계수의 잔차가 더 작으므로 ({rmsBefore:g3}° → {(after.Count < common.Count ? double.NaN : rms(after)):g3}°) 그대로 두었습니다. 다시 하려면 먼저 2θ 오프셋을 끄십시오.");
                    return false;
                }
            }
            coeff = (c[0], c[1], c[2]);
            return true;
        }
    }
}
