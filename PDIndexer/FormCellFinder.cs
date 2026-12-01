using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Crystallography;
using System.IO;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using System.Threading.Tasks;
using System.Runtime.InteropServices; // 261111Cl 追加: CollectionsMarshal.AsSpan

namespace PDIndexer
{
    public partial class FormCellFinder : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
    {
        public FormMain formMain;
        List<Candidate> Candidates = []; //260317Cl new List<Candidate>() → []

        public struct FindCondition
        {
            public double MaxA, MaxB, MaxC, MinA, MinB, MinC;
            public double MaxAlpha, MaxBeta, MaxGamma, MinAlpha, MinBeta, MinGamma;
            public int CrystalSystem;
            public double[] High;//信頼性の高いd値
            public double[] Medium;//信頼性の普通d値
            public double[] Low;//信頼性の低いd値

            public double[] D; //信頼性の高い順に並べたd値配列
            public Plane[] SortedD; //大きい順に並べたd値配列がX、その信頼度(high:1, medium: 0.5, low: 0.1)がY
            public int[] DtoSortedD;//DとSortedDの対応表
            public double WaveLength;
            public double TotalWeight;
            public FindCondition
                (double maxA, double maxB, double maxC, double minA, double minB, double minC,
                double maxAlpha, double maxBeta, double maxGamma, double minAlpha, double minBeta, double minGamma,
                int crystalSystem, double[] high, double[] medium, double[] low, double wavelength)
            {
                MaxA = maxA; MaxB = maxB; MaxC = maxC;
                MaxAlpha = maxAlpha; MaxBeta = maxBeta; MaxGamma = maxGamma;
                MinA = minA; MinB = minB; MinC = minC;
                MinAlpha = minAlpha; MinBeta = minBeta; MinGamma = minGamma;
                CrystalSystem = crystalSystem;

                High = high;
                Medium = medium;
                Low = low;

                //配列dに信頼が高い順番にd値を格納する
                D = [.. high, .. medium, .. low]; //260712Cl 3配列連結→スプレッド

                WaveLength = wavelength;

                SortedD = new Plane[D.Length];
                // 260712Cl 記法近代化: Math.Pow(x,2)→乗算 (2θを一時変数tに)
                for (int i = 0; i < high.Length; i++) { var t = 2 * Math.Asin(wavelength / 2 / high[i]); SortedD[i] = new Plane(high[i], 0, 0, 0, 1, 1 / (t * t)); }
                for (int i = 0; i < medium.Length; i++) { var t = 2 * Math.Asin(wavelength / 2 / medium[i]); SortedD[i + high.Length] = new Plane(medium[i], 0, 0, 0, 0.5, 1 / (t * t)); }
                for (int i = 0; i < low.Length; i++) { var t = 2 * Math.Asin(wavelength / 2 / low[i]); SortedD[i + high.Length + medium.Length] = new Plane(low[i], 0, 0, 0, 0.1, 1 / (t * t)); }
                Array.Sort(SortedD);
                Array.Reverse(SortedD);

                TotalWeight = 0;
                for (int i = 0; i < SortedD.Length; i++)
                    TotalWeight += SortedD[i].Weight;

                //対応表を作る
                DtoSortedD = new int[D.Length];
                for (int i = 0; i < D.Length; i++)
                    for (int j = 0; j < SortedD.Length; j++)
                        if (D[i] == SortedD[j].D)
                            DtoSortedD[i] = j;
            }
        }

        //public struct Candidate : IComparable
        public struct Candidate : IComparable, IComparable<Candidate> // 261111Cl 変更: IComparable<T> を追加 (Sort でのボックス化を避ける)
        {
            public double A, B, C, Alpha, Beta, Gamma;
            public double Volume, R, SigmaDQ;
            public Plane[] Planes;

            public Candidate(double a, double b, double c, double alpha, double beta, double gamma, double volume, double sigmaDQ, double r, Plane[] planes)
            {
                A = a; B = b; C = c; Alpha = alpha; Beta = beta; Gamma = gamma; Volume = volume; R = r; SigmaDQ = sigmaDQ; Planes = planes;
            }
            public object[] GenerateRow()
            {
                return [A * 10, B * 10, C * 10, Alpha / Math.PI * 180, Beta / Math.PI * 180, Gamma / Math.PI * 180, Volume * 1000, SigmaDQ, R, Planes]; //260712Cl new object[]→[]
            }

            #region IComparable メンバ

            public int CompareTo(object obj)
            {
                return R.CompareTo(((Candidate)obj).R);
            }
            public int CompareTo(Candidate other) => R.CompareTo(other.R); // 261111Cl 追加

            #endregion
        }

        //public struct Plane : IComparable
        public struct Plane : IComparable, IComparable<Plane> // 261111Cl 変更: IComparable<T> を追加 (Sort でのボックス化を避ける)
        {
            public double D;
            public int H, K, L;
            public double Reliability;
            public double Weight;
            public Plane(double d, int h, int k, int l, double reliability, double weight)
            {
                D = d; H = h; K = k; L = l; Reliability = reliability; Weight = weight;
            }
            #region IComparable メンバ
            public int CompareTo(object obj)
            {
                return D.CompareTo(((Plane)obj).D);
            }
            public int CompareTo(Plane other) => D.CompareTo(other.D); // 261111Cl 追加
            #endregion
        }
        public Color[] color = new Color[65536];
        public FormCellFinder()
        {
            InitializeComponent();
            HelpPage = "6-fitting-diffraction-peaks"; //260604Cl 追加: F1で該当オンラインマニュアルを開く
            buttonFind.Text = PdiText.Find; //260625Cl 追加: 探索ボタンの idle ラベルを現 UI カルチャ訳で初期化 (Designer 既定 "Find!" を上書き。実行中は Stop! にトグル)
            comboBoxReliability.SelectedIndex = 0;
            comboBoxCrystalSystem.SelectedIndex = 0;
            comboBoxX.SelectedIndex = 0;
            comboBoxY.SelectedIndex = 1;

            distributionGraphControl1.BackgroundColor = Color.Gray;
            distributionGraphControl1.DivisionLineColor = Color.Black;

            int[][] c = [[0, 0, 0, 0], [5376, 0, 0, 255], [16256, 0, 191, 191], [27136, 0, 255, 0], [38016, 255, 255, 0], [48896, 255, 0, 0], [59904, 255, 0, 255], [65535, 255, 255, 255]]; //260712Cl ジャグ配列→[]

            for (int i = 0; i < 65536; i++)
            {
                for (int j = 0; j < 7; j++)
                    if (c[j][0] <= i && c[j + 1][0] >= i)
                    {
                        double a1 = (double)(c[j + 1][0] - i) / (c[j + 1][0] - c[j][0]), a2 = (double)(i - c[j][0]) / (c[j + 1][0] - c[j][0]);
                        color[i] = Color.FromArgb((byte)(c[j][1] * a1 + c[j + 1][1] * a2), (byte)(c[j][2] * a1 + c[j + 1][2] * a2), (byte)(c[j][3] * a1 + c[j + 1][3] * a2));
                    }
            }
        }

        private void buttonAddPeak_Click(object sender, EventArgs e)
        {
            dataSet1.Tables[0].Rows.Add(numericalTextBox1.Value, comboBoxReliability.Text, true); //260712Cl new object[]→params
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            DataGridView dgv = (DataGridView)sender;
            if (dgv.Columns[e.ColumnIndex].Name == "Delete")
                dgv.Rows.RemoveAt(e.RowIndex);
        }

        private bool isFinding = false; //260625Cl 追加: ボタンラベル文字列での状態判定を bool へ分離 (多言語化でラベルを訳すと "Find!"/"Stop!" 比較が壊れるため)

        private (int Row, double D)[] searchedRows = []; // 261124Cl 追加: 直前の探索に使った入力行 (d の降順)

        private void buttonFind_Click(object sender, EventArgs e)
        {
            if (!isFinding) //260625Cl 旧: if (buttonFind.Text == "Find!")
            {
                //260712Cl バグ修正: 直前のStop(CancelAsyncは非同期)でワーカーがまだ動作中(IsBusy)のうちに再Findすると、
                //  下の Candidates.Clear() / Tables[1].Clear() がワーカーの AddRange/Sort とレースしてListが壊れる。動作中は開始しない。
                if (backgroundWorker.IsBusy)
                    return;
                //まずクリアする
                dataSet1.Tables[1].Clear();
                Candidates.Clear();

                //まずHigh,Medium,Low別にd値を抜き出す。
                List<double> high = []; //260317Cl new List<double>() → []
                List<double> medium = []; //260317Cl new List<double>() → []
                List<double> low = []; //260317Cl new List<double>() → []
                for (int i = 0; i < dataSet1.Tables[0].Rows.Count; i++)
                    if ((bool)dataSet1.Tables[0].Rows[i][2]) //260317Cl == true 削除
                    {
                        if ((string)dataSet1.Tables[0].Rows[i][1] == "High")
                            high.Add((double)dataSet1.Tables[0].Rows[i][0] / 10.0);
                        else if ((string)dataSet1.Tables[0].Rows[i][1] == "Medium")
                            medium.Add((double)dataSet1.Tables[0].Rows[i][0] / 10.0);
                        else if ((string)dataSet1.Tables[0].Rows[i][1] == "Low")
                            low.Add((double)dataSet1.Tables[0].Rows[i][0] / 10.0);

                    }
                high.Sort(); medium.Sort(); low.Sort();
                high.Reverse(); medium.Reverse(); low.Reverse();

                // 260712Cl 記法近代化: switch文→switch式
                int unk = comboBoxCrystalSystem.SelectedIndex switch
                {
                    0 => 6, //triclinic
                    1 => 4, //monoclinic
                    2 => 3, //orthorhombic
                    3 or 4 or 5 => 2, //tetragonal, trigonal, hexagonal
                    6 => 1, //cubic
                    _ => 0
                };
                if (unk > high.Count + medium.Count + low.Count)
                    return;
                // 261124Cl 追加: 探索に使った行 (元の行番号と d) を、探索側の SortedD と同じ d の降順で覚えておく。候補クリック時にこの対応で hkl を書き戻す
                var rowsForSearch = new List<(int Row, double D)>();
                for (int i = 0; i < dataSet1.Tables[0].Rows.Count; i++)
                    if (dataSet1.Tables[0].Rows[i][2] is true && dataSet1.Tables[0].Rows[i][0] is double d && dataSet1.Tables[0].Rows[i][1] is "High" or "Medium" or "Low")
                        rowsForSearch.Add((i, d));
                rowsForSearch.Sort((x, y) => y.D.CompareTo(x.D));
                searchedRows = [.. rowsForSearch];
                isFinding = true; //260625Cl 追加
                buttonFind.Text = PdiText.Stop; //260625Cl 旧: buttonFind.Text = "Stop!";


                backgroundWorker.RunWorkerAsync(new FindCondition(
                    (double)numericUpDownMaxA.Value / 10.0, (double)numericUpDownMaxB.Value / 10.0, (double)numericUpDownMaxC.Value / 10.0,
                    (double)numericUpDownMinA.Value / 10.0, (double)numericUpDownMinB.Value / 10.0, (double)numericUpDownMinC.Value / 10.0,
                      (double)numericUpDownMaxAlpha.Value / 180 * Math.PI, (double)numericUpDownMaxBeta.Value / 180 * Math.PI, (double)numericUpDownMaxGamma.Value / 180 * Math.PI,
                    (double)numericUpDownMinAlpha.Value / 180 * Math.PI, (double)numericUpDownMinBeta.Value / 180 * Math.PI, (double)numericUpDownMinGamma.Value / 180 * Math.PI,
                    comboBoxCrystalSystem.SelectedIndex, high.ToArray(), medium.ToArray(), low.ToArray(), waveLengthControl1.WaveLength
                    ));
            }
            else
            {
                isFinding = false; //260625Cl 追加
                buttonFind.Text = PdiText.Find; //260625Cl 旧: buttonFind.Text = "Find!";
                backgroundWorker.CancelAsync();
            }
        }

        int threadTotal = 32;
        private void backgroundWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            FindCondition condition = (FindCondition)e.Argument;

            var c = new List<Candidate>[threadTotal]; //260712Cl 旧: Candidate[][] c = new Candidate[threadTotal][];

            int counter = 0;
            int lastCounter = 0;
            //Random r = new(); //260712Cl target-typed new
            // 261111Cl 変更: 共有の Random を 32 並列から呼んでいた (スレッド安全でない) → 並列の中は Random.Shared。種の固定はもともと無い (new() は時刻由来)
            int tryNumber = 10000;
            while (!backgroundWorker.CancellationPending)
            {
                counter += threadTotal * tryNumber;
                //for (int i = 0; i < threadTotal; i++)
                //    ar[i] = d[i].BeginInvoke(condition,r.Next(), tryNumber,ref c[i], null, null);//各スレッド起動転送
                //for (int i = 0; i < threadTotal; i++)//スレッド終了待ち
                //{
                //    d[i].EndInvoke(ref c[i], ar[i]);

                //    for (int j = 0; j < c[i].Length; j++)
                //        Candidates.Add(c[i][j]);
                //}

                Parallel.For(0, threadTotal, i =>
                {
                    //c[i] = GetCandidates(condition, r.Next(), tryNumber);
                    c[i] = GetCandidates(condition, Random.Shared.Next(), tryNumber); // 261111Cl 変更

                });
                for (int i = 0; i < threadTotal; i++)
                    Candidates.AddRange(c[i]);

                if (counter - lastCounter > 20000 || Candidates.Count > 1200)
                {
                    lastCounter = counter;
                    Candidates.Sort();
                    for (int i = 0; i < Candidates.Count - 1; i++)
                        if (Candidates[i].A == Candidates[i + 1].A && Candidates[i].B == Candidates[i + 1].B && Candidates[i].C == Candidates[i + 1].C
                            && Candidates[i].Alpha == Candidates[i + 1].Alpha && Candidates[i].Beta == Candidates[i + 1].Beta && Candidates[i].Gamma == Candidates[i + 1].Gamma)
                            Candidates.RemoveAt(i-- + 1);
                    if (Candidates.Count > 300)
                        Candidates.RemoveRange(300, Candidates.Count - 300);
                    backgroundWorker.ReportProgress(counter, Candidates.ToArray());
                }
            }
        }

        //260712Cl 旧シグネチャ: private Candidate[] GetCandidates(FindCondition condition, int seed, int tryNumber)
        private List<Candidate> GetCandidates(FindCondition condition, int seed, int tryNumber)
        {
            var r = new Random(seed);
            List<Candidate> c = []; //260317Cl new List<Candidate>() → []
            List<Plane> calcBuffer = []; // 261111Cl 追加: 計算 d 値のリスト。旧は試行ごとに新規確保していた (三斜晶で MB 級・LOH) ので、この呼び出しの中で使い回す
            for (int i = 0; i < tryNumber && !backgroundWorker.CancellationPending; i++)
            {
                //Candidate temp = FindCellParameter(condition, r.Next());
                Candidate temp = FindCellParameter(condition, r.Next(), calcBuffer); // 261111Cl 変更
                if (temp.R < 1000)
                    c.Add(temp);
            }
            return c; //260712Cl 旧: return c.ToArray();
        }

        //private Candidate FindCellParameter(in FindCondition condition, int seed) //260712Cl in 参照渡し (旧: 値渡し)
        /// <param name="calcBuffer">261111Cl 追加: GetResidualValue で使い回す計算 d 値のリスト。null なら毎回確保する</param>
        private Candidate FindCellParameter(in FindCondition condition, int seed, List<Plane> calcBuffer = null) // 261111Cl 変更: calcBuffer を追加
        {
            Random r = new(seed); //260712Cl target-typed new
            // 260712Cl 記法近代化: switch文→switch式
            int unk = condition.CrystalSystem switch
            {
                0 => 6, //triclinic
                1 => 4, //monoclinic
                2 => 3, //orthorhombic
                3 or 4 or 5 => 2, //tetragonal, trigonal, hexagonal
                6 => 1, //cubic
                _ => 0
            };
            if (unk > condition.DtoSortedD.Length)
                return new Candidate();

            Plane[] planes = new Plane[unk];

            //まず対象となるピークをunk本選ぶ 
            Span<int> targetPeak = stackalloc int[unk]; //260712Cl 旧: List<int> targetPeak = []; (ホットパスの毎回アロケーション除去)
            for (int j = 0; j < unk; j++)
            {
                targetPeak[..j].Sort();
                //int tempTarget = r.Next(r.Next(condition.DtoSortedD.Length / 2)); // 261124Cl 変更前
                // 261124Cl 変更: 未選択のピークは残り Length - j 本なので、順位はその範囲に収める。収めないと、三斜晶で入力がちょうど 6 本のとき
                //   下の繰り上げで添字が 6 になり condition.D[6] で範囲外例外になっていた (それ以外の本数では従来と同じ値)
                int tempTarget = Math.Min(r.Next(r.Next(condition.DtoSortedD.Length / 2)), condition.DtoSortedD.Length - 1 - j);
                for (int n = 0; n < j; n++) //0からtempTargetの間で既に選ばれている指数を検索し、tempTargetから外す
                    if (tempTarget >= targetPeak[n])
                        tempTarget++;
                targetPeak[j] = tempTarget;
            }
            targetPeak.Sort();
            //ピーク選定おわり

            //次にピークに指数を与える
            for (int j = 0; j < targetPeak.Length; j++) //260712Cl .Count→.Length (Span化)
            {
                // 261124Cl 変更: 指数の上限を「抽選したピークの順位」で決める。旧は DtoSortedD[j] (ループの添字 j 番目の入力ピーク) を使っていた
                var rank = condition.DtoSortedD[targetPeak[j]];
                //指数を生成する  orthoは h,k,lすべて >= 0 指数の上限は　ピークの順番(何番目の要素か)の値に6を足したもの
                int h = 0, k = 0, l = 0;
                while (h == 0 && l == 0 && k == 0)
                {
                    switch (condition.CrystalSystem)
                    {
                        case 0://triclinic
                            h = r.Next(r.Next(0, rank + 3) + 1);
                            k = r.Next(-(k = r.Next(0, rank + 3)), k + 1);
                            l = r.Next(-(l = r.Next(0, rank + 3)), l + 1);
                            break;
                        case 1://monoclinic
                            h = r.Next(r.Next(0, rank + 4) + 1);
                            k = r.Next(r.Next(0, rank + 4) + 1);
                            l = r.Next(-(l = r.Next(0, rank + 4)), l + 1);
                            break;
                        case 2://ortho
                            h = r.Next(r.Next(0, rank + 4) + 1);
                            k = r.Next(r.Next(0, rank + 4) + 1);
                            l = r.Next(r.Next(0, rank + 4) + 1);
                            break;
                        default://tetra
                            h = r.Next(r.Next(0, rank + 4) + 1);
                            k = r.Next(r.Next(0, rank + 4) + 1);
                            l = r.Next(r.Next(0, rank + 4) + 1);
                            break;
                    }
                }
                planes[j] = new Plane(condition.D[targetPeak[j]], h, k, l, 1, 1);
            }
            Candidate c = RefineCellParameter(condition.CrystalSystem, planes);

            if (double.IsInfinity(c.SigmaDQ)) return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);

            //軸を組み替える
            if (condition.CrystalSystem == 2)//orthoのとき
            {
                // 260712Cl 記法近代化: タプルスワップ
                if (c.A < c.B) (c.A, c.B) = (c.B, c.A);
                if (c.B < c.C) (c.B, c.C) = (c.C, c.B);
                if (c.A < c.B) (c.A, c.B) = (c.B, c.A);
            }
            if (condition.CrystalSystem == 1)//monoclinicのとき
            {//βがもっとも90°に近くなるように
             // c.A = 0.9737;
             // c.C = 0.5242;
             // c.Beta = 105.7 / 180.0 * Math.PI;

                // 260712Cl 記法近代化: target-typed new
                PointD u = new(c.A, 0);
                PointD v = new(c.C * Math.Cos(c.Beta), c.C * Math.Sin(c.Beta));
                double area = c.A * c.C * Math.Sin(c.Beta);
                List<PointD> p = []; //260317Cl new List<PointD>() → []
                for (int i = -2; i <= 2; i++)
                    for (int j = -2; j <= 2; j++)
                        if (!(i == 0 && j == 0))
                            p.Add(i * u + j * v);
                PointD temp1 = new(0, 0), temp2 = new(0, 0); //260712Cl target-typed new
                double tempBeta = double.MaxValue;
                for (int i = 0; i < p.Count; i++)
                    for (int j = i + 1; j < p.Count; j++)
                        if (Math.Abs(area - Math.Abs(p[i].X * p[j].Y - p[i].Y * p[j].X)) < 0.0000001)
                        {
                            double beta = Math.Acos((p[i].X * p[j].X + p[i].Y * p[j].Y) / p[i].Length / p[j].Length);
                            if (beta >= Math.PI / 2 && tempBeta > beta)
                            {
                                temp1 = p[i];
                                temp2 = p[j];
                                tempBeta = beta;
                            }
                        }
                c.A = temp1.Length;
                c.C = temp2.Length;
                c.Beta = tempBeta;

                if (c.A < c.C) (c.A, c.C) = (c.C, c.A); //260712Cl タプルスワップ
            }
            if (condition.MaxA >= c.A && condition.MinA <= c.A && condition.MaxB >= c.B && condition.MinB <= c.B && condition.MaxC >= c.C && condition.MinC <= c.C
             && condition.MaxAlpha >= c.Alpha && condition.MinAlpha <= c.Alpha && condition.MaxBeta >= c.Beta && condition.MinBeta <= c.Beta && condition.MaxGamma >= c.Gamma && condition.MinGamma <= c.Gamma)
                //return GetResidualValue(c, condition, r.Next());
                return GetResidualValue(c, condition, r.Next(), calcBuffer); // 261111Cl 変更
            else
                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
        }

        //private Candidate GetResidualValue(Candidate c, FindCondition condition, int seed)
        /// <param name="calcBuffer">261111Cl 追加: 計算 d 値を入れるリスト (中身は呼び出しのたびに消す)。null なら新規に確保する</param>
        private Candidate GetResidualValue(Candidate c, FindCondition condition, int seed, List<Plane> calcBuffer = null) // 261111Cl 変更: calcBuffer を追加
        {
            Random r = new(seed); //260712Cl target-typed new
            double SinAlpha = Math.Sin(c.Alpha); double SinBeta = Math.Sin(c.Beta); double SinGamma = Math.Sin(c.Gamma);
            double CosAlpha = Math.Cos(c.Alpha); double CosBeta = Math.Cos(c.Beta); double CosGamma = Math.Cos(c.Gamma);
            double a2 = c.A * c.A; double b2 = c.B * c.B; double c2 = c.C * c.C;
            double sigma11 = b2 * c2 * SinAlpha * SinAlpha;
            double sigma22 = c2 * a2 * SinBeta * SinBeta;
            double sigma33 = a2 * b2 * SinGamma * SinGamma;
            double sigma23 = a2 * c.B * c.C * (CosBeta * CosGamma - CosAlpha);
            double sigma31 = c.A * b2 * c.C * (CosGamma * CosAlpha - CosBeta);
            double sigma12 = c.A * c.B * c2 * (CosAlpha * CosBeta - CosGamma);
            double CellVolumeSqure = a2 * b2 * c2 * (1 - CosAlpha * CosAlpha - CosBeta * CosBeta - CosGamma * CosGamma + 2 * CosAlpha * CosBeta * CosGamma);

            //検索する指数範囲を設定
            int hMax = Math.Min((int)(c.A / (condition.SortedD[^1].D * 0.9)), 30);
            int kMax = Math.Min((int)(c.B / (condition.SortedD[^1].D * 0.9)), 30);
            int lMax = Math.Min((int)(c.C / (condition.SortedD[^1].D * 0.9)), 30);

            Plane[] obs = [.. condition.SortedD]; //260712Cl 要素コピーループ→スプレッド

            //計算上のd値を格納するリストを定義
            //List<Plane> calcPlanes = []; //260317Cl new List<Plane>() → []
            List<Plane> calcPlanes = calcBuffer ?? []; // 261111Cl 変更: 呼び出し側のリストを使い回す (Candidate には入らず、この関数の中だけで使う)
            calcPlanes.Clear(); // 261111Cl 追加

            //観測値が計算値のどの配列位置か対応付ける整数配列を定義
            int[] obsToCalcIndex = new int[condition.SortedD.Length];

            //まず結晶系を判定
            switch (condition.CrystalSystem)
            {
                case 0://triclinic
                    for (int h = 0; h <= hMax; h++)
                        for (int k = -kMax; k <= kMax; k++)
                            for (int l = -lMax; l <= lMax; l++)
                                if (!(h == 0 && k == 0 && l == 0))
                                    calcPlanes.Add(new Plane(Math.Sqrt(1.0 / (h * h * sigma11 + k * k * sigma22 + l * l * sigma33 + 2 * k * l * sigma23 + 2 * l * h * sigma31 + 2 * h * k * sigma12) * CellVolumeSqure), h, k, l, 0, 0));
                    break;

                case 1: //monoclinic
                    for (int h = 0; h <= hMax; h++)
                        for (int k = 0; k <= kMax; k++)
                            for (int l = h == 0 ? 0 : -lMax; l <= lMax; l++)
                                if (!(h == 0 && k == 0 && l == 0))
                                    calcPlanes.Add(new Plane(Math.Sqrt(1.0 / (h * h * sigma11 + k * k * sigma22 + l * l * sigma33 + 2 * k * l * sigma23 + 2 * l * h * sigma31 + 2 * h * k * sigma12) * CellVolumeSqure), h, k, l, 0, 0));
                    break;

                case 2: //orthorhombic
                    for (int h = 0; h <= hMax; h++)
                        for (int k = 0; k <= kMax; k++)
                            for (int l = h + k == 0 ? 1 : 0; l <= lMax; l++)
                                calcPlanes.Add(new Plane(Math.Sqrt(1.0 / (h * h * sigma11 + k * k * sigma22 + l * l * sigma33 + 2 * k * l * sigma23 + 2 * l * h * sigma31 + 2 * h * k * sigma12) * CellVolumeSqure), h, k, l, 0, 0));
                    break;
                case 3: //tetragonal
                    for (int h = 0; h <= hMax; h++)
                        for (int k = h; k <= kMax; k++)
                            for (int l = h + k == 0 ? 1 : 0; l <= lMax; l++)
                                calcPlanes.Add(new Plane(Math.Sqrt(1.0 / (h * h * sigma11 + k * k * sigma22 + l * l * sigma33 + 2 * k * l * sigma23 + 2 * l * h * sigma31 + 2 * h * k * sigma12) * CellVolumeSqure), h, k, l, 0, 0));
                    break;
                case 4: //trigonal
                    for (int h = 0; h < hMax; h++)
                        for (int k = h; k < kMax; k++)
                            for (int l = h + k == 0 ? 1 : 0; l < lMax; l++)
                                calcPlanes.Add(new Plane(Math.Sqrt(1.0 / (h * h * sigma11 + k * k * sigma22 + l * l * sigma33 + 2 * k * l * sigma23 + 2 * l * h * sigma31 + 2 * h * k * sigma12) * CellVolumeSqure), h, k, l, 0, 0));
                    break;

                case 5: //hexagonal
                    for (int h = 0; h <= hMax; h++)
                        for (int k = h; k <= kMax; k++)
                            for (int l = h + k == 0 ? 1 : 0; l <= lMax; l++)
                                calcPlanes.Add(new Plane(Math.Sqrt(1.0 / (h * h * sigma11 + k * k * sigma22 + l * l * sigma33 + 2 * k * l * sigma23 + 2 * l * h * sigma31 + 2 * h * k * sigma12) * CellVolumeSqure), h, k, l, 0, 0));
                    break;

                case 6: //cubic
                    for (int h = 0; h <= hMax; h++)
                        for (int k = h; k <= kMax; k++)
                            for (int l = h + k == 0 ? 1 : k; l <= lMax; l++)
                                calcPlanes.Add(new Plane(Math.Sqrt(1.0 / (h * h * sigma11 + k * k * sigma22 + l * l * sigma33 + 2 * k * l * sigma23 + 2 * l * h * sigma31 + 2 * h * k * sigma12) * CellVolumeSqure), h, k, l, 0, 0));
                    break;
            }
            calcPlanes.Sort();
            //for (int i = 0; i < calcPlanes.Count - 1; i++)
            //    if (Math.Abs(calcPlanes[i].D - calcPlanes[i + 1].D) < 10E-9)
            //        calcPlanes.RemoveAt(i-- + r.Next(2));
            // 261111Cl 変更: RemoveAt の繰り返し (O(n²)) → 1 パスで詰め直す。旧と同じく、残っている面 (w) と次の面 (j) が近接していたら乱択でどちらかを残し、
            //   残った方を次の面と比べる。旧の r.Next(2)==0 は i 側 (残っている面) を、==1 は i+1 側 (次の面) を消していたので、その対応のまま。
            //   乱数を呼ぶ順番と回数も旧と同じ (同じ種なら結果も同じ)
            if (calcPlanes.Count > 1)
            {
                var planesSpan = CollectionsMarshal.AsSpan(calcPlanes);
                int w = 0;
                for (int j = 1; j < planesSpan.Length; j++)
                {
                    if (Math.Abs(planesSpan[w].D - planesSpan[j].D) < 10E-9)
                    {
                        if (r.Next(2) == 0)
                            planesSpan[w] = planesSpan[j];
                    }
                    else
                        planesSpan[++w] = planesSpan[j];
                }
                calcPlanes.RemoveRange(w + 1, planesSpan.Length - w - 1);
            }

            //planes と d とを関連付ける
            double[] diff = new double[obs.Length];
            double temp;

            for (int i = 0; i < obs.Length; i++)
                diff[i] = double.MaxValue;
            //for (int i = 0; i < obs.Length; i++)
            //    for (int j = 0; j < calcPlanes.Count; j++)
            //        if ((temp = (obs[i].D - calcPlanes[j].D) * (obs[i].D - calcPlanes[j].D)) < diff[i])
            //        {
            //            diff[i] = temp;
            //            obsToCalcIndex[i] = j;
            //        }
            // 261111Cl 変更: 全探索 O(n_obs×n_calc) → calcPlanes は D の昇順なので二分探索。両隣だけを見る。
            //   距離 (の二乗) が等しいときは旧と同じく小さい添字を選ぶ。NaN は Sort で先頭に集まり、旧でも比較が常に偽で選ばれないので、探索範囲から外す
            var calcSpan = CollectionsMarshal.AsSpan(calcPlanes);
            int nanCount = 0;
            while (nanCount < calcSpan.Length && double.IsNaN(calcSpan[nanCount].D))
                nanCount++;
            for (int i = 0; i < obs.Length; i++)
            {
                double x = obs[i].D;
                int lo = nanCount, hi = calcSpan.Length; // D >= x となる最初の添字
                while (lo < hi)
                {
                    int mid = (lo + hi) >>> 1;
                    if (calcSpan[mid].D < x) lo = mid + 1;
                    else hi = mid;
                }
                if (lo - 1 >= nanCount) // 左隣 (D < x)。丸めで二乗が同じ値になる面がさらに左にあれば、旧と同じく小さい添字へ寄せる
                {
                    int j = lo - 1;
                    temp = (x - calcSpan[j].D) * (x - calcSpan[j].D);
                    while (j - 1 >= nanCount && (x - calcSpan[j - 1].D) * (x - calcSpan[j - 1].D) == temp)
                        j--;
                    if (temp < diff[i])
                    {
                        diff[i] = temp;
                        obsToCalcIndex[i] = j;
                    }
                }
                if (lo < calcSpan.Length && (temp = (x - calcSpan[lo].D) * (x - calcSpan[lo].D)) < diff[i]) // 右隣 (D >= x)。等しければ左隣を優先
                {
                    diff[i] = temp;
                    obsToCalcIndex[i] = lo;
                }
            }
            double diffMax = diff.Max(); //260712Cl 手動max→diff.Max() (SimdLinq)
            if (diffMax > 0.0004) return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);

            //obsToCalcに重複がないかどうかチェック
            int retry = 0, retryMax = 20; //重複チェック回数(retry)がretryMax回数を超えると失敗
            for (int i = 0; i < obsToCalcIndex.Length - 1; i++)
            {
                if (obsToCalcIndex[i] == obsToCalcIndex[i + 1])//重複があったら
                {
                    if (retry++ > retryMax) return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);

                    if (r.Next(2) == 1)//さいころを振って選ばれたほうを残す
                    {
                        if (obsToCalcIndex[i] > 0)
                            obsToCalcIndex[i] -= 1;
                        else if (obsToCalcIndex[i + 1] < calcPlanes.Count - 1)
                            obsToCalcIndex[i + 1] += 1;
                    }
                    else
                    {
                        if (obsToCalcIndex[i + 1] < calcPlanes.Count - 1)
                            obsToCalcIndex[i + 1] += 1;
                        else if (obsToCalcIndex[i] > 0)
                            obsToCalcIndex[i] -= 1;
                    }
                    i = -1;//値を戻してやり直し
                }
            }

            //重複チェックをくぐり抜けたら指数を配当
            for (int i = 0; i < condition.SortedD.Length; i++)
            {
                obs[i].H = calcPlanes[obsToCalcIndex[i]].H;
                obs[i].K = calcPlanes[obsToCalcIndex[i]].K;
                obs[i].L = calcPlanes[obsToCalcIndex[i]].L;
            }

            //最小2乗法によるフィッティング。
            c = RefineCellParameter(condition.CrystalSystem, obs);
            c.R = Math.Sqrt(c.SigmaDQ / condition.TotalWeight) * calcPlanes.Count / condition.SortedD.Length;

            //最後にobs.Dを計算しなおす
            SinAlpha = Math.Sin(c.Alpha); SinBeta = Math.Sin(c.Beta); SinGamma = Math.Sin(c.Gamma);
            CosAlpha = Math.Cos(c.Alpha); CosBeta = Math.Cos(c.Beta); CosGamma = Math.Cos(c.Gamma);
            a2 = c.A * c.A; b2 = c.B * c.B; c2 = c.C * c.C;
            sigma11 = b2 * c2 * SinAlpha * SinAlpha;
            sigma22 = c2 * a2 * SinBeta * SinBeta;
            sigma33 = a2 * b2 * SinGamma * SinGamma;
            sigma23 = a2 * c.B * c.C * (CosBeta * CosGamma - CosAlpha);
            sigma31 = c.A * b2 * c.C * (CosGamma * CosAlpha - CosBeta);
            sigma12 = c.A * c.B * c2 * (CosAlpha * CosBeta - CosGamma);
            CellVolumeSqure = a2 * b2 * c2 * (1 - CosAlpha * CosAlpha - CosBeta * CosBeta - CosGamma * CosGamma + 2 * CosAlpha * CosBeta * CosGamma);
            for (int i = 0; i < obs.Length; i++)
                obs[i].D = Math.Sqrt(1.0 / (obs[i].H * obs[i].H * sigma11 + obs[i].K * obs[i].K * sigma22 + obs[i].L * obs[i].L * sigma33 + 2 * obs[i].K * obs[i].L * sigma23 + 2 * obs[i].L * obs[i].H * sigma31 + 2 * obs[i].H * obs[i].K * sigma12) * CellVolumeSqure);

            return c;
        }

        #region 261111Cl 変更前 RefineCellParameter (MathNet で n×n の対角行列 W を作り Qt*W*Q を計算)
        //private Candidate RefineCellParameter(int system, Plane[] p)
        //{

        //    double a = 0, b = 0, c = 0, alpha = 0, beta = 0, gamma = 0, V = 0;
        //    double sigmaDQ = double.PositiveInfinity;
        //    int column = p.Length;
        //    Matrix<double> inv;

        //    // 260712Cl 記法近代化: switch文→switch式
        //    int unk = system switch
        //    {
        //        0 => 6, //triclinic
        //        1 => 4, //monoclinic
        //        2 => 3, //orthorhombic
        //        3 or 4 or 5 => 2, //tetragonal, trigonal, hexagonal
        //        6 => 1, //cubic
        //        _ => 0
        //    };
        //    var Q = new DenseMatrix(column, unk);
        //    var A = new DenseMatrix(column, 1);
        //    var W = new DenseMatrix(column, column);
        //    Matrix<double> C = new DenseMatrix(column, 1);
        //    Matrix<double> Qt = null; //260712Cl 追加: 下の switch 各 case で Q.Transpose() を1回に集約 (case 群はスコープを共有するため式の外で宣言)

        //    switch (system)
        //    {
        //        case 0://
        //            #region triclinic
        //            for (int i = 0; i < column; i++)
        //            {
        //                Q[i, 0] = p[i].H * p[i].H;
        //                Q[i, 1] = p[i].K * p[i].K;
        //                Q[i, 2] = p[i].L * p[i].L;
        //                Q[i, 3] = p[i].K * p[i].L;
        //                Q[i, 4] = p[i].L * p[i].H;
        //                Q[i, 5] = p[i].H * p[i].K;
        //                A[i, 0] = 1 / p[i].D / p[i].D;
        //                W[i, i] = p[i].Weight * p[i].Reliability;
        //            }

        //            Qt = Q.Transpose(); //260712Cl 変更: switch 手前で宣言した Qt へ代入 (Transpose を case 内で1回に集約)
        //            if (!(Qt * W * Q).TryInverse(out inv))
        //                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);

        //            C = inv * Qt * W * A;

        //            double a_star = Math.Sqrt(C[0, 0]);
        //            double b_star = Math.Sqrt(C[1, 0]);
        //            double c_star = Math.Sqrt(C[2, 0]);
        //            double CosAlf_star = C[3, 0] / (2 * b_star * c_star);
        //            double CosBet_star = C[4, 0] / (2 * c_star * a_star);
        //            double CosGam_star = C[5, 0] / (2 * a_star * b_star);
        //            double Alf_star = Math.Acos(CosAlf_star);
        //            double Bet_star = Math.Acos(CosBet_star);
        //            double Gam_star = Math.Acos(CosGam_star);
        //            double V_star = a_star * b_star * c_star
        //                * Math.Sqrt(1 - CosAlf_star * CosAlf_star - CosBet_star * CosBet_star - CosGam_star * CosGam_star + 2 * CosAlf_star * CosBet_star * CosGam_star);

        //            V = 1 / V_star;

        //            a = b_star * c_star * Math.Sin(Alf_star) / V_star;
        //            b = c_star * a_star * Math.Sin(Bet_star) / V_star;
        //            c = a_star * b_star * Math.Sin(Gam_star) / V_star;
        //            alpha = Math.Asin(a_star / b / c / V_star);
        //            beta = Math.Asin(b_star / c / a / V_star);
        //            gamma = Math.Asin(c_star / a / b / V_star);


        //            if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
        //              && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alpha) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
        //              && Math.Abs(CosGam_star - (Math.Cos(alpha) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
        //            {

        //            }
        //            else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
        //              && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alpha) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
        //              && Math.Abs(CosGam_star - (-Math.Cos(alpha) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
        //            {
        //                alpha = Math.PI - alpha;
        //            }
        //            else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
        //                && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alpha) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
        //                && Math.Abs(CosGam_star - (-Math.Cos(alpha) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
        //            {
        //                beta = Math.PI - beta;
        //            }
        //            else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
        //                && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alpha) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
        //                && Math.Abs(CosGam_star - (Math.Cos(alpha) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
        //            {
        //                gamma = Math.PI - gamma;
        //            }
        //            else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
        //                && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alpha) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
        //                && Math.Abs(CosGam_star - (-Math.Cos(alpha) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
        //            {
        //                beta = Math.PI - beta; gamma = Math.PI - gamma;
        //            }
        //            else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
        //                && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alpha) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
        //                && Math.Abs(CosGam_star - (-Math.Cos(alpha) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
        //            {
        //                alpha = Math.PI - alpha; gamma = Math.PI - gamma;
        //            }
        //            else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
        //                && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alpha) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
        //                && Math.Abs(CosGam_star - (Math.Cos(alpha) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
        //            {
        //                alpha = Math.PI - alpha; beta = Math.PI - beta;
        //            }
        //            else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
        //                && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alpha) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
        //                && Math.Abs(CosGam_star - (Math.Cos(alpha) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
        //            {
        //                alpha = Math.PI - alpha; beta = Math.PI - beta; gamma = Math.PI - gamma;
        //            }
        //            break;
        //        #endregion

        //        case 1: //
        //            #region monoclinic
        //            for (int i = 0; i < column; i++)
        //            {
        //                Q[i, 0] = p[i].H * p[i].H;
        //                Q[i, 1] = p[i].K * p[i].K;
        //                Q[i, 2] = p[i].L * p[i].L;
        //                Q[i, 3] = p[i].L * p[i].H;
        //                A[i, 0] = 1 / p[i].D / p[i].D;
        //                W[i, i] = p[i].Weight * p[i].Reliability;
        //            }

        //            Qt = Q.Transpose(); //260712Cl 変更: switch 手前で宣言した Qt へ代入 (Transpose を case 内で1回に集約)
        //            if (!(Qt * W * Q).TryInverse(out inv))
        //                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);

        //            C = inv * Qt * W * A;

        //            beta = Math.Acos(-C[3, 0] / 2 / Math.Sqrt(C[0, 0] * C[2, 0]));
        //            a = Math.Sqrt(1 / C[0, 0]) / Math.Sin(beta);
        //            b = Math.Sqrt(1 / C[1, 0]);
        //            c = Math.Sqrt(1 / C[2, 0]) / Math.Sin(beta);
        //            alpha = gamma = Math.PI / 2;
        //            V = a * b * c * Math.Sin(beta);
        //            break;
        //        #endregion

        //        case 2: //
        //            #region orthorhombic
        //            for (int i = 0; i < column; i++)
        //            {
        //                Q[i, 0] = p[i].H * p[i].H;
        //                Q[i, 1] = p[i].K * p[i].K;
        //                Q[i, 2] = p[i].L * p[i].L;
        //                A[i, 0] = 1 / p[i].D / p[i].D;
        //                W[i, i] = p[i].Weight * p[i].Reliability;
        //            }
        //            Qt = Q.Transpose(); //260712Cl 変更: switch 手前で宣言した Qt へ代入 (Transpose を case 内で1回に集約)
        //            if (!(Qt * W * Q).TryInverse(out inv))
        //                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
        //            C = inv * Qt * W * A;

        //            a = Math.Sqrt(1 / C[0, 0]);
        //            b = Math.Sqrt(1 / C[1, 0]);
        //            c = Math.Sqrt(1 / C[2, 0]);
        //            alpha = beta = gamma = Math.PI / 2;
        //            V = a * b * c;
        //            break;
        //        #endregion

        //        case 3:
        //            #region tetragonal
        //            for (int i = 0; i < column; i++)
        //            {
        //                Q[i, 0] = p[i].H * p[i].H + p[i].K * p[i].K;
        //                Q[i, 1] = p[i].L * p[i].L;
        //                A[i, 0] = 1 / p[i].D / p[i].D;
        //                W[i, i] = p[i].Weight * p[i].Reliability;
        //            }

        //            Qt = Q.Transpose(); //260712Cl 変更: switch 手前で宣言した Qt へ代入 (Transpose を case 内で1回に集約)
        //            if (!(Qt * W * Q).TryInverse(out inv))
        //                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
        //            C = inv * Qt * W * A;

        //            a = b = Math.Sqrt(1 / C[0, 0]);
        //            c = Math.Sqrt(1 / C[1, 0]);
        //            alpha = beta = gamma = Math.PI / 2;
        //            V = a * a * c;
        //            break;
        //        #endregion

        //        case 4://trigonal
        //            #region trigonal
        //            for (int i = 0; i < column; i++)
        //            {
        //                Q[i, 0] = 4.0 / 3.0 * (p[i].H * p[i].H + p[i].K * p[i].K + p[i].H * p[i].K);
        //                Q[i, 1] = p[i].L * p[i].L;
        //                A[i, 0] = 1 / p[i].D / p[i].D;
        //                W[i, i] = p[i].Weight * p[i].Reliability;
        //            }
        //            Qt = Q.Transpose(); //260712Cl 変更: switch 手前で宣言した Qt へ代入 (Transpose を case 内で1回に集約)
        //            if (!(Qt * W * Q).TryInverse(out inv))
        //                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
        //            C = inv * Qt * W * A;

        //            a = b = Math.Sqrt(1 / C[0, 0]);
        //            c = Math.Sqrt(1 / C[1, 0]);
        //            alpha = beta = Math.PI / 2;
        //            gamma = Math.PI / 1.5;
        //            V = a * a * c * Math.Sqrt(3) / 2;
        //            break;
        //        #endregion

        //        case 5://hexagonal
        //            #region hexagonal
        //            for (int i = 0; i < column; i++)
        //            {
        //                Q[i, 0] = 4.0 / 3.0 * (p[i].H * p[i].H + p[i].K * p[i].K + p[i].H * p[i].K);
        //                Q[i, 1] = p[i].L * p[i].L;
        //                A[i, 0] = 1 / p[i].D / p[i].D;
        //                W[i, i] = p[i].Weight * p[i].Reliability;
        //            }
        //            Qt = Q.Transpose(); //260712Cl 変更: switch 手前で宣言した Qt へ代入 (Transpose を case 内で1回に集約)
        //            if (!(Qt * W * Q).TryInverse(out inv))
        //                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
        //            C = inv * Qt * W * A;

        //            a = b = Math.Sqrt(1 / C[0, 0]);
        //            c = Math.Sqrt(1 / C[1, 0]);
        //            alpha = beta = Math.PI / 2;
        //            gamma = Math.PI / 1.5;
        //            V = a * a * c * Math.Sqrt(3) / 2;
        //            break;
        //        #endregion

        //        case 6://cubic
        //            #region cubic
        //            for (int i = 0; i < column; i++)
        //            {
        //                Q[i, 0] = p[i].H * p[i].H + p[i].K * p[i].K + p[i].L * p[i].L;
        //                A[i, 0] = 1 / p[i].D / p[i].D;
        //                W[i, i] = p[i].Weight * p[i].Reliability;
        //            }
        //            Qt = Q.Transpose(); //260712Cl 変更: switch 手前で宣言した Qt へ代入 (Transpose を case 内で1回に集約)
        //            if (!(Qt * W * Q).TryInverse(out inv))
        //                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
        //            C = inv * Qt * W * A;

        //            a = b = c = Math.Sqrt(1 / C[0, 0]);
        //            alpha = beta = gamma = Math.PI / 2;
        //            V = a * a * a;
        //            break;
        //            #endregion
        //    }
        //    if (double.IsNaN(a) || double.IsNaN(b) || double.IsNaN(c) || double.IsNaN(alpha) || double.IsNaN(beta) || double.IsNaN(gamma) || double.IsNaN(V))
        //        return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
        //    else
        //    {
        //        var res = Q * C - A; //260712Cl 残差ベクトルを再利用 (旧: (C.Transpose() * Q.Transpose() - A.Transpose()) * W * (Q * C - A))
        //        sigmaDQ = (res.Transpose() * W * res)[0, 0];
        //        return new Candidate(a, b, c, alpha, beta, gamma, V, sigmaDQ, 0, p);
        //    }
        //}
        #endregion

        // 261111Cl 変更: 旧は MathNet で n×n の対角行列 W を作って (Qt*W*Q)⁻¹ * Qt*W*A を計算していた (n = 観測ピーク数)。
        //   正規方程式 N = Σ w·q·qᵀ (unk×unk, ≤ 6×6) と rhs = Σ w·q·a を直接累積し、部分ピボット付きの消去で N·C = rhs を解く形に変更。
        //   旧の TryInverse は行列式が厳密に 0 のときだけ失敗していたので、ピボットが厳密に 0 のときだけ失敗とする。
        //   残差 sigmaDQ = Σ w·(q·C − a)² (旧: resᵀ W res)。結果は丸め誤差の範囲で旧と一致 (比較ハーネスで確認)
        private Candidate RefineCellParameter(int system, Plane[] p)
        {
            double a = 0, b = 0, c = 0, alpha = 0, beta = 0, gamma = 0, V = 0;
            double sigmaDQ = double.PositiveInfinity;
            int column = p.Length;

            int unk = system switch
            {
                0 => 6, //triclinic
                1 => 4, //monoclinic
                2 => 3, //orthorhombic
                3 or 4 or 5 => 2, //tetragonal, trigonal, hexagonal
                6 => 1, //cubic
                _ => 0
            };

            // 計画行列の 1 行 (旧の Q[i, *]) を作る。式は旧の各 case と同じ (整数の積・和をとってから double にする)
            static void fillQ(int system, in Plane pl, Span<double> q) // 261111Cl 追加
            {
                switch (system)
                {
                    case 0: q[0] = pl.H * pl.H; q[1] = pl.K * pl.K; q[2] = pl.L * pl.L; q[3] = pl.K * pl.L; q[4] = pl.L * pl.H; q[5] = pl.H * pl.K; break; //triclinic
                    case 1: q[0] = pl.H * pl.H; q[1] = pl.K * pl.K; q[2] = pl.L * pl.L; q[3] = pl.L * pl.H; break; //monoclinic
                    case 2: q[0] = pl.H * pl.H; q[1] = pl.K * pl.K; q[2] = pl.L * pl.L; break; //orthorhombic
                    case 3: q[0] = pl.H * pl.H + pl.K * pl.K; q[1] = pl.L * pl.L; break; //tetragonal
                    case 4: case 5: q[0] = 4.0 / 3.0 * (pl.H * pl.H + pl.K * pl.K + pl.H * pl.K); q[1] = pl.L * pl.L; break; //trigonal, hexagonal
                    case 6: q[0] = pl.H * pl.H + pl.K * pl.K + pl.L * pl.L; break; //cubic
                }
            }

            Span<double> N = stackalloc double[36]; // 行の幅は 6 で固定 (N[k * 6 + l])
            Span<double> rhs = stackalloc double[6];
            Span<double> q = stackalloc double[6];
            Span<double> C = stackalloc double[6];
            N.Clear(); rhs.Clear(); q.Clear(); C.Clear();

            for (int i = 0; i < column; i++)
            {
                fillQ(system, p[i], q);
                double w = p[i].Weight * p[i].Reliability, ai = 1 / p[i].D / p[i].D;
                for (int k = 0; k < unk; k++)
                {
                    double wq = q[k] * w;
                    rhs[k] += wq * ai;
                    for (int l = 0; l < unk; l++)
                        N[k * 6 + l] += wq * q[l];
                }
            }

            // 前進消去 (部分ピボット)
            for (int k = 0; k < unk; k++)
            {
                int piv = k;
                double max = Math.Abs(N[k * 6 + k]);
                for (int r = k + 1; r < unk; r++)
                    if (Math.Abs(N[r * 6 + k]) > max) { max = Math.Abs(N[r * 6 + k]); piv = r; }
                if (max == 0) // 旧の TryInverse と同じく、行列式が厳密に 0 のときだけ失敗
                    return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
                if (piv != k)
                {
                    for (int l = k; l < unk; l++)
                        (N[k * 6 + l], N[piv * 6 + l]) = (N[piv * 6 + l], N[k * 6 + l]);
                    (rhs[k], rhs[piv]) = (rhs[piv], rhs[k]);
                }
                for (int r = k + 1; r < unk; r++)
                {
                    double f = N[r * 6 + k] / N[k * 6 + k];
                    for (int l = k; l < unk; l++)
                        N[r * 6 + l] -= f * N[k * 6 + l];
                    rhs[r] -= f * rhs[k];
                }
            }
            // 後退代入
            for (int k = unk - 1; k >= 0; k--)
            {
                double s = rhs[k];
                for (int l = k + 1; l < unk; l++)
                    s -= N[k * 6 + l] * C[l];
                C[k] = s / N[k * 6 + k];
            }

            switch (system)
            {
                case 0://
                    #region triclinic
                    double a_star = Math.Sqrt(C[0]);
                    double b_star = Math.Sqrt(C[1]);
                    double c_star = Math.Sqrt(C[2]);
                    double CosAlf_star = C[3] / (2 * b_star * c_star);
                    double CosBet_star = C[4] / (2 * c_star * a_star);
                    double CosGam_star = C[5] / (2 * a_star * b_star);
                    double Alf_star = Math.Acos(CosAlf_star);
                    double Bet_star = Math.Acos(CosBet_star);
                    double Gam_star = Math.Acos(CosGam_star);
                    double V_star = a_star * b_star * c_star
                        * Math.Sqrt(1 - CosAlf_star * CosAlf_star - CosBet_star * CosBet_star - CosGam_star * CosGam_star + 2 * CosAlf_star * CosBet_star * CosGam_star);

                    V = 1 / V_star;

                    a = b_star * c_star * Math.Sin(Alf_star) / V_star;
                    b = c_star * a_star * Math.Sin(Bet_star) / V_star;
                    c = a_star * b_star * Math.Sin(Gam_star) / V_star;
                    alpha = Math.Asin(a_star / b / c / V_star);
                    beta = Math.Asin(b_star / c / a / V_star);
                    gamma = Math.Asin(c_star / a / b / V_star);


                    if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                      && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alpha) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
                      && Math.Abs(CosGam_star - (Math.Cos(alpha) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
                    {

                    }
                    else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                      && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alpha) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
                      && Math.Abs(CosGam_star - (-Math.Cos(alpha) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
                    {
                        alpha = Math.PI - alpha;
                    }
                    else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                        && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alpha) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
                        && Math.Abs(CosGam_star - (-Math.Cos(alpha) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
                    {
                        beta = Math.PI - beta;
                    }
                    else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                        && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alpha) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
                        && Math.Abs(CosGam_star - (Math.Cos(alpha) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
                    {
                        gamma = Math.PI - gamma;
                    }
                    else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) - Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                        && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alpha) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
                        && Math.Abs(CosGam_star - (-Math.Cos(alpha) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
                    {
                        beta = Math.PI - beta; gamma = Math.PI - gamma;
                    }
                    else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                        && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alpha) - Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
                        && Math.Abs(CosGam_star - (-Math.Cos(alpha) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
                    {
                        alpha = Math.PI - alpha; gamma = Math.PI - gamma;
                    }
                    else if (Math.Abs(CosAlf_star - (-Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                        && Math.Abs(CosBet_star - (-Math.Cos(gamma) * Math.Cos(alpha) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
                        && Math.Abs(CosGam_star - (Math.Cos(alpha) * Math.Cos(beta) - Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
                    {
                        alpha = Math.PI - alpha; beta = Math.PI - beta;
                    }
                    else if (Math.Abs(CosAlf_star - (Math.Cos(beta) * Math.Cos(gamma) + Math.Cos(alpha)) / (Math.Sin(beta) * Math.Sin(gamma))) < 0.0000000001
                        && Math.Abs(CosBet_star - (Math.Cos(gamma) * Math.Cos(alpha) + Math.Cos(beta)) / (Math.Sin(gamma) * Math.Sin(alpha))) < 0.0000000001
                        && Math.Abs(CosGam_star - (Math.Cos(alpha) * Math.Cos(beta) + Math.Cos(gamma)) / (Math.Sin(alpha) * Math.Sin(beta))) < 0.0000000001)
                    {
                        alpha = Math.PI - alpha; beta = Math.PI - beta; gamma = Math.PI - gamma;
                    }
                    break;
                #endregion

                case 1: //monoclinic
                    beta = Math.Acos(-C[3] / 2 / Math.Sqrt(C[0] * C[2]));
                    a = Math.Sqrt(1 / C[0]) / Math.Sin(beta);
                    b = Math.Sqrt(1 / C[1]);
                    c = Math.Sqrt(1 / C[2]) / Math.Sin(beta);
                    alpha = gamma = Math.PI / 2;
                    V = a * b * c * Math.Sin(beta);
                    break;

                case 2: //orthorhombic
                    a = Math.Sqrt(1 / C[0]);
                    b = Math.Sqrt(1 / C[1]);
                    c = Math.Sqrt(1 / C[2]);
                    alpha = beta = gamma = Math.PI / 2;
                    V = a * b * c;
                    break;

                case 3: //tetragonal
                    a = b = Math.Sqrt(1 / C[0]);
                    c = Math.Sqrt(1 / C[1]);
                    alpha = beta = gamma = Math.PI / 2;
                    V = a * a * c;
                    break;

                case 4: //trigonal
                case 5: //hexagonal (旧も trigonal と同じ式)
                    a = b = Math.Sqrt(1 / C[0]);
                    c = Math.Sqrt(1 / C[1]);
                    alpha = beta = Math.PI / 2;
                    gamma = Math.PI / 1.5;
                    V = a * a * c * Math.Sqrt(3) / 2;
                    break;

                case 6: //cubic
                    a = b = c = Math.Sqrt(1 / C[0]);
                    alpha = beta = gamma = Math.PI / 2;
                    V = a * a * a;
                    break;
            }
            if (double.IsNaN(a) || double.IsNaN(b) || double.IsNaN(c) || double.IsNaN(alpha) || double.IsNaN(beta) || double.IsNaN(gamma) || double.IsNaN(V))
                return new Candidate(0, 0, 0, 0, 0, 0, 0, double.PositiveInfinity, double.PositiveInfinity, null);
            else
            {
                sigmaDQ = 0;
                for (int i = 0; i < column; i++)
                {
                    fillQ(system, p[i], q);
                    double qc = 0;
                    for (int k = 0; k < unk; k++)
                        qc += q[k] * C[k];
                    double res = qc - 1 / p[i].D / p[i].D;
                    sigmaDQ += res * (p[i].Weight * p[i].Reliability) * res;
                }
                return new Candidate(a, b, c, alpha, beta, gamma, V, sigmaDQ, 0, p);
            }
        }

        private void backgroundWorker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            //TableOutputの情報を元に図を描画する

            Candidate[] candidates = ((Candidate[])e.UserState);

            dataSet1.Tables[1].Rows.Clear();
            for (int i = 0; i < candidates.Length; i++)
                dataSet1.Tables[1].Rows.Add(candidates[i].GenerateRow());

            toolStripStatusLabelTryNumber.Text = string.Format(PdiText.TryNumber, e.ProgressPercentage); //260625Cl 旧: "Try Number: " + e.ProgressPercentage.ToString()
            DrawDistributionMap();
            this.Refresh();
            Application.DoEvents();
        }

        private void backgroundWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            //260712Cl バグ修正: 旧は空実装で、DoWork 内の例外 (Parallel.For の AggregateException 含む) が e.Error に入ったまま黙殺されていた。最低限ユーザーへ通知する。
            if (e.Error != null)
                MessageBox.Show(e.Error.Message, "Cell finder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void loadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            //OpenFileDialog dlg = new OpenFileDialog(); // (260624Ch) 旧: Dialog が未破棄
            using var dlg = new OpenFileDialog(); // (260624Ch)

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    //StreamReader reader = new StreamReader(dlg.FileName, Encoding.GetEncoding("UTF-8")); // (260624Ch) 旧: 例外時に Close されない
                    var strList = File.ReadAllLines(dlg.FileName, Encoding.UTF8); //260712Cl StreamReaderループ→File.ReadAllLines

                    dataSet1.Tables[0].Rows.Clear();
                    Candidates.Clear();
                    for (int i = 3; i < strList.Length; i++)
                        dataSet1.Tables[0].Rows.Add(Convert.ToDouble(strList[i]), "High", true); //260712Cl new object[]→params
                }
                catch { }
            }

        }



        private void dataGridViewResult_CurrentCellChanged(object sender, EventArgs e)
        {

        }

        private void dataGridViewResult_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                //Plane[] p = (Plane[])(dataSet1.Tables[1].Rows[e.RowIndex][9]); // 261124Cl 変更前: 結果表を列見出しで並べ替えると別の候補を取っていた
                if (dataGridViewResult.Rows[e.RowIndex].DataBoundItem is not DataRowView view) return; // 261124Cl 変更
                Plane[] p = (Plane[])view.Row[9];
                // 261124Cl 変更前: 表の全行に p[i] を順に書いていた。p は探索に使った「チェック済みの d を降順」に並ぶので、
                //   未チェック行があると末尾で範囲外例外になり、入力順が違えば hkl と残差が別の行に付いていた
                //for (int i = 0; i < dataSet1.Tables[0].Rows.Count; i++)
                //{
                //    dataSet1.Tables[0].Rows[i][3] = p[i].H;
                //    dataSet1.Tables[0].Rows[i][4] = p[i].K;
                //    dataSet1.Tables[0].Rows[i][5] = p[i].L;
                //    dataSet1.Tables[0].Rows[i][6] = p[i].D * 10;
                //    dataSet1.Tables[0].Rows[i][7] = (double)dataSet1.Tables[0].Rows[i][0] - p[i].D * 10;
                //}
                // 261124Cl 変更: 探索開始時に覚えた行 (searchedRows) と p を対応させる。使わなかった行は空にする。
                //   探索後に入力の行・d・チェックが変わっていたら、古い候補を別の行に書かないよう何もしない
                if (p == null) return;
                var rows = dataSet1.Tables[0].Rows;
                for (int i = 0; i < rows.Count; i++)
                    for (int col = 3; col <= 7; col++)
                        rows[i][col] = DBNull.Value;
                if (searchedRows.Length != p.Length) return;
                foreach (var (row, d) in searchedRows)
                    if (row >= rows.Count || rows[row][2] is not true || rows[row][0] is not double v || v != d)
                        return;
                for (int n = 0; n < searchedRows.Length; n++)
                {
                    var row = rows[searchedRows[n].Row];
                    row[3] = p[n].H;
                    row[4] = p[n].K;
                    row[5] = p[n].L;
                    row[6] = p[n].D * 10;
                    row[7] = (double)row[0] - p[n].D * 10;
                }
                Application.DoEvents();
            }

            DrawDistributionMap();
            distributionGraphControl1.SelectedIndex = e.RowIndex;
        }
        private void comboBoxX_SelectedIndexChanged(object sender, EventArgs e)
        {
            DrawDistributionMap();
        }

        private void comboBoxY_SelectedIndexChanged(object sender, EventArgs e)
        {
            DrawDistributionMap();
        }




        private void DrawDistributionMap()
        {
            if (dataSet1.Tables[1].Rows.Count < 1) return;
            double minR = (double)dataSet1.Tables[1].Rows[0][8];

            double maxR = (double)dataSet1.Tables[1].Rows[^1][8]; //260712Cl Count-1→^1

            //pictureBoxに分布を描く
            distributionGraphControl1.ClearData();
            for (int i = dataSet1.Tables[1].Rows.Count - 1; i >= 0; i--)
            {
                // 260712Cl 記法近代化: switch文→switch式 (x, y)
                double x = comboBoxX.Text switch
                {
                    "a" => (double)dataSet1.Tables[1].Rows[i][0],
                    "b" => (double)dataSet1.Tables[1].Rows[i][1],
                    "c" => (double)dataSet1.Tables[1].Rows[i][2],
                    "α" => (double)dataSet1.Tables[1].Rows[i][3],
                    "β" => (double)dataSet1.Tables[1].Rows[i][4],
                    "γ" => (double)dataSet1.Tables[1].Rows[i][5],
                    _ => 0
                };
                double y = comboBoxY.Text switch
                {
                    "a" => (double)dataSet1.Tables[1].Rows[i][0],
                    "b" => (double)dataSet1.Tables[1].Rows[i][1],
                    "c" => (double)dataSet1.Tables[1].Rows[i][2],
                    "α" => (double)dataSet1.Tables[1].Rows[i][3],
                    "β" => (double)dataSet1.Tables[1].Rows[i][4],
                    "γ" => (double)dataSet1.Tables[1].Rows[i][5],
                    _ => 0
                };
                double r = (double)dataSet1.Tables[1].Rows[i][8];
                int index = Math.Clamp((int)(65535 * ((maxR - r) / (maxR - minR))), 0, 65535); //260712Cl 手動範囲制限→Math.Clamp

                distributionGraphControl1.AddData(new PointD(x, y), 5, 5, color[index], color[index], 0, false);

            }
            distributionGraphControl1.Initialize();
            distributionGraphControl1.Draw();
        }

        private void buttonSendToAtomicPositionFinder_Click(object sender, EventArgs e)
        {

        }

        private void FormCellFinder_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.FormOwnerClosing) return; // 261201Cl 追加: 主画面が閉じるときは主画面に任せる (終了を取り消したときに、この画面だけ隠れないように)
            e.Cancel = true;
            formMain.toolStripButtonCellFinder.Checked = false;

        }

    }
}
