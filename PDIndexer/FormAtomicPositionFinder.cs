using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Crystallography;
using Crystallography.Controls;
using System.Diagnostics;

namespace PDIndexer
{
    public partial class FormAtomicPositionFinder : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
    {
        public int Step = 0;

        public FormMain formMain;

        public List<NumericBox> numericTexBox = []; //260317Cl new List<NumericBox>() → []
        public List<Label> label = []; //260317Cl new List<Label>() → []

        public FormAtomicPositionFinder()
        {
            InitializeComponent();
            HelpPage = "6-fitting-diffraction-peaks"; //260604Cl 追加: F1で該当オンラインマニュアルを開く
            //260625Cl 追加: 操作状態ボタンの idle ラベルを現 UI カルチャ訳で初期化 (実行中は Stop! にトグル)。
            //  buttonStart の Designer 既定 "Find" もここで "Start" に統一 (停止後リセット表記と揃える)。
            buttonStart.Text = PdiText.Start;
            buttonResume.Text = PdiText.Resume;

            #region 化学組成タブのコントロール類を配置する
            int startX = 0;
            int startY = 20;
            int intervalX = 49;
            int intervalY = 20;
            labelLanthanoid1.Font = labelLanthanoid2.Font = labelActinoid1.Font = labelActinoid2.Font =
                new System.Drawing.Font("Arial", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));

            // 260531Cl 追加: 動的生成する周期表の元素入力箱に共通ツールチップを付与(localize 用にリソースから取得)
            var elemTipRm = new System.ComponentModel.ComponentResourceManager(typeof(FormAtomicPositionFinder));
            string elemTip = elemTipRm.GetString("numericTexBox.SharedToolTip");

            //260712Cl 224個の同一Fontを共有1インスタンスに集約
            var arialFont = new Font("Arial", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            for (int i = 0; i < 112; i++)
            {
                numericTexBox.Add(new NumericBox());
                label.Add(new Label());
                numericTexBox[i].Size = new Size(29, 20);
                label[i].Size = new Size(22, 20);
                label[i].ForeColor = Color.Blue; ;
                numericTexBox[i].Font = arialFont; //260712Cl 共有Fontインスタンス
                label[i].Font = arialFont;
                label[i].TextAlign = ContentAlignment.MiddleRight;

                if (i != 0)
                {
                    this.tabPage2.Controls.Add(numericTexBox[i]);
                    this.tabPage2.Controls.Add(label[i]);
                    numericTexBox[i].ValueChanged += numerictextBoxElement_ValueChanged; //260712Cl メソッドグループ変換
                    toolTip.SetToolTip(numericTexBox[i], elemTip); // 260531Cl 追加: 元素入力箱の共通ツールチップ
                }
            }

            label[1].Location = new Point(startX, startY);//H
            label[2].Location = new Point(startX + intervalX * 17, startY);//He
            label[3].Location = new Point(startX, startY + intervalY);//Li
            label[4].Location = new Point(intervalX, startY + intervalY);//Be
            for (int i = 05; i <= 10; i++) label[i].Location = new Point(startX + (i + 7) * intervalX, startY + intervalY);//B~Ne
            for (int i = 11; i <= 12; i++) label[i].Location = new Point(startX + (i - 11) * intervalX, startY + intervalY * 2);//Na~Mg
            for (int i = 13; i <= 18; i++) label[i].Location = new Point(startX + (i - 1) * intervalX, startY + intervalY * 2);//Al~Ar
            for (int i = 19; i <= 36; i++) label[i].Location = new Point(startX + (i - 19) * intervalX, startY + intervalY * 3);//K~Kr
            for (int i = 37; i <= 54; i++) label[i].Location = new Point(startX + (i - 37) * intervalX, startY + intervalY * 4);//Rb~Xe
            for (int i = 55; i <= 56; i++) label[i].Location = new Point(startX + (i - 55) * intervalX, startY + intervalY * 5);//Cs~Ba
            labelLanthanoid1.Location = new Point(startX + (int)(intervalX * 2.5), startY + intervalY * 5);
            for (int i = 72; i <= 86; i++) label[i].Location = new Point(startX + (i - 69) * intervalX, startY + intervalY * 5);//Hf~Rn
            for (int i = 87; i <= 88; i++) label[i].Location = new Point(startX + (i - 87) * intervalX, startY + intervalY * 6);//Fr~Ra
            labelActinoid1.Location = new Point(startX + (int)(intervalX * 2.5), startY + intervalY * 6);
            for (int i = 104; i <= 111; i++) label[i].Location = new Point(startX + (i - 101) * intervalX, startY + intervalY * 6);//Rf~Rg

            labelLanthanoid2.Location = new Point(startX + (int)(intervalX * 1.5), startY + intervalY * 7 + 5);
            for (int i = 57; i <= 71; i++) label[i].Location = new Point(startX + (i - 54) * intervalX, startY + intervalY * 7 + 5);//La~Lu
            labelActinoid2.Location = new Point(startX + (int)(intervalX * 1.5), startY + intervalY * 8 + 5);
            for (int i = 89; i <= 103; i++) label[i].Location = new Point(startX + (i - 86) * intervalX, startY + intervalY * 8 + 5);//Ac~Lr

            for (int i = 0; i <= 111; i++)
                numericTexBox[i].Location = new Point(label[i].Location.X + label[i].Width + 2, label[i].Location.Y);

            #region テキストの設定
            // 260712Cl 記法近代化: 元素記号の代入111行を collection expression 配列 + ループに集約
            string[] symbols = ["", "H", "He", "Li", "Be", "B", "C", "N", "O", "F", "Ne",
                "Na", "Mg", "Al", "Si", "P", "S", "Cl", "Ar", "K", "Ca",
                "Sc", "Ti", "V", "Cr", "Mn", "Fe", "Co", "Ni", "Cu", "Zn",
                "Ga", "Ge", "As", "Se", "Br", "Kr", "Rb", "Sr", "Y", "Zr",
                "Nb", "Mo", "Tc", "Ru", "Rh", "Pd", "Ag", "Cd", "In", "Sn",
                "Sb", "Te", "I", "Xe", "Cs", "Ba", "La", "Ce", "Pr", "Nd",
                "Pm", "Sm", "Eu", "Gd", "Tb", "Dy", "Ho", "Er", "Tm", "Yb",
                "Lu", "Hf", "Ta", "W", "Re", "Os", "Ir", "Pt", "Au", "Hg",
                "Tl", "Pb", "Bi", "Po", "At", "Rn", "Fr", "Ra", "Ac", "Th",
                "Pa", "U", "Np", "Pu", "Am", "Cm", "Bk", "Cf", "Es", "Fm",
                "Md", "No", "Lr", "Rf", "Db", "Sg", "Bh", "Hs", "Mt", "Ds", "Rg"];
            for (int i = 1; i <= 111; i++)
                label[i].Text = symbols[i];

            #endregion

            #endregion

            graphControl1.ClearProfile();
            top1.Color = Color.Red;
            graphControl1.AddProfile(top1);
            top10.Color = Color.Blue;
            graphControl1.AddProfile(top10);
            top100.Color = Color.Green;
            graphControl1.AddProfile(top100);
        }


        #region 化学組成入力テキストボックスが変更されたとき
        bool stopCycling = false;
        //原子の数を指定するテキストボックスが変更されたとき
        void numerictextBoxElement_ValueChanged(object sender, EventArgs e)
        {
            if (stopCycling) return;
            stopCycling = true;

            List<int> constituentsList = []; //260317Cl new List<int>() → []
            double max = 0;
            for (int i = 0; i < numericTexBox.Count; i++)
                if (numericTexBox[i].Value != 0)
                {
                    constituentsList.Add(i);
                    max = Math.Max(max, numericTexBox[i].Value);
                }

            int z = 1;
            for (int i = (int)max; i >= 2; i--)
            {
                bool reducible = true;
                for (int j = 0; j < constituentsList.Count; j++)
                    if (numericTexBox[constituentsList[j]].Value % i != 0)
                        reducible = false;
                if (reducible)
                {
                    z = i;
                    break;
                }
            }

            string formula = "";
            string formulaInUnitCell = "";
            for (int i = 0; i < constituentsList.Count; i++)
            {

                if (formula != "") formula += " ";
                if (numericTexBox[constituentsList[i]].Value / z == 1)
                    formula += label[constituentsList[i]].Text;
                else
                    formula += label[constituentsList[i]].Text + (numericTexBox[constituentsList[i]].Value / z).ToString();

                if (formulaInUnitCell != "") formulaInUnitCell += " ";
                if (numericTexBox[constituentsList[i]].Value == 1)
                    formulaInUnitCell += label[constituentsList[i]].Text;
                else
                    formulaInUnitCell += label[constituentsList[i]].Text + (numericTexBox[constituentsList[i]].Value).ToString();


            }
            textBoxInputFormula.Text = formula;
            textBoxFormula.Text = formulaInUnitCell;
            numericUpDownZ.Value = (decimal)z;
            stopCycling = false;

        }


        private void textBoxInputFormula_TextChanged(object sender, EventArgs e)
        {
            if (stopCycling) return;
            stopCycling = true;

            //入力された文字列から化学組成を割り出す

            //まず数字と原子の間にスペースをいれる
            string inputFormula = textBoxInputFormula.Text;
            for (int i = 0; i < inputFormula.Length - 1; i++)
                if (inputFormula[i] is >= '0' and <= '9' && inputFormula[i + 1] is >= 'A' and <= 'z') //260712Cl 関係パターン
                    inputFormula = inputFormula.Insert(i + 1, " ");//数字とアルファベットが並んでいたらスペースを挿入

            //スペース区切りで分割
            List<string> dividedFormula = new List<string>(inputFormula.Split(' ', StringSplitOptions.RemoveEmptyEntries)); //260317Cl new char[] → char

            List<object> temp2 = []; //260317Cl new List<object>() → []

            //文字列が2つ以上の元素名で構成されていたら分割
            // for (int i = 0; i < dividedFormula.Count; i++) // (261106Ch) Previous unlabeled token loop.
            tokens: for (int i = 0; i < dividedFormula.Count; i++) // (261106Ch) A match advances this loop directly.
            {
                if (dividedFormula[i][0] is >= 'A' and <= 'z')//最初がアルファベットで始まっていたら //260712Cl 関係パターン
                {
                    // bool flag = false; // (261106Ch) Matching now continues the labeled outer loop.
                    // for (int j = dividedFormula[i].Length; j > 0 && flag == false; j--) // (261106Ch) Previous flag condition.
                    for (int j = dividedFormula[i].Length; j > 0; j--)
                        for (int k = 0; k < label.Count; k++)
                            if (dividedFormula[i].Substring(0, j).ToLower() == label[k].Text.ToLower())
                            {
                                temp2.Add(k);
                                // flag = true; // (261106Ch) Replaced by continue tokens after the optional split.
                                if (j != dividedFormula[i].Length)
                                {
                                    dividedFormula.Insert(i, dividedFormula[i][..j]); //260712Cl Substring → 範囲演算子
                                    dividedFormula[i + 1] = dividedFormula[i + 1][j..];
                                }
                                // break; // (261106Ch) Previously exited only the innermost search.
                                continue tokens; // (261106Ch) Preserve the token loop increment after a successful match.
                            }
                    // if (flag == false) // (261106Ch) Only an unsuccessful search reaches this point.
                    dividedFormula.RemoveAt(i--);
                }
                else
                {
                    //260712Cl try/catch+Convert.ToDouble → double.TryParse
                    if (double.TryParse(dividedFormula[i], out var d))
                        temp2.Add(d);
                }
            }

            for (int i = 0; i < numericTexBox.Count; i++)
                numericTexBox[i].Value = 0;

            string formulaInUnitCell = "";
            for (int i = 0; i < temp2.Count; i++)
            {
                while (i < temp2.Count && temp2[i] is not int) //260712Cl is パターン
                    temp2.RemoveAt(i);

                if (i < temp2.Count - 1 && temp2[i + 1] is double)//次が数字のときは //260712Cl is パターン
                {
                    numericTexBox[(int)temp2[i]].Value += (double)temp2[i + 1] * (double)numericUpDownZ.Value;

                    if (formulaInUnitCell != "") formulaInUnitCell += " ";
                    if (numericTexBox[(int)temp2[i]].Value == 1)
                        formulaInUnitCell += label[(int)temp2[i]].Text;
                    else
                        formulaInUnitCell += label[(int)temp2[i]].Text + (numericTexBox[(int)temp2[i]].Value).ToString();
                    i++;
                }
                else if ((i < temp2.Count - 1 && temp2[i + 1] is int) || i == temp2.Count - 1)//次が元素のとき、あるいは次がないとき //260712Cl is パターン
                {
                    numericTexBox[(int)temp2[i]].Value += 1.0 * (double)numericUpDownZ.Value;

                    if (formulaInUnitCell != "") formulaInUnitCell += " ";
                    if (numericTexBox[(int)temp2[i]].Value == 1)
                        formulaInUnitCell += label[(int)temp2[i]].Text;
                    else
                        formulaInUnitCell += label[(int)temp2[i]].Text + (numericTexBox[(int)temp2[i]].Value).ToString();
                }
            }
            textBoxFormula.Text = formulaInUnitCell;
            stopCycling = false;
        }


        //イオン半径入力コントロールの配置
        public List<UserControlIonicRadius> ionicRadius = []; //260317Cl new List<UserControlIonicRadius>() → []

        private void textBoxFormula_TextChanged(object sender, EventArgs e)
        {
            ionicRadius.Clear();
            for (int i = 1; i < numericTexBox.Count; i++)
                if (numericTexBox[i].Value > 0)
                {
                    ionicRadius.Add(new UserControlIonicRadius());
                    ionicRadius[^1].Element = label[i].Text;
                    ionicRadius[^1].AtomicNumber = i;

                    ionicRadius[^1].Radius = getIonRadius(i);
                }
            //既に配置済みのものがあれば回収する
            for (int i = 0; i < flowLayoutPanelIonicRadius.Controls.Count; i++)
                for (int j = 0; j < ionicRadius.Count; j++)
                    if (((UserControlIonicRadius)flowLayoutPanelIonicRadius.Controls[i]).Element == ionicRadius[j].Element)
                        ionicRadius[j].Radius = ((UserControlIonicRadius)flowLayoutPanelIonicRadius.Controls[i]).Radius;
            flowLayoutPanelIonicRadius.Controls.Clear();
            for (int j = 0; j < ionicRadius.Count; j++)
                flowLayoutPanelIonicRadius.Controls.Add(ionicRadius[j]);
        }

        #region イオン半径　スイッチ　いずれちゃんと作りなおそう
        private double getIonRadius(int atomicNumber)
        {
            return atomicNumber switch
            {
                1 => 0.001,
                2 => 0.01,
                3 => 0.076,
                4 => 0.027,
                5 => 0.011,
                6 => 0.015,
                7 => 0.016,
                8 => 0.142,
                9 => 0.133,
                10 => 0.001,
                11 => 0.118,
                12 => 0.089,
                13 => 0.039,
                14 => 0.026,
                15 => 0.029,
                16 => 0.184,
                17 => 0.181,
                18 => 0.01,
                19 => 0.151,
                20 => 0.112,
                21 => 0.087,
                22 => 0.042,
                23 => 0.058,
                24 => 0.0615,
                25 => 0.058,
                26 => 0.055,
                27 => 0.061,
                28 => 0.06,
                29 => 0.057,
                30 => 0.074,
                31 => 0.062,
                32 => 0.053,
                33 => 0.046,
                34 => 0.198,
                35 => 0.196,
                36 => 0.01,
                37 => 0.161,
                38 => 0.126,
                39 => 0.09,
                40 => 0.072,
                41 => 0.064,
                42 => 0.059,
                43 => 0.06,
                44 => 0.036,
                45 => 0.055,
                46 => 0.0615,
                47 => 0.094,
                48 => 0.095,
                49 => 0.08,
                50 => 0.069,
                51 => 0.076,
                52 => 0.097,
                53 => 0.22,
                54 => 0.04,
                55 => 0.174,
                56 => 0.142,
                57 => 0.116,
                58 => 0.1143,
                59 => 0.1126,
                60 => 0.0983,
                61 => 0.1093,
                62 => 0.0958,
                63 => 0.125,
                64 => 0.1053,
                65 => 0.104,
                66 => 0.097,
                67 => 0.1015,
                68 => 0.1004,
                69 => 0.0994,
                70 => 0.0868,
                71 => 0.0861,
                72 => 0.071,
                73 => 0.068,
                74 => 0.042,
                75 => 0.055,
                76 => 0.049,
                77 => 0.0625,
                78 => 0.0625,
                79 => 0.085,
                80 => 0.096,
                81 => 0.075,
                82 => 0.129,
                83 => 0.103,
                84 => 0.067,
                85 => 0.062,
                86 => 0.01,
                87 => 0.18,
                88 => 0.17,
                89 => 0.112,
                90 => 0.105,
                91 => 0.09,
                92 => 0.073,
                93 => 0.098,
                94 => 0.096,
                95 => 0.085,
                96 => 0.085,
                97 => 0.083,
                98 => 0.0821,
                _ => 0,
            };
        }

        # endregion

        #endregion


        private void FormAtomicPositionFinder_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.FormOwnerClosing) return; // 261201Cl 追加: 主画面が閉じるときは主画面に任せる (終了を取り消したときに、この画面だけ隠れないように)
            backgroundWorker.CancelAsync();
            e.Cancel = true;
            formMain.toolStripButtonAtomicPositonFinder.Checked = false;
        }

        private void numericTextBoxCellDimension_ValueChanged(object sender, EventArgs e)
        {
            setnumericTextBoxState();
        }

        private void setnumericTextBoxState()
        {
            numericBoxA.ReadOnly = numericBoxB.ReadOnly = numericBoxC.ReadOnly = numericBoxAlpha.ReadOnly = numericBoxBeta.ReadOnly = numericBoxGamma.ReadOnly = false;
            switch (comboBoxCrystalSystem.SelectedIndex)
            {
                case 0: break;
                case 1:
                    numericBoxAlpha.ReadOnly = numericBoxGamma.ReadOnly = true;
                    numericBoxAlpha.Value = numericBoxGamma.Value = 90;
                    break;

                case 2:
                    numericBoxAlpha.ReadOnly = numericBoxBeta.ReadOnly = numericBoxGamma.ReadOnly = true;
                    numericBoxAlpha.Value = numericBoxBeta.Value = numericBoxGamma.Value = 90;

                    break;
                case 3:
                    numericBoxB.ReadOnly = true;
                    numericBoxB.Value = numericBoxA.Value;
                    numericBoxAlpha.ReadOnly = numericBoxBeta.ReadOnly = numericBoxGamma.ReadOnly = true;
                    numericBoxAlpha.Value = numericBoxBeta.Value = numericBoxGamma.Value = 90;
                    break;
                case 4:
                    numericBoxB.ReadOnly = true;
                    numericBoxB.Value = numericBoxA.Value;
                    numericBoxAlpha.ReadOnly = numericBoxBeta.ReadOnly = numericBoxGamma.ReadOnly = true;
                    numericBoxAlpha.Value = numericBoxBeta.Value = 90; numericBoxGamma.Value = 120;
                    break;
                case 5:
                    numericBoxB.ReadOnly = true;
                    numericBoxB.Value = numericBoxA.Value;
                    numericBoxAlpha.ReadOnly = numericBoxBeta.ReadOnly = numericBoxGamma.ReadOnly = true;
                    numericBoxAlpha.Value = numericBoxBeta.Value = 90; numericBoxGamma.Value = 120;
                    break;
                case 6:
                    numericBoxB.ReadOnly = numericBoxC.ReadOnly = true;
                    numericBoxC.Value = numericBoxB.Value = numericBoxA.Value;
                    numericBoxAlpha.ReadOnly = numericBoxBeta.ReadOnly = numericBoxGamma.ReadOnly = true;
                    numericBoxAlpha.Value = numericBoxBeta.Value = numericBoxGamma.Value = 90;
                    break;
            }

        }

        private void comboBoxCrystalSystem_SelectedIndexChanged(object sender, EventArgs e)
        {
            setnumericTextBoxState();

            listBoxSpaceGroupCandidate.Items.Clear();

            for (int i = 0; i < SymmetryStatic.TotalSpaceGroupNumber; i++)
            {
                Symmetry s = SymmetryStatic.Symmetries[i];
                if (s.CrystalSystemNumber == comboBoxCrystalSystem.SelectedIndex + 1)
                {
                    string str = $"{s.SpaceGroupNumber}.{s.SpaceGroupSubNumber}: {s.SpaceGroupHMStr}"; //260712Cl 4行の連結 → 補間1式
                    //260712Cl char版IndexOf(ordinal) + 範囲演算子
                    if (str.IndexOf('=') > 0)
                        str = str[..str.IndexOf('=')];
                    if (str.IndexOf('(') > 0)
                        str = str[..str.IndexOf('(')];
                    if (str.IndexOf("Hex", StringComparison.Ordinal) > 0)
                        str = str[..str.IndexOf("Hex", StringComparison.Ordinal)];
                    str = str.TrimEnd(' '); //260317Cl new char[] → char
                    listBoxSpaceGroupCandidate.Items.Add(str);
                }
            }

        }

        #region 空間群選択のlistBoxのオーナードロー
        // 260712Cl メモリ: DrawItem 毎回生成の4フォントを static フィールドへ巻き上げ (アプリ寿命、Dispose不要)
        private static readonly Font sub = new("Times New Roman", 8f, FontStyle.Regular);
        private static readonly Font italic = new("Times New Roman", 11f, FontStyle.Italic);
        private static readonly Font regular = new("Times New Roman", 11f, FontStyle.Regular);
        private static readonly Font bold = new("Times New Roman", 10f, FontStyle.Bold);
        private void listBox1_DrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            string txt = ((ListBox)sender).Items[e.Index].ToString();

            //下付き文字用フォント
            //Font sub = new Font("Times New Roman", 8f, FontStyle.Regular); // (260624Ch) 旧: Font が未破棄
            //斜体
            //Font italic = new Font("Times New Roman", 11f, FontStyle.Italic); // (260624Ch) 旧: Font が未破棄
            //普通
            //Font regular = new Font("Times New Roman", 11f, FontStyle.Regular); // (260624Ch) 旧: Font が未破棄
            //Font bold = new Font("Times New Roman", 10f, FontStyle.Bold); // (260624Ch) 旧: Font が未破棄
            float xPos = e.Bounds.Left;
            //Brush b = null; // (260624Ch) 旧: 手動 Dispose

            //if ((e.State & DrawItemState.Selected) != DrawItemState.Selected) // (260624Ch) 旧: 例外時に Brush が未破棄
            //    b = new SolidBrush(Color.Black);
            //else
            //    b = new SolidBrush(Color.White);
            var b = (e.State & DrawItemState.Selected) != DrawItemState.Selected
                ? Brushes.Black
                : Brushes.White; //260712Cl キャッシュ済み静的ブラシに置換 (Dispose不要)
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;


            //最初に数値を書く
            //260712Cl IndexOf 3回→1回, 部分文字列を範囲演算子で
            int colon = txt.IndexOf(':');
            string head = txt[..colon];
            e.Graphics.DrawString(head, bold, b, xPos, e.Bounds.Y + 1);
            xPos += e.Graphics.MeasureString(head, bold).Width - 3;

            txt = txt[colon..];

            while (txt.Length > 0)
            {
                if (txt.StartsWith(' ')) //260712Cl StartsWith(char)
                    xPos += 0;
                else if (txt.StartsWith("sub"))//subで始まる時は
                {
                    xPos -= 1;
                    txt = txt[3..]; //260712Cl Substring → 範囲演算子
                    e.Graphics.DrawString(txt[0].ToString(), sub, b, xPos, e.Bounds.Y + 3);
                    xPos += e.Graphics.MeasureString(txt[0].ToString(), sub).Width - 2;
                }

                else if (txt.StartsWith('-'))//-で始まる時は //260712Cl StartsWith(char)
                {
                    float x = e.Graphics.MeasureString(txt[1].ToString(), regular).Width;
                    //e.Graphics.DrawLine(new Pen(b, 1), new PointF(xPos + 2f, e.Bounds.Y + 1), new PointF(x + xPos - 3f, e.Bounds.Y + 1)); // (260624Ch) 旧: Pen が未破棄
                    //260712Cl 幅1の静的ペンに置換 (Dispose不要)
                    var linePen = (e.State & DrawItemState.Selected) != DrawItemState.Selected ? Pens.Black : Pens.White;
                    e.Graphics.DrawLine(linePen, new PointF(xPos + 2f, e.Bounds.Y + 1), new PointF(x + xPos - 3f, e.Bounds.Y + 1));
                }
                else if (txt[0] == '/')
                {
                    xPos -= 1;
                    e.Graphics.DrawString(txt[0].ToString(), regular, b, xPos, e.Bounds.Y);
                    xPos += e.Graphics.MeasureString(txt[0].ToString(), regular).Width - 5;
                }
                else if (txt[0] is (>= '0' and <= '9') or ':') //260712Cl 関係パターン+orパターン
                {
                    e.Graphics.DrawString(txt[0].ToString(), regular, b, xPos, e.Bounds.Y);
                    xPos += e.Graphics.MeasureString(txt[0].ToString(), regular).Width - 2;
                }
                else
                {
                    e.Graphics.DrawString(txt[0].ToString(), italic, b, xPos, e.Bounds.Y);
                    xPos += e.Graphics.MeasureString(txt[0].ToString(), italic).Width - 2;
                }
                txt = txt[1..]; //260712Cl Substring → 範囲演算子
            }

            //b.Dispose(); // (260624Ch) using var に移行


        }
        #endregion

        private void FormAtomicPositionFinder_Load(object sender, EventArgs e)
        {


        }

        private void dataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            //Index
            if (e.RowIndex > -1 && dataSet.DataTableDiffractionData.Rows.Count > e.RowIndex && e.ColumnIndex == 1)
            {
                DataRow dr = dataSet.DataTableDiffractionData.Rows[e.RowIndex];
                double d = (double)dr["d"];

                //結晶の格子定数がきちんと入力されているかどうかをチェック
                if (numericBoxA.Value * numericBoxB.Value * numericBoxC.Value != 0 && numericBoxAlpha.Value * numericBoxBeta.Value * numericBoxGamma.Value != 0)
                {
                    //dの値に近い指数をさがす
                }
            }
        }


        private FindCondition getFindingCondition()
        {
            //空間群が選択されていない、あるいはピークが一つもない、あるいは化学式がないときはそのまま帰る
            if (dataSet.DataTableDiffractionData.Rows.Count < 1 || listBoxSpaceGroupCandidate.SelectedItems.Count < 1 || textBoxFormula.Text == "") return null;

            //ユニットセルあたりの原子の種類、数を求める
            List<int> atomSpecies = []; //260317Cl new List<int>() → []
            List<int> atomNumber = []; //260317Cl new List<int>() → []
            for (int i = 0; i < numericTexBox.Count; i++)
                if (numericTexBox[i].Value != 0)
                {
                    atomSpecies.Add(i);
                    atomNumber.Add((int)numericTexBox[i].Value);
                }

            //DatagridView DiffractionPeakをまず整列
            List<Peak> peak = []; //260317Cl new List<Peak>() → []
            for (int i = 0; i < dataSet.DataTableDiffractionData.Rows.Count; i++)
                peak.Add(new Peak((bool)dataSet.DataTableDiffractionData.Rows[i][0], (double)dataSet.DataTableDiffractionData.Rows[i][1] * 0.1, (double)dataSet.DataTableDiffractionData.Rows[i][2]));
            peak.Sort();
            dataSet.DataTableDiffractionData.Rows.Clear();
            double max = 0;
            for (int i = 0; i < peak.Count; i++)
            {
                max = Math.Max(peak[i].Intensity, max);
                dataSet.DataTableDiffractionData.Rows.Add(peak[i].Check, peak[i].D * 10, peak[i].Intensity, "");
            }
            if (max <= 0) return null;

            //ディフラクションピークを読み取り、peaks配列に格納
            List<PointD> peaks = []; //260317Cl new List<PointD>() → []
            for (int i = 0; i < dataSet.DataTableDiffractionData.Rows.Count; i++)
                if ((bool)dataSet.DataTableDiffractionData.Rows[i][0])
                    peaks.Add(new PointD((double)dataSet.DataTableDiffractionData.Rows[i][1] * 0.1, (double)dataSet.DataTableDiffractionData.Rows[i][2] / max));

            double[] observedIntensity = new double[peaks.Count];
            for (int i = 0; i < peaks.Count; i++)
                observedIntensity[i] = peaks[i].Y;

            //候補となる空間群に属する結晶リストを作成する
            List<Crystal> crystal = []; //260317Cl new List<Crystal>() → []
            for (int i = 0; i < listBoxSpaceGroupCandidate.SelectedItems.Count; i++)
            {
                string tempstr = ((string)listBoxSpaceGroupCandidate.SelectedItems[i]).Split(':')[0]; //260317Cl new char[] → char
                int sg_num = int.Parse(tempstr.Split('.')[0]); //260317Cl Convert.ToInt32 → int.Parse, new char[] → char
                int sg_sub_num = int.Parse(tempstr.Split('.')[1]); //260317Cl Convert.ToInt32 → int.Parse, new char[] → char
                for (int j = 0; j < SymmetryStatic.TotalSpaceGroupNumber; j++)
                {
                    var s = SymmetryStatic.Symmetries[j];
                    if (s.SpaceGroupNumber == sg_num && s.SpaceGroupSubNumber == sg_sub_num)
                        crystal.Add(new Crystal(
                            (numericBoxA.Value / 10.0, numericBoxB.Value / 10.0, numericBoxC.Value / 10.0, numericBoxAlpha.RadianValue, numericBoxBeta.RadianValue, numericBoxGamma.RadianValue)
                            , s.SeriesNumber, "", Color.Black));
                }
            }

            //結晶面の計算
            for (int i = 0; i < crystal.Count; i++)
                //if (radioButtonAngleThreshold.Checked)
                {
                    crystal[i].SetPlanes(double.MaxValue, peaks[^1].X * 0.8, true, true, false, true,HorizontalAxis.Angle,
                        (double)numericUpDownAngleThreshold.Value / 180.0 * Math.PI, waveLengthControl1.WaveLength);
                }
                //else if (radioButtonAngleThreshold.Checked)
                //{
                //    crystal[i].SetPlanes(peaks[peaks.Count - 1].X * 0.8, true, true, false, true, HorizontalAxis.Angle,
                //        (double)numericUpDownAngleThreshold.Value / 180.0 * Math.PI, waveLengthControl1.WaveLength);
                //}

            //ピークの対応表を作る。int[i][j]は、 i番目の空間群候補について、j番目のpeaksと対応する結晶面のindex
            int[][] correspondingPeakList = new int[crystal.Count][];
            for (int i = 0; i < crystal.Count; i++)
            {
                correspondingPeakList[i] = new int[peaks.Count];

                for (int j = 0; j < peaks.Count; j++)
                {
                    double minDif = double.PositiveInfinity;
                    for (int k = 0; k < crystal[i].Plane.Count; k++)
                        if (minDif > Math.Abs(peaks[j].X - crystal[i].Plane[k].d))
                        {
                            minDif = Math.Abs(peaks[j].X - crystal[i].Plane[k].d);
                            correspondingPeakList[i][j] = k;
                        }
                }
                //この対応表にのらないピーク以外のd値をマイナスにして
                for (int k = 0; k < crystal[i].Plane.Count; k++)
                {
                    bool flag = true;
                    for (int j = 0; j < peaks.Count; j++)
                        if (correspondingPeakList[i][j] == k)
                            flag = false;
                    if (flag)
                        crystal[i].Plane[k].d = -1;
                }
                //マイナスのものをけしてしまう
                for (int j = 0; j < crystal[i].Plane.Count; j++)
                    if (crystal[i].Plane[j].d < 0)
                    {
                        crystal[i].Plane.RemoveAt(j);
                        j--;
                    }
            }

            for (int i = 0; i < crystal.Count; i++)
                if (crystal[i].Plane.Count != observedIntensity.Length)
                    crystal.RemoveAt(i--);

            //dataGridにIndexを表示する
            for (int i = 0; i < dataSet.DataTableDiffractionData.Rows.Count && crystal.Count>0 && i < crystal[0].Plane.Count; i++)
                dataSet.DataTableDiffractionData.Rows[i][3] = crystal[0].Plane[i].strHKL;

           
            //dataGridViewDiffractionPeaks. =  crystal[0].Plane[i].strHKL;

            //結晶リストごとに候補となるワイコフ位置リストを作成する
            //candidate[i][j][k][l]はi番目の空間群候補の、j番目のワイコフ配列候補の、k番目の原子がl番目のワイコフ位置に収まる数
            List<int[][][]> candidate = []; //260317Cl new List<int[][][]>() → []
            for (int i = 0; i < crystal.Count; i++)
                candidate.Add(GenerateWyckoff(crystal[i].Symmetry.SeriesNumber, atomNumber.ToArray()).ToArray());

            #region test code
            /*
            string str = "";
            StringBuilder strb = new StringBuilder();
            
            for (int i = 0; i < candidate.Length; i++)
            {
                strb.Append( "空間群" + crystal[i].Symmetry.SpaceGroupHM + "\r\n");
                for (int j = 0; j < candidate[i].Length; j++)
                {
                    strb.Append("  " + (j + 1).ToString() + "番目の候補\r\n");
                    for (int k = 0; k < candidate[i][j].Length; k++)
                    {
                        strb.Append( "    " + label[atomSpecies[k]].Text + ": ");
                        for (int l = 0; l < candidate[i][j][k].Length; l++)
                            if (candidate[i][j][k][l] != 0)
                                strb.Append("        " + SymmetryStatic.WyckoffPositions[crystal[i].Symmetry.SeriesNumber][l].WyckoffLetter + ":" + candidate[i][j][k][l].ToString());
                        strb.Append("\r\n");
                    }
                }
            }
           // MessageBox.Show(strb.ToString());

            Clipboard.SetDataObject(strb.ToString());
            */
            #endregion

            //ワイコフ位置だけが決まっている（原子位置は決まっていない)結晶候補リストを作成
            List<Crystal[]> crystalTemplates = []; //260317Cl new List<Crystal[]>() → []
            var atomSpeciesArray = atomSpecies.ToArray(); //260712Cl 二重ループ外へ巻き上げ
            for (int i = 0; i < candidate.Count; i++)
            {
                crystalTemplates.Add(new Crystal[candidate[i].Length]);
                for (int j = 0; j < candidate[i].Length; j++)
                {
                    crystalTemplates[i][j] = generateCrystalTemplates((Crystal)crystal[i].Clone(), candidate[i][j], atomSpeciesArray); //260712Cl 巻き上げた配列を再利用
                    ConvertCrystalData.SetOpenGL_property(crystalTemplates[i][j]);//描画用のプロパティをセット

                    for (int k = 0; k < crystalTemplates[i][j].Atoms.Length; k++)
                        for (int l = 0; l < ionicRadius.Count; l++)
                            if (ionicRadius[l].AtomicNumber == crystalTemplates[i][j].Atoms[k].AtomicNumber)
                                crystalTemplates[i][j].Atoms[k].Z_err = ionicRadius[l].Radius;//便宜的にイオン半径をZ_errにセット
                }
            }

            for (int i = 0; i < crystalTemplates.Count; i++)
                if (crystalTemplates[i].Length == 0)
                    crystalTemplates.RemoveAt(i--);




            randomizeProb = (double)numericUpDownRandomization.Value * 0.01;
            hybridizeProb = (double)numericUpDownHybridization.Value * 0.01;
            shakingProb = (double)numericUpDownShaking.Value * 0.01;
            radiusAllowance = (double)numericUpDownIonRadiusThreshold.Value * 0.01;

            return new FindCondition(crystalTemplates.ToArray(), observedIntensity);
        }

        private bool isFinding = false; //260625Cl 追加: ボタンラベル文字列での状態判定を bool へ分離 (多言語化でラベルを訳すと "Stop!" 比較が壊れるため)

        private void buttonStart_Click(object sender, EventArgs e)
        {
            if (isFinding) //260625Cl 旧: if (buttonStart.Text == "Stop!")
            {
                isFinding = false; //260625Cl 追加
                buttonStart.Text = PdiText.Start; //260625Cl 旧: buttonStart.Text = "Start";
                buttonResume.Enabled = true;
                backgroundWorker.CancelAsync();
                return;
            }
            FindCondition fc = getFindingCondition();
            if (fc != null)
            {
                top1.Clear();
                top10.Clear();
                top100.Clear();
                graphControl1.Draw(true);

                dataSet.DataTableCrystalCandidates.Rows.Clear();
              fc.Candidates =null;
                

                isFinding = true; //260625Cl 追加
                buttonStart.Text = PdiText.Stop; //260625Cl 旧: buttonStart.Text = "Stop!";
                buttonResume.Enabled = false;

                Step = 0;

                sw.Reset();
                sw.Start();
                backgroundWorker.RunWorkerAsync(fc);
                //ここから検索ルーチンに入る
            }
        }


        private void buttonResume_Click(object sender, EventArgs e)
        {
            FindCondition fc = getFindingCondition();
            if (fc != null)
            {
                List<Crystal> candidates = []; //260317Cl new List<Crystal>() → []
                for (int i = 0; i < dataSet.DataTableCrystalCandidates.Rows.Count; i++)
                    candidates.Add((Crystal)dataSet.DataTableCrystalCandidates.Rows[i][0]);
                isFinding = true; //260625Cl 追加
                buttonStart.Text = PdiText.Stop; //260625Cl 旧: buttonStart.Text = "Stop!";
                buttonResume.Enabled = false; //260626Cl 追加: 二度押しで backgroundWorker が二重起動するのを防ぐ (buttonStart_Click と対称。完了時 line ~1210 / 停止時 ~874 で再有効化)
                fc.Candidates = candidates.ToArray();
                sw.Reset();
                sw.Start();
                backgroundWorker.RunWorkerAsync(fc);
                //ここから検索ルーチンに入る
            }
        }


        public class FindCondition
        {
            public Crystal[] Candidates;
            public Crystal[][] CrystalTemplates;
            public double[] ObservedIntensity;
            public FindCondition(Crystal[][] crystalTemplates, double[] observedIntensity)
            {
                this.CrystalTemplates = crystalTemplates;
                this.ObservedIntensity = observedIntensity;
            }
        }

        private double[] getIntensityArray(Crystal c)
        {
            double[] intensity = new double[c.Plane.Count];
            for (int k = 0; k < c.Plane.Count; k++)
                intensity[k] = c.Plane[k].Intensity;
            return intensity;
        }


        delegate Crystal[] GenerateCrystalsDelegate(int tryNumber, List<Crystal> crystalCandidate);

        int threadTotal = 8;
        private void backgroundWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            
            Crystal[][] crystalTemplates = ((FindCondition)e.Argument).CrystalTemplates;
            if (crystalTemplates.Length == 0) return;
            double[] observedIntensity = ((FindCondition)e.Argument).ObservedIntensity;
            List<Crystal> allCandidate = []; //260317Cl new List<Crystal>() → []
            if (((FindCondition)e.Argument).Candidates != null)
                allCandidate.AddRange(((FindCondition)e.Argument).Candidates);

            //ここから匿名メソッドの作成
            GenerateCrystalsDelegate[] generateCrystal = new GenerateCrystalsDelegate[(int)numericUpDownThreadTotal.Maximum];

            for (int thread = 0; thread < numericUpDownThreadTotal.Maximum; thread++)
                generateCrystal[thread] = (tryNumber, candidates) =>
                {
                    Random r = new Random();
                    for (int count = 0; count < tryNumber; count++)
                    {
                        double rnd = r.NextDouble();
                        if (rnd < randomizeProb)//通常のランダム原子位置結晶作成
                        {
                            int i = r.Next(0, crystalTemplates.Length), j = r.Next(0, crystalTemplates[i].Length);
                            Crystal tempCrystal = (Crystal)crystalTemplates[i][j].Clone();
                            tempCrystal.RandomizeAllAtomicPositionKeepingWykoff(r);
                            if (checkAtomicPosition(tempCrystal))
                            {
                                //tempCrystal.SetPeakIntensity(WaveSource.Xray, WaveColor.Monochrome, waveLengthControl1.WaveLength,null);
                                //tempCrystal.Residual = GetResidualValue(observedIntensity, tempCrystal.Plane); //260712Cl 中間 double[] を排除
                                // 261111Cl 変更: Crystal.Clone は Plane のリストを共有するので、強度の書き込みと残差の読み出しを同じ Plane を持つ結晶どうしで直列化 (並列スレッド間の競合防止)
                                lock (tempCrystal.Plane)
                                {
                                    tempCrystal.SetPeakIntensity(WaveSource.Xray, WaveColor.Monochrome, waveLengthControl1.WaveLength, null);
                                    tempCrystal.Residual = GetResidualValue(observedIntensity, tempCrystal.Plane);
                                }
                                candidates.Add(tempCrystal);
                            }
                        }
                        else if (candidates.Count > 0)
                        {
                            int i = r.Next(r.Next(r.Next(candidates.Count)));
                            if (rnd < randomizeProb + hybridizeProb)//遺伝アルゴリズム リスト中の掛け合わせ
                            {
                                Crystal tempCrystal = hybridizeCrystals([candidates[i], candidates[r.Next(i)]]); //260712Cl collection expression
                                if (checkAtomicPosition(tempCrystal))//原子位置に重なりがなければ
                                {
                                    //tempCrystal.SetPeakIntensity(WaveSource.Xray, WaveColor.Monochrome, waveLengthControl1.WaveLength, null);

                                    //tempCrystal.Residual = GetResidualValue(observedIntensity, getIntensityArray(tempCrystal));
                                    lock (tempCrystal.Plane) // 261111Cl 変更: 共有 Plane の競合防止 (上と同じ)
                                    {
                                        tempCrystal.SetPeakIntensity(WaveSource.Xray, WaveColor.Monochrome, waveLengthControl1.WaveLength, null);
                                        tempCrystal.Residual = GetResidualValue(observedIntensity, getIntensityArray(tempCrystal));
                                    }
                                    if (tempCrystal.Residual < candidates[i].Residual)
                                    {
                                        bool flag = candidates[i].Atoms.Length == tempCrystal.Atoms.Length;
                                        if (flag)
                                            for (int j = 0; j < tempCrystal.Atoms.Length; j++)
                                                if (candidates[i].Atoms[j].WyckoffLeter != tempCrystal.Atoms[j].WyckoffLeter)
                                                    flag = false;
                                        if (flag)//ワイコフ位置まで完全に一致する片親とは。。。
                                            candidates[i] = tempCrystal;//入れ替える
                                        else
                                            candidates.Add(tempCrystal);//ワイコフ位置が一致しない場合は入れ替えない
                                    }
                                }
                            }//遺伝アルゴリズム ここまで

                            else //Shaking 原子位置を微妙に変化させる
                            {
                                Crystal tempCrystal = (Crystal)candidates[i].Clone();
                                tempCrystal.Atoms[r.Next(tempCrystal.Atoms.Length)].ShakeKeepingWykoff(0.3, r);
                                if (checkAtomicPosition(tempCrystal))
                                {
                                    //tempCrystal.SetPeakIntensity(WaveSource.Xray, WaveColor.Monochrome, waveLengthControl1.WaveLength, null);

                                    //tempCrystal.Residual = GetResidualValue(observedIntensity, getIntensityArray(tempCrystal));
                                    lock (tempCrystal.Plane) // 261111Cl 変更: 共有 Plane の競合防止 (上と同じ)
                                    {
                                        tempCrystal.SetPeakIntensity(WaveSource.Xray, WaveColor.Monochrome, waveLengthControl1.WaveLength, null);
                                        tempCrystal.Residual = GetResidualValue(observedIntensity, getIntensityArray(tempCrystal));
                                    }
                                    if (tempCrystal.Residual < candidates[i].Residual)
                                        candidates[i] = tempCrystal;
                                }
                            }//Shakingここまで
                        }
                        if (count % 10 == 0)
                            candidates.Sort();
                    }
                    return candidates.ToArray();
                };
            //匿名メソッドここまで


            
            while (!backgroundWorker.CancellationPending)
            {
                Random r = new Random();

                radiusAllowance = (double)numericUpDownIonRadiusThreshold.Value * 0.01;
                threadTotal = (int)numericUpDownThreadTotal.Value;

                List<Crystal>[] candidates = new List<Crystal>[threadTotal];
                for (int thread = 0; thread < threadTotal; thread++)
                    candidates[thread] = []; //260317Cl new List<Crystal>() → []
                for (int i = 0; i < allCandidate.Count; i++)
                    candidates[r.Next(threadTotal)].Add((Crystal)allCandidate[i].Clone());

                //IAsyncResult[] ar = new IAsyncResult[threadTotal];
                //for (int thread = 0; thread < threadTotal; thread++)
                //    ar[thread] = generateCrystal[thread].BeginInvoke(aggregateStep / threadTotal, candidates[thread], null, null);
                //allCandidate.Clear();
                //for (int thread = 0; thread < threadTotal; thread++)
                //    allCandidate.AddRange(generateCrystal[thread].EndInvoke(ar[thread]));
                // 261111Cl 変更: Delegate.BeginInvoke/EndInvoke は .NET Core で PlatformNotSupportedException になり、検索が即終了していた → Parallel.For。結果は thread 順に連結 (従来の EndInvoke 順と同じ)
                var results = new Crystal[threadTotal][];
                System.Threading.Tasks.Parallel.For(0, threadTotal, thread => results[thread] = generateCrystal[thread](aggregateStep / threadTotal, candidates[thread]));
                allCandidate.Clear();
                for (int thread = 0; thread < threadTotal; thread++)
                    allCandidate.AddRange(results[thread]);


                allCandidate.Sort();
                if (allCandidate.Count > maxCandidate)
                    allCandidate.RemoveRange(maxCandidate, allCandidate.Count - maxCandidate);
                var noteSb = new StringBuilder(); //260712Cl Note構築をStringBuilder再利用に (iループ外で1個確保)
                for (int i = 0; i < allCandidate.Count; i++)
                {
                    while (i < allCandidate.Count && double.IsNaN(allCandidate[i].Residual))
                        allCandidate.RemoveAt(i);

                    allCandidate[i].ReCoordinateAtom();

                    //260712Cl 記法近代化+メモリ: Note構築を StringBuilder 再利用に
                    noteSb.Clear().Append(allCandidate[i].Symmetry.SpaceGroupHMStr).Append(", ");
                    foreach (var atom in allCandidate[i].Atoms)
                        noteSb.Append(atom.Label).Append("  ").Append(atom.WyckoffLeter).Append(": ")
                              .Append(atom.X.ToString("f3")).Append(',').Append(atom.Y.ToString("f3")).Append(',').Append(atom.Z.ToString("f3")).Append("; ");
                    allCandidate[i].Note = noteSb.ToString();

                    if (i > 0 && allCandidate[i - 1].Note == allCandidate[i].Note)
                        allCandidate.RemoveAt(i--);
                }

                // List<Crystal> candidatesTemp = []; //260317Cl new List<Crystal>() → [] // (261106Ch) Previous growable empty list.
                List<Crystal> candidatesTemp = [with(capacity: allCandidate.Count)]; // (261106Ch) Exactly one cloned item is added per candidate.
                for (int i = 0; i < allCandidate.Count; i++)
                    candidatesTemp.Add((Crystal)allCandidate[i].Clone());

                backgroundWorker.ReportProgress(Step++ * aggregateStep, candidatesTemp);
            }
           
        }

        private Crystal hybridizeCrystals(Crystal[] crystals)
        {
            if (crystals == null || crystals.Length <= 1) return null;
            if (crystals[0].SymmetrySeriesNumber != crystals[1].SymmetrySeriesNumber) return null;

            //まずcrystal2から原子を一つ選ぶ
            var r = Random.Shared; //260712Cl new Random()→Random.Shared (ワーカーループから呼ばれるたびに生成していた; スレッドセーフ)
            List<int> elementList = []; //260317Cl new List<int>() → []
            for (int i = 0; i < crystals[0].Atoms.Length; i++)
                if (!elementList.Contains(crystals[0].Atoms[i].AtomicNumber))
                    elementList.Add(crystals[0].Atoms[i].AtomicNumber);

            List<Atoms> atomsList = []; //260317Cl new List<Atoms>() → []
            for (int i = 0; i < elementList.Count; i++)
            {
                int j = r.Next(crystals.Length);
                for (int k = 0; k < crystals[j].Atoms.Length; k++)
                    if (crystals[j].Atoms[k].AtomicNumber == elementList[i])
                        atomsList.Add((Atoms)crystals[j].Atoms[k].Clone());
            }
            Crystal crystal = (Crystal)crystals[0].Clone();
            crystal.Atoms = atomsList.ToArray();
            return crystal;
        }

        private bool checkAtomicPosition(Crystal c)
        {
            if (c == null || c.Atoms == null || c.Atoms.Length < 1) return false;

            List<Vector3DBase> v = new(c.Atoms.Length); //260712Cl 初期容量指定 (ホットパス: 試行結晶ごとに呼ばれる)
            List<double> r = new(c.Atoms.Length); //260712Cl
            for (int i = 0; i < c.Atoms.Length; i++)
            {
                Vector3DBase temp = (c.Atoms[i].Atom[0].X * c.A_Axis + c.Atoms[i].Atom[0].Y * c.B_Axis + c.Atoms[i].Atom[0].Z * c.C_Axis);
                for (int j = 0; j < v.Count; j++)
                    if ((v[j] - temp).Length2 < (r[j] + c.Atoms[i].Z_err) * (r[j] + c.Atoms[i].Z_err) * radiusAllowance * radiusAllowance)
                        return false;
                v.Add(temp);
                r.Add(c.Atoms[i].Z_err);//Z_errに格納されていたイオン半径をrに代入
            }
            
            for (int i = 0; i < c.Atoms.Length; i++)
                for (int j = 0; j < c.Atoms[i].Atom.Length; j++)
                     for (int xx = c.Atoms[i].Atom[0].X > 0.5 ? -1 : 0; xx <= (c.Atoms[i].Atom[0].X > 0.5 ? 0 : 1); xx++)
                             for (int yy = c.Atoms[i].Atom[0].Y > 0.5 ? -1 : 0; yy <= (c.Atoms[i].Atom[0].Y > 0.5 ? 0 : 1); yy++)
                                 for (int zz = c.Atoms[i].Atom[0].Z > 0.5 ? -1 : 0; zz <= (c.Atoms[i].Atom[0].Z > 0.5 ? 0 : 1); zz++)
                                     if (j != 0 || xx != 0 || yy != 0 || zz != 0)
                                     {
                                         Vector3DBase temp = (c.Atoms[i].Atom[j].X + xx) * c.A_Axis + (c.Atoms[i].Atom[j].Y + yy) * c.B_Axis + (c.Atoms[i].Atom[j].Z + zz) * c.C_Axis;
                                         for (int k = 0; k < v.Count; k++)
                                             if ((v[k] - temp).Length2 < (r[k] + c.Atoms[i].Z_err) * (r[k] + c.Atoms[i].Z_err) * radiusAllowance * radiusAllowance)
                                                 return false;
                                     }
            return true;
        }

        Stopwatch sw = new Stopwatch();
        double hybridizeProb, randomizeProb, shakingProb;
        double radiusAllowance;

        int maxCandidate = 1000;
        int aggregateStep = 10000;
        Profile top1 = new(); //260712Cl target-typed new
        Profile top10 = new();
        Profile top100 = new();

        private void backgroundWorker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            List<Crystal> candidates = (List<Crystal>)e.UserState;
            if (candidates.Count < 100 && e.ProgressPercentage % (aggregateStep * 10) != 0) return;
            if (candidates.Count < 2) return;

            for (int i = 0; i < candidates.Count; i++)
            {
                if (i < dataSet.DataTableCrystalCandidates.Rows.Count)
                {
                    dataSet.DataTableCrystalCandidates.Rows[i][0] = candidates[i].Clone();
                    dataSet.DataTableCrystalCandidates.Rows[i][1] = candidates[i].Residual.ToString();
                    dataSet.DataTableCrystalCandidates.Rows[i][2] = candidates[i].Note;
                }
                else
                    dataSet.DataTableCrystalCandidates.Rows.Add(candidates[i].Clone(), candidates[i].Residual.ToString(), candidates[i].Note);
            }
            if (candidates.Count < dataSet.DataTableCrystalCandidates.Rows.Count)
                for (int i = candidates.Count; i < dataSet.DataTableCrystalCandidates.Rows.Count; )
                    dataSet.DataTableCrystalCandidates.Rows.RemoveAt(i);

            double average1 = candidates[0].Residual, average10 = 0, average100 = 0;

            top1.Pt.Add(new PointD(e.ProgressPercentage, average1));

            if (candidates.Count > 10)
            {
                for (int i = 0; i < 10; i++)
                    average10 += candidates[i].Residual / 10.0;
                top10.Pt.Add(new PointD(e.ProgressPercentage, average10));
            }
            if (candidates.Count > 100)
            {
                for (int i = 0; i < 100; i++)
                    average100 += candidates[i].Residual / 100.0;
                top100.Pt.Add(new PointD(e.ProgressPercentage, average100));
            }

            //1000ポイントを超えたら直近の800ポイントを1/10に間引く
            if (top100.Pt.Count > 1000)
                for (int i = top100.Pt.Count - 1; i >= 200; i--)
                    if (i % 10 != 0)
                    {
                        top1.Pt.RemoveAt(i);
                        top10.Pt.RemoveAt(i);
                        top100.Pt.RemoveAt(i);
                    }

            graphControl1.Draw(true);

            toolStripStatusLabelCounter.Text = string.Format(PdiText.StepStat, (e.ProgressPercentage).ToString("g6"), (e.ProgressPercentage / (double)sw.ElapsedMilliseconds).ToString("f3")); //260625Cl 旧: "total:"+...+" step/ms" の連結

            randomizeProb = (double)numericUpDownRandomization.Value * 0.01;
            hybridizeProb = (double)numericUpDownHybridization.Value * 0.01;
            shakingProb = (double)numericUpDownShaking.Value * 0.01;
            radiusAllowance = (double)numericUpDownIonRadiusThreshold.Value * 0.01;

            Application.DoEvents();
        }

        private void backgroundWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            isFinding = false; //260625Cl 追加
            buttonStart.Text = PdiText.Start; //260625Cl 旧: buttonStart.Text = "Start";
            buttonResume.Enabled = true;
            if (e.Error != null) // 261111Cl 追加: DoWork の例外を黙って捨てていた (検索が即終了しても理由が見えなかった)
                MessageBox.Show(this, e.Error.ToString(), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public double GetResidualValue(double[] observedIntensity, double[] calculatedIntensity)
        {
            double sum1 = 0, sum2 = 0;
            for (int i = 0; i < observedIntensity.Length; i++)
            {
                sum1 += calculatedIntensity[i] * calculatedIntensity[i];
                sum2 += observedIntensity[i] * calculatedIntensity[i];
            }
            double A = sum2 / sum1;
            double residual = 0;
            for (int i = 0; i < observedIntensity.Length; i++)
                residual += (A * calculatedIntensity[i] - observedIntensity[i]) * (A * calculatedIntensity[i] - observedIntensity[i]);
            return residual / observedIntensity.Length*1000;
        }

        //260712Cl 追加: List<Plane> を直接読み中間 double[] を排除するオーバーロード
        public double GetResidualValue(double[] observedIntensity, List<Plane> plane)
        {
            double sum1 = 0, sum2 = 0;
            for (int i = 0; i < observedIntensity.Length; i++)
            {
                double calc = plane[i].Intensity;
                sum1 += calc * calc;
                sum2 += observedIntensity[i] * calc;
            }
            double A = sum2 / sum1;
            double residual = 0;
            for (int i = 0; i < observedIntensity.Length; i++)
            {
                double d = A * plane[i].Intensity - observedIntensity[i];
                residual += d * d;
            }
            return residual / observedIntensity.Length * 1000;
        }


        public Crystal generateCrystalTemplates(Crystal crystal, int[][] wykcoffCandidate, int[] atomSpecies)
        {
            List<Atoms> atoms = []; //260317Cl new List<Atoms>() → []
            var wyk = SymmetryStatic.WyckoffPositions[crystal.SymmetrySeriesNumber];
            for (int i = 0; i < wykcoffCandidate.Length; i++)
                for (int j = 0; j < wykcoffCandidate[i].Length; j++)
                    for (int k = 0; k < wykcoffCandidate[i][j]; k++)
                        atoms.Add(new Atoms(wyk[j], AtomStatic.AtomicName(atomSpecies[i]), atomSpecies[i], 0, 0,null, 1, new DiffuseScatteringFactor()));
            crystal.Atoms = atoms.ToArray();
            return crystal;
        }

        #region ワイコフ位置検索ルーチン

        /// <summary>
        /// 原子をワイフポジションに割り当てる
        /// </summary>
        /// <param name="spaceGroupNumber"></param>
        /// <param name="atomNumber"></param>
        /// <returns>int[i][j][k] i番目のワイコフ配列候補の、j番目の原子がk番目のワイコフ位置に何個あるか</returns>
        public List<int[][]> GenerateWyckoff(int spaceGroupNumber, int[] atomNumber)
        {
            var wyk = SymmetryStatic.WyckoffPositions[spaceGroupNumber];

            int[] multiplicity = new int[wyk.Length];
            bool[] freedom = new bool[multiplicity.Length];
            for (int i = 0; i < multiplicity.Length; i++)
            {
                multiplicity[i] = wyk[i].Multiplicity;
                freedom[i] = wyk[i].Free.X || wyk[i].Free.Y || wyk[i].Free.Z;
            }
            return GenerateWyckoff(atomNumber, multiplicity, freedom);
        }

        /// <summary>
        /// 原子の数をワイコフポジションに割り当てる
        /// </summary>
        /// <param name="atom">原子の数</param>
        /// <param name="multiplicity">ワイコフ位置の多重度</param>
        /// <param name="freedom">自由度があるかどうか (x,y,z などの変数があるか)</param>
        /// <returns>int[i][j][k] i番目のワイコフ配列候補の、j番目の原子がk番目のワイコフ位置に何個あるか</returns>
        public List<int[][]> GenerateWyckoff(int[] atom, int[] multiplicity, bool[] freedom)
        {
            int[][] housingAtom = new int[atom.Length][];
            for (int i = 0; i < atom.Length; i++)
            {
                housingAtom[i] = new int[multiplicity.Length]; //260712Cl 冗長な0初期化ループを削除 (配列は生成時に0初期化保証)
            }
            return GenerateWyckoff(atom, multiplicity, housingAtom, freedom);
        }

        /// <summary>
        /// 原子の数をワイコフポジションに割り当てる
        /// </summary>
        /// <param name="residualAtom">残り原子の数</param>
        /// <param name="multiplicity">ワイコフ位置の多重度</param>
        /// <param name="housingAtom">housingAtom[i][j] : i番目の原子がj番目のワイコフ位置にすでに収納されている数</param>
        /// <param name="freedom">自由度があるかどうか (x,y,z などの変数があるか)</param>
        /// <returns></returns>
        public List<int[][]> GenerateWyckoff(int[] residualAtom, int[] multiplicity, int[][] housingAtom, bool[] freedom)
        {
            //検索対象とする原子のインデックス
            int targetAtom = 0;
            for (int j = 0; j < residualAtom.Length; j++)
                if (residualAtom[j] != 0)
                {
                    targetAtom = j;
                    break;
                }

            //検索対象の原子が、既に入力されている位置を調べて、その位置から検索する　(a+bとb+aの重複を避ける)
            int startPosition = 0;
            for (int j = 0; j < multiplicity.Length; j++)
                if (housingAtom[targetAtom][j] != 0)
                    startPosition = j;

            bool[] tempFlag = new bool[freedom.Length];
            for (int i = 0; i < tempFlag.Length; i++)
                tempFlag[i] = true;
            for (int i = 0; i < housingAtom.Length; i++)
                for (int j = 0; j < housingAtom[i].Length; j++)
                    if (freedom[j] == false && housingAtom[i][j] != 0)
                        tempFlag[j] = false;

            List<int[][]> answer = []; //260317Cl new List<int[][]>() → []
            for (int i = startPosition; i < multiplicity.Length; i++)
            {
                if (tempFlag[i])
                {
                    int[][] tempHousingAtom = new int[residualAtom.Length][];
                    for (int j = 0; j < tempHousingAtom.Length; j++)
                    {
                        tempHousingAtom[j] = [.. housingAtom[j]]; //260712Cl 要素コピーループ → スプレッド
                    }
                    tempHousingAtom[targetAtom][i] += 1;

                    int[] tempResidualAtom = [.. residualAtom]; //260712Cl new+CopyTo → スプレッド
                    tempResidualAtom[targetAtom] -= multiplicity[i];

                    if (targetAtom == tempResidualAtom.Length - 1 && tempResidualAtom[targetAtom] == 0)
                        answer.Add(tempHousingAtom);
                    else if (tempResidualAtom[targetAtom] >= 0)
                    {
                        List<int[][]> answerList = GenerateWyckoff(tempResidualAtom, multiplicity, tempHousingAtom, freedom);
                        if (answerList.Count > 0)
                            answer.AddRange(answerList); //260712Cl 不要な ToArray コピーを削除
                    }
                }
            }
            return answer;
        }

        #endregion

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

            DataGridView dgv = (DataGridView)sender;
            if (dgv.Columns[e.ColumnIndex].Name == "Delete")
                dgv.Rows.RemoveAt(e.RowIndex);
        }

        #region ファイル入出力

        private void readFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            //OpenFileDialog dlg = new OpenFileDialog(); // (260624Ch) 旧: Dialog が未破棄
            using var dlg = new OpenFileDialog(); // (260624Ch)
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                System.Xml.Serialization.XmlSerializer serializer = new(typeof(AtomicPositionFinderIO)); //260712Cl target-typed new
                try
                {
                    //System.IO.FileStream fs = new System.IO.FileStream(dlg.FileName, System.IO.FileMode.Open); // (260624Ch) 旧: 例外時に Close されない
                    using var fs = new System.IO.FileStream(dlg.FileName, System.IO.FileMode.Open); // (260624Ch)
                    AtomicPositionFinderIO a = (AtomicPositionFinderIO)serializer.Deserialize(fs);
                    //fs.Close(); // (260624Ch) using var に移行

                    //化学情報
                    textBoxInputFormula.Text = a.chemicalFormulae;
                    numericUpDownZ.Value = (decimal)a.Znumber;

                    //対称性
                    comboBoxCrystalSystem.SelectedIndex = a.CrystalSystem;
                    numericBoxA.Value = a.A; ;
                    numericBoxB.Value = a.B; ;
                    numericBoxC.Value = a.C;
                    numericBoxAlpha.Value = a.Alpha;
                    numericBoxBeta.Value = a.Beta;
                    numericBoxGamma.Value = a.Gamma;

                    for (int i = 0; i < a.SpaceGroupList.Length; i++)
                        listBoxSpaceGroupCandidate.SelectedIndex = a.SpaceGroupList[i];

                    //ピーク情報

                    waveLengthControl1.WaveSource = a.Source;
                    waveLengthControl1.WaveLength = a.WaveLength;

                    dataSet.DataTableDiffractionData.Rows.Clear();
                    for (int i = 0; i < a.PeakList.Length; i++)
                        dataSet.DataTableDiffractionData.Rows.Add(a.PeakList[i].Check, a.PeakList[i].D * 10, a.PeakList[i].Intensity, a.PeakList[i].Index);

                    if (a.Candidates != null)
                        for (int i = 0; i < a.Candidates.Length; i++)
                        {
                            double residual = a.Candidates[i].Residual;
                            a.Candidates[i] = Crystal2.GetCrystal(a.Candidates[i].ToCrystal2());
                            a.Candidates[i].Plane = []; //260317Cl new List<Plane>() → []
                            a.Candidates[i].Residual = residual;
                            if (a.Planes != null)
                                a.Candidates[i].Plane.AddRange(a.Planes[i]);
                        }

                    dataSet.DataTableCrystalCandidates.Rows.Clear();
                    if (a.Candidates != null)
                        for (int i = 0; i < a.Candidates.Length; i++)
                            dataSet.DataTableCrystalCandidates.Rows.Add(a.Candidates[i], a.Candidates[i].Residual.ToString(), a.Candidates[i].Note);
                    if (a.IonRadius != null)
                        for (int i = 0; i < a.IonRadius.Length && i < ionicRadius.Count; i++)
                            ionicRadius[i].Radius = a.IonRadius[i];

                    numericUpDownIonRadiusThreshold.Value = (decimal)a.IonRadiusAllowance;

                    numericUpDownAngleThreshold.Value = (decimal)a.AngleThreshold;
                    numericUpDownEnergyThreshold.Value = (decimal)a.EnergyThreshold;
                    if (a.Top1 != null && a.Top1.Pt != null) top1.Pt = a.Top1.Pt;
                    if (a.Top10 != null && a.Top10.Pt != null) top10.Pt = a.Top10.Pt;
                    if (a.Top100 != null && a.Top100.Pt != null) top100.Pt = a.Top100.Pt;


                    Step = a.Step;

                    graphControl1.Draw(true);
                }
                catch { }

            }
        }

        private void saveFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AtomicPositionFinderIO a = new AtomicPositionFinderIO();
            //化学情報
            a.chemicalFormulae = textBoxInputFormula.Text;
            a.Znumber = (int)numericUpDownZ.Value;

            //対称性
            a.CrystalSystem = comboBoxCrystalSystem.SelectedIndex;
            a.A = numericBoxA.Value;
            a.B = numericBoxB.Value;
            a.C = numericBoxC.Value;
            a.Alpha = numericBoxAlpha.Value;
            a.Beta = numericBoxBeta.Value;
            a.Gamma = numericBoxGamma.Value;

            List<int> sg = []; //260317Cl new List<int>() → []
            for (int i = 0; i < listBoxSpaceGroupCandidate.SelectedIndices.Count; i++)
                sg.Add(listBoxSpaceGroupCandidate.SelectedIndices[i]);
            a.SpaceGroupList = sg.ToArray();

            //ピーク情報
            a.Source = waveLengthControl1.WaveSource;
            a.WaveLength = waveLengthControl1.WaveLength;

            List<Peak> peaks = []; //260317Cl new List<Peak>() → []
            for (int i = 0; i < dataSet.DataTableDiffractionData.Rows.Count; i++)
                peaks.Add(new Peak((bool)dataSet.DataTableDiffractionData.Rows[i][0], (double)dataSet.DataTableDiffractionData.Rows[i][1] * 0.1, (double)dataSet.DataTableDiffractionData.Rows[i][2]));
            a.PeakList = peaks.ToArray();

            List<Crystal> cry = []; //260317Cl new List<Crystal>() → []
            for (int i = 0; i < dataSet.DataTableCrystalCandidates.Rows.Count; i++)
                cry.Add((Crystal)dataSet.DataTableCrystalCandidates.Rows[i][0]);
            a.Candidates = cry.ToArray();

            a.Planes = new Plane[cry.Count][];
            for (int i = 0; i < cry.Count; i++)
                a.Planes[i] = cry[i].Plane.ToArray();

            List<double> radius = []; //260317Cl new List<double>() → []
            for (int i = 0; i < ionicRadius.Count; i++)
                radius.Add(ionicRadius[i].Radius);
            a.IonRadius = radius.ToArray();

            a.IonRadiusAllowance = (double)numericUpDownIonRadiusThreshold.Value;

            a.AngleThreshold = (double)numericUpDownAngleThreshold.Value;
            a.EnergyThreshold = (double)numericUpDownEnergyThreshold.Value;

            a.Top1 = top1;
            a.Top10 = top10;
            a.Top100 = top100;
            a.Step = Step;

            //ここからシリアライズ

            //SaveFileDialog dlg = new SaveFileDialog(); // (260624Ch) 旧: Dialog が未破棄
            using var dlg = new SaveFileDialog(); // (260624Ch)
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                System.Xml.Serialization.XmlSerializer serializer = new(typeof(AtomicPositionFinderIO)); //260712Cl target-typed new
                //System.IO.FileStream fs = new System.IO.FileStream(dlg.FileName, System.IO.FileMode.Create); // (260624Ch) 旧: 例外時に Close されない
                using var fs = new System.IO.FileStream(dlg.FileName, System.IO.FileMode.Create); // (260624Ch)
                serializer.Serialize(fs, a);
                //fs.Close(); // (260624Ch) using var に移行
            }
        }

        #endregion

        #region 確立numericUpDownを変更したとき

        bool eventSkip = false;

        private void numericUpDownRandomization_ValueChanged(object sender, EventArgs e)
        {
            if (eventSkip) return;
            eventSkip = true;
            if (numericUpDownHybridization.Value == 0 && numericUpDownShaking.Value == 0)
            {
                numericUpDownHybridization.Value = (100 - numericUpDownRandomization.Value) / 2;
                numericUpDownShaking.Value = (100 - numericUpDownRandomization.Value) / 2;

            }
            else
            {
                numericUpDownHybridization.Value = (100 - numericUpDownRandomization.Value) * numericUpDownHybridization.Value / (numericUpDownHybridization.Value + numericUpDownShaking.Value);
                numericUpDownShaking.Value = 100 - numericUpDownRandomization.Value - numericUpDownHybridization.Value;
            }
            eventSkip = false;

        }

        private void numericUpDownHybridization_ValueChanged(object sender, EventArgs e)
        {
            if (eventSkip) return;
            eventSkip = true;
            if (numericUpDownShaking.Value == 0 && numericUpDownRandomization.Value == 0)
            {
                numericUpDownShaking.Value = (100 - numericUpDownHybridization.Value) / 2;
                numericUpDownRandomization.Value = (100 - numericUpDownHybridization.Value) / 2;
            }
            else
            {
                numericUpDownShaking.Value = (100 - numericUpDownHybridization.Value) * numericUpDownShaking.Value / (numericUpDownRandomization.Value + numericUpDownShaking.Value);
                numericUpDownRandomization.Value = 100 - numericUpDownShaking.Value - numericUpDownHybridization.Value;
            }
            eventSkip = false;
        }

        private void numericUpDownShaking_ValueChanged(object sender, EventArgs e)
        {
            if (eventSkip) return;
            eventSkip = true;
            if (numericUpDownRandomization.Value == 0 && numericUpDownHybridization.Value == 0)
            {
                numericUpDownRandomization.Value = (100 - numericUpDownShaking.Value) / 2;
                numericUpDownHybridization.Value = (100 - numericUpDownShaking.Value) / 2;
            }
            else
            {
                numericUpDownRandomization.Value = (100 - numericUpDownShaking.Value) * numericUpDownRandomization.Value / (numericUpDownHybridization.Value + numericUpDownRandomization.Value);
                numericUpDownHybridization.Value = 100 - numericUpDownRandomization.Value - numericUpDownShaking.Value;
            }
            eventSkip = false;
        }

        #endregion

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            formMain.formCrystal.crystalControl.Crystal = (Crystal)((DataRowView)bindingSourceCrysatalCandidates.Current).Row[0];
            formMain.formCrystal.crystalControl.GenerateFromInterface();
            //Clipboard.SetDataObject(formMain.formCrystal.crystalControl.Crystal);
            // 261111Cl 変更: 生の Crystal を置くと .NET 9+ では他プロセスへ渡らず黙って失敗する → CrystalControl の「他のソフトへ送る」と同じ形式 (先頭 1 バイト = Crystal2.ID + MemoryPack)
            var bytes = MemoryPackEx.Serialize(Crystal2.ID, Crystal2.FromCrystal(formMain.formCrystal.crystalControl.Crystal));
            LastSentToClipboard = bytes;
            Clipboard.SetDataObject(bytes, true, 3, 10);
        }

        /// <summary>261111Cl 追加: この画面が最後にクリップボードに置いた結晶 (FormMain.WndProc が自分の送信を受け取って結晶を置き換えないようにする)</summary>
        internal static byte[] LastSentToClipboard { get; private set; }

        private void buttonAddPeak_Click(object sender, EventArgs e)
        {

            dataGridViewDiffractionPeaks.Sort(dataGridViewTextBoxColumn6, ListSortDirection.Descending);

            dataSet.DataTableDiffractionData.Rows.Add(true, numericalTextBoxDspacing.Value, numericalTextBoxIntensity.Value, "");

            getFindingCondition();


        }

        private void button1_Click(object sender, EventArgs e)
        {
            getFindingCondition();
        }

        private void button1_Click_1(object sender, EventArgs e)
        {

        }

        private void buttonTest_Click(object sender, EventArgs e)
        {
            try
            {
                IDataObject data = Clipboard.GetDataObject();
                String str = (String)data.GetData(typeof(String));
                string[] strList = str.Split("\r\n", StringSplitOptions.RemoveEmptyEntries); //260712Cl string オーバーロード
                dataSet.DataTableDiffractionData.Rows.Clear();
                if (strList != null)
                {
                    for (int i = 0; i < strList.Length; i++)
                    {
                        string[] temp = strList[i].Split('\t', StringSplitOptions.RemoveEmptyEntries); //260712Cl char オーバーロード

                        dataSet.DataTableDiffractionData.Rows.Add(true, Convert.ToDouble(temp[0]), Convert.ToDouble(temp[4]));
                    }
                }
            }
            catch
            {
            }
        }













    }

    public class AtomicPositionFinderIO
    {
        public string chemicalFormulae;
        public int Znumber;
        public WaveSource Source;
        public double WaveLength;
        public PointD[] Peaks;
        public Peak[] PeakList;
        public int CrystalSystem;
        public int[] SpaceGroupList;
        public double A, B, C, Alpha, Beta, Gamma;
        public double[] IonRadius;
        public double IonRadiusAllowance;
        public Crystal[] Candidates;
        public Plane[][] Planes;
        public Profile Top1, Top10, Top100;
        public double EnergyThreshold;
        public double AngleThreshold;
        public int Step;


    }

    public class Peak : IComparable<Peak>
    {
        public bool Check;
        public double D;
        public double Intensity;
        public string Index;
        public Peak()
        {
            Check = false; D = Intensity = 0; Index = "";
        }
        public Peak(bool check, double d, double intensity)
        {
            D = d; Check = check; Intensity = intensity;
        }

        public int CompareTo(Peak obj)
        {
            return -D.CompareTo(obj.D);
        }
    }

}
