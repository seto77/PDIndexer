#region using
using System;
using System.Drawing;
using System.Windows.Forms;
using Crystallography;
using Crystallography.Controls;
using System.Reflection;
#endregion

namespace PDIndexer;

/// <summary>
/// FormCrystal の概要の説明です。
/// </summary>
public partial class FormCrystal : FormBase //260604Cl Form→FormBase (F1ヘルプ対応)
{
    #region プロパティ―、フィールド
    public FormMain formMain;
    public int atomSeriesNum;
    public int SymmetrySeriesNumber;
    public bool[] IsHitCrystal;
    public bool SkipEvent = false;
    #endregion

    #region オープン、クローズ、コンストラクタ
    public FormCrystal()
    {
        InitializeComponent();
        HelpPage = "3-crystal-parameter"; //260604Cl 追加: F1で該当オンラインマニュアルを開く
        crystalControl.FormBeamInteraction.HelpPage = "3-crystal-parameter"; //260604Cl 追加: Controls側サブフォームにもヘルプを設定
        crystalControl.FormSymmetryInformation.HelpPage = "3-crystal-parameter"; //260604Cl 追加
        crystalControl.CrystalChanged += crystalControl_CrystalChanged;

        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dataGridViewCrystal, true, null);

        searchCrystalControl.CrystalDatabaseControl = crystalDatabaseControl;
        //this.AcceptButton = searchCrystalControl.buttonSearch;
    }
    private void FormCrystal_Load(object sender, EventArgs e)
    {
        crystalDatabaseControl.AMCSD_Checked = true;
    }
    //private void FormCrystal_Closed(object sender, System.EventArgs e)
    private void FormCrystal_Closed(object sender, FormClosedEventArgs e) // 261111Cl 変更: Closed → FormClosed (WFDEV004) に合わせて引数型を変更
    {
        formMain?.checkBoxCrystalParameter.Checked = false; //260712Cl C#14 null条件代入
    }

    private void FormCrystal_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.FormOwnerClosing) return; // 261201Cl 追加: 主画面が閉じるときは主画面に任せる (終了を取り消したときに、この画面だけ隠れないように)
        e.Cancel = true;
        formMain.checkBoxCrystalParameter.Checked = false;
    }
    #endregion



    #region 結晶の追加、削除、変更
    void crystalControl_CrystalChanged(object sender, EventArgs e)
    {
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.SetFormFitting();
        formMain.SetFormEOS();
    }

    private void buttonAddCrystal_Click(object sender, System.EventArgs e)
    {
        crystalControl.GenerateFromInterface();
        if (crystalControl.Crystal != null)
        {
            crystalControl.Crystal.SaveInitialCellConstants();
            AddCrystal(crystalControl.Crystal);
        }
    }

    public void buttonChangeCrystal_Click(object sender, System.EventArgs e)
    {
        if (((Crystal)dataSet.DataTableCrystal.Rows[bindingSource.Position][1]).Reserved && (ModifierKeys & Keys.Control) != Keys.Control)
            return;
        crystalControl.GenerateFromInterface();
        formMain.InitializeCrystalPlane();
        if (crystalControl.Crystal != null)
            ChangeCrystal(crystalControl.Crystal);
    }
    //新規追加が呼び出されたとき
    public void AddCrystal(Crystal cry)
    {
        if (cry != null)
        {

            var bmp = new Bitmap(18, 18);
            //var g = Graphics.FromImage(bmp); // (260624Ch) 旧: Graphics が未破棄
            using (var g = Graphics.FromImage(bmp)) // (260624Ch)
                g.Clear(Color.FromArgb(cry.Argb));
            formMain.dataSet.DataTableCrystal.Rows.Add(new object[] { false, cry, bmp });
            formMain.bindingSourceCrystal.Position = formMain.bindingSourceCrystal.List.Count - 1;
            formMain.dataGridViewCrystals_CellMouseClick
                (this, new DataGridViewCellMouseEventArgs(0, formMain.dataSet.DataTableCrystal.Rows.Count - 1, 0, 0,
                    new MouseEventArgs(System.Windows.Forms.MouseButtons.Left, 1, 0, 0, 0)));

            //formMain.bindingSourceCrystal.Position = formMain.bindingSourceCrystal.List.Count - 1;
            //bindingSource.Position = bindingSource.List.Count - 1;
            //formMain.SelectedCrysatlIndex = bindingSource.Position;
            formMain.InitializeCrystalPlane();

            formMain.Draw();
            if (crystalControl.Enabled == false)
                crystalControl.Enabled = true;
        }
    }

    //変更が呼び出されたとき
    public void ChangeCrystal(Crystal cry)
    {
        if (cry != null && bindingSource.Position >= 0)
        {
            Bitmap bmp = new(22, 22); //260712Cl target-typed new
            //Graphics g = Graphics.FromImage(bmp); // (260624Ch) 旧: Graphics が未破棄
            using (var g = Graphics.FromImage(bmp)) // (260624Ch)
                g.Clear(Color.FromArgb(cry.Argb));
            //260712Cl バグ修正(GDIリーク): 旧Bitmapを破棄せず列[2]を上書きしていたため、結晶色変更のたびに22x22 Bitmapハンドルがリークしていた。差し替え前に旧Bitmapを破棄 (is パターンで null/DBNull は素通り)。
            if (dataSet.DataTableCrystal.Rows[bindingSource.Position][2] is Bitmap oldBmp)
                oldBmp.Dispose();
            dataSet.DataTableCrystal.Rows[bindingSource.Position][1] = cry;
            dataSet.DataTableCrystal.Rows[bindingSource.Position][2] = bmp;
            formMain.InitializeCrystalPlane();
            formMain.Draw();
            formMain.SetFormFitting();
            formMain.SetFormEOS();
        }
    }
    //削除
    private void buttonDeleteCrystal_Click(object sender, System.EventArgs e)
    {
        if (((Crystal)dataSet.DataTableCrystal.Rows[bindingSource.Position][1]).Reserved && (ModifierKeys & Keys.Control) != Keys.Control)
            return;
        dataSet.DataTableCrystal.RemoveItem(bindingSource.Position);
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.SetFormFitting();
        formMain.SetFormEOS();

    }
    //すべて削除
    private void buttonAllClear_Click(object sender, EventArgs e)
    {
        if (MessageBox.Show(PdiText.ClearCrystals, PdiText.TitleWarning, MessageBoxButtons.OKCancel) == DialogResult.OK) //260625Cl 多言語化
            for (int i = 0; i < dataSet.DataTableCrystal.Rows.Count; i++) //260712Cl Items.Count は毎回 List 全生成のため Rows.Count に
                if (((Crystal)dataSet.DataTableCrystal.Rows[i][1]).Reserved == false)
                    dataSet.DataTableCrystal.RemoveItem(i--);
    }

    #endregion


    //場所が変更されたとき
    private void bindingSource_PositionChanged(object sender, EventArgs e)
    {
        formMain.SelectedCrystalIndex = bindingSource.Position;
        formMain.Draw();
    }

    private void checkBoxShowPeakOverProfiles_CheckedChanged(object sender, EventArgs e)
    {
        checkBoxCalculateIntensity.Enabled = checkBoxShowPeakOverProfiles.Checked;
        checkBoxVariableRatioOfIntensity.Enabled = checkBoxCalculateIntensity.Checked && checkBoxCalculateIntensity.Enabled;
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.formFitting?.ChangeCrystalFromMainForm(); // 261201Cl 追加: 面の一覧が作り直されたので、当てはめの画面 (出ていれば) も合わせる
    }

    private void checkBoxCalculateIntensity_CheckedChanged(object sender, EventArgs e)
    {
        checkBoxVariableRatioOfIntensity.Enabled = checkBoxCalculateIntensity.Checked;
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.formFitting?.ChangeCrystalFromMainForm(); // 261201Cl 追加: 面の一覧が作り直されたので、当てはめの画面 (出ていれば) も合わせる
    }

    private void checkBoxVariableRatioOfIntensity_CheckedChanged(object sender, EventArgs e)
    {
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.formFitting?.ChangeCrystalFromMainForm(); // 261201Cl 追加: 面の一覧が作り直されたので、当てはめの画面 (出ていれば) も合わせる
    }

    private void checkBoxShowPeakUnderProfile_CheckedChanged(object sender, EventArgs e)
    {
        numericBoxHeightOfBottomPeak.Enabled = checkBoxShowPeakUnderProfile.Checked;
        formMain.HeightOfBottomPeaks = (float)numericBoxHeightOfBottomPeak.Value;
        if (checkBoxShowPeakUnderProfile.Checked)
            formMain.BottomMargin = (formMain.HeightOfBottomPeaks + 4) * dataSet.DataTableCrystal.CheckedItems.Count;
        else
            formMain.BottomMargin = 0;
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.formFitting?.ChangeCrystalFromMainForm(); // 261201Cl 追加: 面の一覧が作り直されたので、当てはめの画面 (出ていれば) も合わせる
    }

    private void checkBoxCombineSameDspacingPeaks_CheckedChanged(object sender, EventArgs e)
    {
        flowLayoutPanel1.Enabled = checkBoxCombineSameDspacingPeaks.Checked;
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.formFitting?.ChangeCrystalFromMainForm(); // 261201Cl 追加: 面の一覧が作り直されたので、当てはめの画面 (出ていれば) も合わせる
    }

    /// <summary>261202Cl 追加: d 値が完全に等しいピークを結合するか (既定でオン) を変えたら、回折線の一覧を作り直す</summary>
    private void checkBoxCombineIdenticalDspacingPeaks_CheckedChanged(object sender, EventArgs e)
    {
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.formFitting?.ChangeCrystalFromMainForm();
    }

    private void radioButtonOnlySelectedCrystal_CheckedChanged(object sender, EventArgs e)
    {
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.formFitting?.ChangeCrystalFromMainForm(); // 261201Cl 追加: 面の一覧が作り直されたので、当てはめの画面 (出ていれば) も合わせる
    }

    private void checkBoxInvisibleWeakPeak_CheckedChanged(object sender, EventArgs e)
    {
        numericBoxThresholdIntesity.Enabled = checkBoxInvisibleWeakPeak.Checked;
        formMain.InitializeCrystalPlane();
        formMain.Draw();
        formMain.formFitting?.ChangeCrystalFromMainForm(); // 261201Cl 追加: 面の一覧が作り直されたので、当てはめの画面 (出ていれば) も合わせる
    }

    #region 結晶の順番変更
    private void buttonUpper_Click(object sender, EventArgs e)
    {
        int n = bindingSource.Position;
        if (n < 1 || ((Crystal)dataSet.DataTableCrystal.Rows[n - 1][1]).Reserved) return; //260317Cl == true 削除
        dataSet.DataTableCrystal.MoveItem(n, n - 1);
        bindingSource.Position = n - 1;
    }

    private void buttonLower_Click(object sender, EventArgs e)
    {
        int n = bindingSource.Position;
        if (n < 0 || ((Crystal)dataSet.DataTableCrystal.Rows[n][1]).Reserved || n >= dataSet.DataTableCrystal.Items.Count - 1) return;
        dataSet.DataTableCrystal.MoveItem(n, n + 1);
        bindingSource.Position = n + 1;

    }
    #endregion

    private void FormCrystal_VisibleChanged(object sender, EventArgs e)
    {
        //dataGridViewの色の設定
        for (int i = 0; i < dataGridViewCrystal.Rows.Count; i++)
            dataGridViewCrystal.Rows[i].DefaultCellStyle = formMain.dataGridViewCrystals.Rows[i].DefaultCellStyle;
    }

    private void FormCrystal_KeyDown(object sender, KeyEventArgs e) => formMain.FormMain_KeyDown(sender, e);

    private void numericUpDownThreshold_MouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            using var formNumericUpdownControl = new FormNumericUpdownControl((NumericUpDown)sender); //260712Cl ShowDialog は自動 Dispose されないため using 宣言化
            formNumericUpdownControl.ShowDialog();
        }
    }

    private void dataGridViewCrystal_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e) => formMain.dataGridViewCrystals_CellMouseClick(sender, e);

    private void dataGridViewCrystal_KeyDown(object sender, KeyEventArgs e) => formMain.dataGridViewCrystals_KeyDown(sender, e);


    private void crystalDatabaseControl_CrystalChanged(object sender, EventArgs e)
    {
        if (SkipEvent) return;
        crystalControl.Crystal = crystalDatabaseControl.Crystal;
    }

    bool flag = true;
    private void crystalDatabaseControl_ProgressChanged(object sender, double progress, string message)
    {
        // 261202Cl 追加: 窓が破棄された後に、データベースの読み込み (非同期) の知らせが来ることがある (読み込み中に PDIndexer を閉じたとき、GUI の診断)。
        //   そのときに進み具合の棒へ書くと NullReferenceException になり、「Failed to load database」のダイアログが出ていた
        if (IsDisposed || toolStripProgressBar1.IsDisposed) return;
        toolStripStatusLabel1.Text = message;
        toolStripProgressBar1.Value = (int)(progress * 100);

        //最初のデータベース読み込み時の後に、crystalDatabaseControl.CrystalChangedをセット
        //if (toolStripStatusLabel1.Text.Contains("Total") && flag)// 261112Cl 変更前: "Total" を含む文なら何でも (保存の "Total saving time" なども) 完了とみなしていた
        // 261112Cl 変更: 読み込みの完了の文 (CrystalDatabaseControl が最後に progress = 1 で出す "Total loading time: …") に限る
        if (flag && progress >= 1 && message.StartsWith("Total loading time", StringComparison.Ordinal))
        {
            crystalDatabaseControl.CrystalChanged += crystalDatabaseControl_CrystalChanged;
            flag = false;
        }
    }

    private void searchCrystalControl_ProgressChanged(object sender, double progress, string message)
    {
        if (IsDisposed || toolStripProgressBar1.IsDisposed) return; // 261202Cl 追加: 上と同じ (破棄の後の知らせ)
        toolStripStatusLabel1.Text = message;
        toolStripProgressBar1.Value = (int)(progress * 100);
    }


}

