using System.Drawing;
using System.Windows.Forms;

namespace PDIndexer
{
    partial class FormPhaseFinder
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            tableLayoutPanelRoot = new TableLayoutPanel();
            tableLayoutPanelTarget = new TableLayoutPanel();
            labelTarget = new Label();
            labelAxis = new Label();
            groupBoxPeaks = new GroupBox();
            tableLayoutPanelPeaks = new TableLayoutPanel();
            radioButtonAuto = new RadioButton();
            labelAutoCount = new Label();
            buttonCopy = new Button();
            tableLayoutPanelReplace = new TableLayoutPanel();
            labelReplace = new Label();
            buttonReplace = new Button();
            buttonReplaceCancel = new Button();
            radioButtonManual = new RadioButton();
            labelManualCount = new Label();
            tableLayoutPanelPick = new TableLayoutPanel();
            buttonPick = new Button();
            buttonFinishPick = new Button();
            buttonClearManual = new Button();
            tableLayoutPanelElements = new TableLayoutPanel();
            buttonElements = new Button();
            labelElements = new Label();
            tableLayoutPanelFind = new TableLayoutPanel();
            buttonFind = new Button();
            buttonStop = new Button();
            tableLayoutPanelDetails = new TableLayoutPanel();
            buttonDetails = new Button();
            labelDetails = new Label();
            tableLayoutPanelDetailItems = new TableLayoutPanel();
            labelTolerance = new Label();
            comboBoxTolerance = new ComboBox();
            labelStretch = new Label();
            comboBoxStretch = new ComboBox();
            labelSensitivity = new Label();
            comboBoxSensitivity = new ComboBox();
            checkBoxVerify = new CheckBox();
            tableLayoutPanelResult = new TableLayoutPanel();
            labelResult = new Label();
            linkLabelMore = new LinkLabel();
            linkLabelMinor = new LinkLabel();
            progressBar = new ProgressBar();
            dataGridViewResult = new Crystallography.Controls.DpiAwareDataGridView();
            ColumnName = new DataGridViewTextBoxColumn();
            ColumnSpaceGroup = new DataGridViewTextBoxColumn();
            ColumnMatched = new DataGridViewTextBoxColumn();
            ColumnAgreement = new DataGridViewTextBoxColumn();
            ColumnDeviation = new DataGridViewTextBoxColumn();
            ColumnStretch = new DataGridViewTextBoxColumn();
            tableLayoutPanelRetry = new TableLayoutPanel();
            buttonRetry = new Button();
            labelRetry = new Label();
            tableLayoutPanelAdd = new TableLayoutPanel();
            labelPreview = new Label();
            buttonAdd = new Button();
            labelGuide = new Label();
            checkBoxKnown = new CheckBox();
            checkBoxLive = new CheckBox();
            checkBoxCod = new CheckBox();
            timerLive = new System.Windows.Forms.Timer(components);
            toolTip = new ToolTip(components);
            tableLayoutPanelRoot.SuspendLayout();
            tableLayoutPanelTarget.SuspendLayout();
            groupBoxPeaks.SuspendLayout();
            tableLayoutPanelPeaks.SuspendLayout();
            tableLayoutPanelReplace.SuspendLayout();
            tableLayoutPanelPick.SuspendLayout();
            tableLayoutPanelElements.SuspendLayout();
            tableLayoutPanelFind.SuspendLayout();
            tableLayoutPanelDetails.SuspendLayout();
            tableLayoutPanelDetailItems.SuspendLayout();
            tableLayoutPanelResult.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridViewResult).BeginInit();
            tableLayoutPanelRetry.SuspendLayout();
            tableLayoutPanelAdd.SuspendLayout();
            SuspendLayout();
            //
            // tableLayoutPanelRoot
            //
            tableLayoutPanelRoot.ColumnCount = 1;
            tableLayoutPanelRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelRoot.Controls.Add(tableLayoutPanelTarget, 0, 0);
            tableLayoutPanelRoot.Controls.Add(groupBoxPeaks, 0, 1);
            tableLayoutPanelRoot.Controls.Add(tableLayoutPanelElements, 0, 2);
            tableLayoutPanelRoot.Controls.Add(tableLayoutPanelFind, 0, 3);
            tableLayoutPanelRoot.Controls.Add(tableLayoutPanelDetails, 0, 4);
            tableLayoutPanelRoot.Controls.Add(tableLayoutPanelDetailItems, 0, 5);
            tableLayoutPanelRoot.Controls.Add(tableLayoutPanelResult, 0, 6);
            tableLayoutPanelRoot.Controls.Add(progressBar, 0, 7);
            tableLayoutPanelRoot.Controls.Add(dataGridViewResult, 0, 8);
            tableLayoutPanelRoot.Controls.Add(tableLayoutPanelRetry, 0, 9);
            tableLayoutPanelRoot.Controls.Add(tableLayoutPanelAdd, 0, 10);
            tableLayoutPanelRoot.Controls.Add(labelGuide, 0, 11);
            tableLayoutPanelRoot.Dock = DockStyle.Fill;
            tableLayoutPanelRoot.Location = new Point(0, 0);
            tableLayoutPanelRoot.Name = "tableLayoutPanelRoot";
            tableLayoutPanelRoot.Padding = new Padding(6);
            tableLayoutPanelRoot.RowCount = 12;
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.RowStyles.Add(new RowStyle());
            tableLayoutPanelRoot.Size = new Size(344, 621);
            tableLayoutPanelRoot.TabIndex = 0;
            //
            // tableLayoutPanelTarget
            //
            tableLayoutPanelTarget.AutoSize = true;
            tableLayoutPanelTarget.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelTarget.ColumnCount = 1;
            tableLayoutPanelTarget.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelTarget.Controls.Add(labelTarget, 0, 0);
            tableLayoutPanelTarget.Controls.Add(labelAxis, 0, 1);
            tableLayoutPanelTarget.Dock = DockStyle.Fill;
            tableLayoutPanelTarget.Location = new Point(6, 6);
            tableLayoutPanelTarget.Margin = new Padding(0, 0, 0, 4);
            tableLayoutPanelTarget.Name = "tableLayoutPanelTarget";
            tableLayoutPanelTarget.RowCount = 2;
            tableLayoutPanelTarget.RowStyles.Add(new RowStyle());
            tableLayoutPanelTarget.RowStyles.Add(new RowStyle());
            tableLayoutPanelTarget.Size = new Size(332, 36);
            tableLayoutPanelTarget.TabIndex = 0;
            //
            // labelTarget
            //
            labelTarget.AutoEllipsis = true;
            labelTarget.Dock = DockStyle.Fill;
            labelTarget.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            labelTarget.Location = new Point(3, 0);
            labelTarget.Name = "labelTarget";
            labelTarget.Size = new Size(326, 20);
            labelTarget.TabIndex = 0;
            labelTarget.Text = "プロファイルの名前";
            labelTarget.TextAlign = ContentAlignment.MiddleLeft;
            //
            // labelAxis
            //
            labelAxis.AutoSize = true;
            labelAxis.Dock = DockStyle.Fill;
            labelAxis.ForeColor = SystemColors.GrayText;
            labelAxis.Location = new Point(3, 20);
            labelAxis.Name = "labelAxis";
            labelAxis.Size = new Size(326, 15);
            labelAxis.TabIndex = 1;
            labelAxis.Text = "2θ (°)";
            //
            // groupBoxPeaks
            //
            groupBoxPeaks.AutoSize = true;
            groupBoxPeaks.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            groupBoxPeaks.Controls.Add(tableLayoutPanelPeaks);
            groupBoxPeaks.Dock = DockStyle.Fill;
            groupBoxPeaks.Location = new Point(6, 46);
            groupBoxPeaks.Margin = new Padding(0, 0, 0, 4);
            groupBoxPeaks.Name = "groupBoxPeaks";
            groupBoxPeaks.Padding = new Padding(6, 2, 6, 4);
            groupBoxPeaks.Size = new Size(332, 170);
            groupBoxPeaks.TabIndex = 1;
            groupBoxPeaks.TabStop = false;
            groupBoxPeaks.Text = "検索に用いるピーク";
            //
            // tableLayoutPanelPeaks
            //
            tableLayoutPanelPeaks.AutoSize = true;
            tableLayoutPanelPeaks.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelPeaks.ColumnCount = 2;
            tableLayoutPanelPeaks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelPeaks.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelPeaks.Controls.Add(radioButtonAuto, 0, 0);
            tableLayoutPanelPeaks.Controls.Add(labelAutoCount, 1, 0);
            tableLayoutPanelPeaks.Controls.Add(buttonCopy, 0, 3);
            tableLayoutPanelPeaks.Controls.Add(tableLayoutPanelReplace, 0, 4);
            tableLayoutPanelPeaks.Controls.Add(radioButtonManual, 0, 1);
            tableLayoutPanelPeaks.Controls.Add(labelManualCount, 1, 1);
            tableLayoutPanelPeaks.Controls.Add(tableLayoutPanelPick, 0, 2);
            tableLayoutPanelPeaks.Controls.Add(checkBoxKnown, 0, 5);
            tableLayoutPanelPeaks.Dock = DockStyle.Fill;
            tableLayoutPanelPeaks.Location = new Point(6, 18);
            tableLayoutPanelPeaks.Margin = new Padding(0);
            tableLayoutPanelPeaks.Name = "tableLayoutPanelPeaks";
            tableLayoutPanelPeaks.RowCount = 6;
            tableLayoutPanelPeaks.RowStyles.Add(new RowStyle());
            tableLayoutPanelPeaks.RowStyles.Add(new RowStyle());
            tableLayoutPanelPeaks.RowStyles.Add(new RowStyle());
            tableLayoutPanelPeaks.RowStyles.Add(new RowStyle());
            tableLayoutPanelPeaks.RowStyles.Add(new RowStyle());
            tableLayoutPanelPeaks.RowStyles.Add(new RowStyle());
            tableLayoutPanelPeaks.Size = new Size(320, 148);
            tableLayoutPanelPeaks.TabIndex = 0;
            //
            // checkBoxKnown
            //
            checkBoxKnown.AutoSize = true;
            tableLayoutPanelPeaks.SetColumnSpan(checkBoxKnown, 2);
            checkBoxKnown.Location = new Point(3, 151);
            checkBoxKnown.Name = "checkBoxKnown";
            checkBoxKnown.Size = new Size(220, 19);
            checkBoxKnown.TabIndex = 7;
            checkBoxKnown.Text = "チェックした結晶 (2) のピークを除く";
            toolTip.SetToolTip(checkBoxKnown, "結晶リストでチェックした結晶（追加した相や、圧力標準など）で\r\n説明できるピークを検索に使わずに、残りのピークから次の相を\r\n探します。除いたピークの印は、白抜きになります。");
            checkBoxKnown.UseVisualStyleBackColor = true;
            checkBoxKnown.CheckedChanged += comboBox_SelectedIndexChanged;
            //
            // radioButtonAuto
            //
            radioButtonAuto.AutoSize = true;
            radioButtonAuto.Checked = true;
            radioButtonAuto.Dock = DockStyle.Fill;
            radioButtonAuto.Location = new Point(3, 3);
            radioButtonAuto.Name = "radioButtonAuto";
            radioButtonAuto.Size = new Size(268, 19);
            radioButtonAuto.TabIndex = 0;
            radioButtonAuto.TabStop = true;
            radioButtonAuto.Text = "自動検出";
            radioButtonAuto.UseVisualStyleBackColor = true;
            radioButtonAuto.CheckedChanged += radioButtonSource_CheckedChanged;
            //
            // labelAutoCount
            //
            labelAutoCount.Anchor = AnchorStyles.Right;
            labelAutoCount.AutoSize = true;
            labelAutoCount.Location = new Point(277, 5);
            labelAutoCount.Name = "labelAutoCount";
            labelAutoCount.Size = new Size(40, 15);
            labelAutoCount.TabIndex = 1;
            labelAutoCount.Text = "14 本";
            //
            // buttonCopy
            //
            buttonCopy.AutoSize = true;
            buttonCopy.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelPeaks.SetColumnSpan(buttonCopy, 2);
            buttonCopy.Location = new Point(20, 27);
            buttonCopy.Margin = new Padding(20, 2, 3, 2);
            buttonCopy.MinimumSize = new Size(75, 25);
            buttonCopy.Name = "buttonCopy";
            buttonCopy.Size = new Size(126, 25);
            buttonCopy.TabIndex = 2;
            buttonCopy.Text = "自動検出から取り込む";
            toolTip.SetToolTip(buttonCopy, "自動検出されたピークを、手動選択に取り込みます。余分な\r\nピークを外すなど、編集してから検索できます。自動検出の\r\n結果は、元のまま残ります。");
            buttonCopy.UseVisualStyleBackColor = true;
            buttonCopy.Click += buttonCopy_Click;
            //
            // tableLayoutPanelReplace
            //
            tableLayoutPanelReplace.AutoSize = true;
            tableLayoutPanelReplace.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelPeaks.SetColumnSpan(tableLayoutPanelReplace, 2);
            tableLayoutPanelReplace.ColumnCount = 2;
            tableLayoutPanelReplace.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelReplace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelReplace.Controls.Add(labelReplace, 0, 0);
            tableLayoutPanelReplace.Controls.Add(buttonReplace, 0, 1);
            tableLayoutPanelReplace.Controls.Add(buttonReplaceCancel, 1, 1);
            tableLayoutPanelReplace.Dock = DockStyle.Fill;
            tableLayoutPanelReplace.Location = new Point(17, 54);
            tableLayoutPanelReplace.Margin = new Padding(17, 0, 0, 0);
            tableLayoutPanelReplace.Name = "tableLayoutPanelReplace";
            tableLayoutPanelReplace.RowCount = 2;
            tableLayoutPanelReplace.RowStyles.Add(new RowStyle());
            tableLayoutPanelReplace.RowStyles.Add(new RowStyle());
            tableLayoutPanelReplace.Size = new Size(303, 44);
            tableLayoutPanelReplace.TabIndex = 3;
            //
            // labelReplace
            //
            labelReplace.AutoSize = true;
            tableLayoutPanelReplace.SetColumnSpan(labelReplace, 2);
            labelReplace.Dock = DockStyle.Fill;
            labelReplace.Location = new Point(3, 0);
            labelReplace.Name = "labelReplace";
            labelReplace.Size = new Size(263, 15);
            labelReplace.TabIndex = 0;
            labelReplace.Text = "現在の 3 本を、自動検出の 12 本に置き換えますか?";
            //
            // buttonReplace
            //
            buttonReplace.AutoSize = true;
            buttonReplace.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonReplace.Location = new Point(3, 17);
            buttonReplace.Margin = new Padding(3, 2, 3, 2);
            buttonReplace.MinimumSize = new Size(75, 25);
            buttonReplace.Name = "buttonReplace";
            buttonReplace.Size = new Size(75, 25);
            buttonReplace.TabIndex = 1;
            buttonReplace.Text = "置き換える";
            buttonReplace.UseVisualStyleBackColor = true;
            buttonReplace.Click += buttonReplace_Click;
            //
            // buttonReplaceCancel
            //
            buttonReplaceCancel.AutoSize = true;
            buttonReplaceCancel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonReplaceCancel.Location = new Point(84, 17);
            buttonReplaceCancel.Margin = new Padding(3, 2, 3, 2);
            buttonReplaceCancel.MinimumSize = new Size(75, 25);
            buttonReplaceCancel.Name = "buttonReplaceCancel";
            buttonReplaceCancel.Size = new Size(75, 25);
            buttonReplaceCancel.TabIndex = 2;
            buttonReplaceCancel.Text = "キャンセル";
            buttonReplaceCancel.UseVisualStyleBackColor = true;
            buttonReplaceCancel.Click += buttonReplaceCancel_Click;
            //
            // radioButtonManual
            //
            radioButtonManual.AutoSize = true;
            radioButtonManual.Dock = DockStyle.Fill;
            radioButtonManual.Location = new Point(3, 101);
            radioButtonManual.Name = "radioButtonManual";
            radioButtonManual.Size = new Size(268, 19);
            radioButtonManual.TabIndex = 4;
            radioButtonManual.Text = "手動選択";
            radioButtonManual.UseVisualStyleBackColor = true;
            radioButtonManual.CheckedChanged += radioButtonSource_CheckedChanged;
            //
            // labelManualCount
            //
            labelManualCount.Anchor = AnchorStyles.Right;
            labelManualCount.AutoSize = true;
            labelManualCount.Location = new Point(289, 103);
            labelManualCount.Name = "labelManualCount";
            labelManualCount.Size = new Size(28, 15);
            labelManualCount.TabIndex = 5;
            labelManualCount.Text = "0 本";
            //
            // tableLayoutPanelPick
            //
            tableLayoutPanelPick.AutoSize = true;
            tableLayoutPanelPick.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelPeaks.SetColumnSpan(tableLayoutPanelPick, 2);
            tableLayoutPanelPick.ColumnCount = 3;
            tableLayoutPanelPick.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelPick.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelPick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelPick.Controls.Add(buttonPick, 0, 0);
            tableLayoutPanelPick.Controls.Add(buttonFinishPick, 1, 0);
            tableLayoutPanelPick.Controls.Add(buttonClearManual, 2, 0);
            tableLayoutPanelPick.Dock = DockStyle.Fill;
            tableLayoutPanelPick.Location = new Point(17, 123);
            tableLayoutPanelPick.Margin = new Padding(17, 0, 0, 0);
            tableLayoutPanelPick.Name = "tableLayoutPanelPick";
            tableLayoutPanelPick.RowCount = 1;
            tableLayoutPanelPick.RowStyles.Add(new RowStyle());
            tableLayoutPanelPick.Size = new Size(303, 29);
            tableLayoutPanelPick.TabIndex = 6;
            //
            // buttonPick
            //
            buttonPick.AutoSize = true;
            buttonPick.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonPick.Location = new Point(3, 2);
            buttonPick.Margin = new Padding(3, 2, 3, 2);
            buttonPick.MinimumSize = new Size(75, 25);
            buttonPick.Name = "buttonPick";
            buttonPick.Size = new Size(83, 25);
            buttonPick.TabIndex = 0;
            buttonPick.Text = "プロファイル上で選ぶ";
            toolTip.SetToolTip(buttonPick, "プロファイルのピークを選びます。Esc で終了します。\r\nCtrl+クリック（またはダブルクリック）: 追加\r\nクリック: 選択\r\nCtrl+右クリック: 削除\r\n近くの頂点に吸着します（Alt を押している間を除く）。");
            buttonPick.UseVisualStyleBackColor = true;
            buttonPick.Click += buttonPick_Click;
            //
            // buttonFinishPick
            //
            buttonFinishPick.AutoSize = true;
            buttonFinishPick.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonFinishPick.Location = new Point(92, 2);
            buttonFinishPick.Margin = new Padding(3, 2, 3, 2);
            buttonFinishPick.MinimumSize = new Size(75, 25);
            buttonFinishPick.Name = "buttonFinishPick";
            buttonFinishPick.Size = new Size(79, 25);
            buttonFinishPick.TabIndex = 1;
            buttonFinishPick.Text = "選択を終了";
            buttonFinishPick.UseVisualStyleBackColor = true;
            buttonFinishPick.Click += buttonFinishPick_Click;
            //
            // buttonClearManual
            //
            buttonClearManual.AutoSize = true;
            buttonClearManual.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonClearManual.Location = new Point(177, 2);
            buttonClearManual.Margin = new Padding(3, 2, 3, 2);
            buttonClearManual.MinimumSize = new Size(75, 25);
            buttonClearManual.Name = "buttonClearManual";
            buttonClearManual.Size = new Size(75, 25);
            buttonClearManual.TabIndex = 2;
            buttonClearManual.Text = "すべて削除";
            buttonClearManual.UseVisualStyleBackColor = true;
            buttonClearManual.Click += buttonClearManual_Click;
            //
            // tableLayoutPanelElements
            //
            tableLayoutPanelElements.AutoSize = true;
            tableLayoutPanelElements.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelElements.ColumnCount = 2;
            tableLayoutPanelElements.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelElements.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelElements.Controls.Add(buttonElements, 0, 0);
            tableLayoutPanelElements.Controls.Add(labelElements, 1, 0);
            tableLayoutPanelElements.Dock = DockStyle.Fill;
            tableLayoutPanelElements.Location = new Point(6, 220);
            tableLayoutPanelElements.Margin = new Padding(0);
            tableLayoutPanelElements.Name = "tableLayoutPanelElements";
            tableLayoutPanelElements.RowCount = 1;
            tableLayoutPanelElements.RowStyles.Add(new RowStyle());
            tableLayoutPanelElements.Size = new Size(332, 29);
            tableLayoutPanelElements.TabIndex = 2;
            //
            // buttonElements
            //
            buttonElements.AutoSize = true;
            buttonElements.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonElements.Location = new Point(3, 2);
            buttonElements.Margin = new Padding(3, 2, 3, 2);
            buttonElements.MinimumSize = new Size(75, 25);
            buttonElements.Name = "buttonElements";
            buttonElements.Size = new Size(90, 25);
            buttonElements.TabIndex = 0;
            buttonElements.Text = "元素の指定...";
            toolTip.SetToolTip(buttonElements, "周期表を開き、検索結果に含める元素（青）と除外する\r\n元素（赤）を選択します。Si と O のみにするには、すべて\r\n赤にしてから、Si と O を黄に戻します。");
            buttonElements.UseVisualStyleBackColor = true;
            buttonElements.Click += buttonElements_Click;
            //
            // labelElements
            //
            labelElements.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            labelElements.AutoSize = true;
            labelElements.Location = new Point(99, 7);
            labelElements.Name = "labelElements";
            labelElements.Size = new Size(230, 15);
            labelElements.TabIndex = 1;
            labelElements.Text = "指定なし";
            //
            // tableLayoutPanelFind
            //
            tableLayoutPanelFind.AutoSize = true;
            tableLayoutPanelFind.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelFind.ColumnCount = 2;
            tableLayoutPanelFind.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelFind.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelFind.Controls.Add(buttonFind, 0, 0);
            tableLayoutPanelFind.Controls.Add(buttonStop, 1, 0);
            tableLayoutPanelFind.Dock = DockStyle.Fill;
            tableLayoutPanelFind.Location = new Point(6, 249);
            tableLayoutPanelFind.Margin = new Padding(0, 2, 0, 2);
            tableLayoutPanelFind.Name = "tableLayoutPanelFind";
            tableLayoutPanelFind.RowCount = 1;
            tableLayoutPanelFind.RowStyles.Add(new RowStyle());
            tableLayoutPanelFind.Size = new Size(332, 38);
            tableLayoutPanelFind.TabIndex = 3;
            //
            // buttonFind
            //
            buttonFind.BackColor = Color.SteelBlue;
            buttonFind.Dock = DockStyle.Fill;
            buttonFind.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            buttonFind.ForeColor = SystemColors.ControlLightLight;
            buttonFind.Location = new Point(3, 3);
            buttonFind.Name = "buttonFind";
            buttonFind.Size = new Size(238, 32);
            buttonFind.TabIndex = 0;
            buttonFind.Text = "検索";
            buttonFind.UseVisualStyleBackColor = false;
            buttonFind.Click += buttonFind_Click;
            //
            // buttonStop
            //
            buttonStop.AutoSize = true;
            buttonStop.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonStop.Dock = DockStyle.Fill;
            buttonStop.Location = new Point(247, 3);
            buttonStop.MinimumSize = new Size(75, 25);
            buttonStop.Name = "buttonStop";
            buttonStop.Size = new Size(82, 32);
            buttonStop.TabIndex = 1;
            buttonStop.Text = "停止";
            buttonStop.UseVisualStyleBackColor = true;
            buttonStop.Click += buttonStop_Click;
            //
            // tableLayoutPanelDetails
            //
            tableLayoutPanelDetails.AutoSize = true;
            tableLayoutPanelDetails.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelDetails.ColumnCount = 2;
            tableLayoutPanelDetails.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelDetails.Controls.Add(buttonDetails, 0, 0);
            tableLayoutPanelDetails.Controls.Add(labelDetails, 1, 0);
            tableLayoutPanelDetails.Dock = DockStyle.Fill;
            tableLayoutPanelDetails.Location = new Point(6, 291);
            tableLayoutPanelDetails.Margin = new Padding(0);
            tableLayoutPanelDetails.Name = "tableLayoutPanelDetails";
            tableLayoutPanelDetails.RowCount = 1;
            tableLayoutPanelDetails.RowStyles.Add(new RowStyle());
            tableLayoutPanelDetails.Size = new Size(332, 29);
            tableLayoutPanelDetails.TabIndex = 4;
            //
            // buttonDetails
            //
            buttonDetails.AutoSize = true;
            buttonDetails.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonDetails.FlatAppearance.BorderSize = 0;
            buttonDetails.FlatStyle = FlatStyle.Flat;
            buttonDetails.Location = new Point(3, 2);
            buttonDetails.Margin = new Padding(3, 2, 3, 2);
            buttonDetails.Name = "buttonDetails";
            buttonDetails.Size = new Size(90, 25);
            buttonDetails.TabIndex = 0;
            buttonDetails.Text = "▸ 詳細設定";
            buttonDetails.TextAlign = ContentAlignment.MiddleLeft;
            buttonDetails.UseVisualStyleBackColor = true;
            buttonDetails.Click += buttonDetails_Click;
            //
            // labelDetails
            //
            labelDetails.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            labelDetails.AutoSize = true;
            labelDetails.ForeColor = SystemColors.GrayText;
            labelDetails.Location = new Point(99, 7);
            labelDetails.Name = "labelDetails";
            labelDetails.Size = new Size(230, 15);
            labelDetails.TabIndex = 1;
            labelDetails.Text = "既定";
            //
            // tableLayoutPanelDetailItems
            //
            tableLayoutPanelDetailItems.AutoSize = true;
            tableLayoutPanelDetailItems.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelDetailItems.ColumnCount = 2;
            tableLayoutPanelDetailItems.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelDetailItems.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelDetailItems.Controls.Add(labelTolerance, 0, 0);
            tableLayoutPanelDetailItems.Controls.Add(comboBoxTolerance, 1, 0);
            tableLayoutPanelDetailItems.Controls.Add(labelStretch, 0, 1);
            tableLayoutPanelDetailItems.Controls.Add(comboBoxStretch, 1, 1);
            tableLayoutPanelDetailItems.Controls.Add(labelSensitivity, 0, 2);
            tableLayoutPanelDetailItems.Controls.Add(comboBoxSensitivity, 1, 2);
            tableLayoutPanelDetailItems.Controls.Add(checkBoxVerify, 0, 3);
            tableLayoutPanelDetailItems.SetColumnSpan(checkBoxVerify, 2);
            tableLayoutPanelDetailItems.Controls.Add(checkBoxLive, 0, 4);
            tableLayoutPanelDetailItems.SetColumnSpan(checkBoxLive, 2);
            tableLayoutPanelDetailItems.Controls.Add(checkBoxCod, 0, 5);
            tableLayoutPanelDetailItems.SetColumnSpan(checkBoxCod, 2);
            tableLayoutPanelDetailItems.Dock = DockStyle.Fill;
            tableLayoutPanelDetailItems.Location = new Point(26, 320);
            tableLayoutPanelDetailItems.Margin = new Padding(20, 0, 0, 0);
            tableLayoutPanelDetailItems.Name = "tableLayoutPanelDetailItems";
            tableLayoutPanelDetailItems.RowCount = 6;
            tableLayoutPanelDetailItems.RowStyles.Add(new RowStyle());
            tableLayoutPanelDetailItems.RowStyles.Add(new RowStyle());
            tableLayoutPanelDetailItems.RowStyles.Add(new RowStyle());
            tableLayoutPanelDetailItems.RowStyles.Add(new RowStyle());
            tableLayoutPanelDetailItems.RowStyles.Add(new RowStyle());
            tableLayoutPanelDetailItems.RowStyles.Add(new RowStyle());
            tableLayoutPanelDetailItems.Size = new Size(312, 106);
            tableLayoutPanelDetailItems.TabIndex = 5;
            //
            // labelTolerance
            //
            labelTolerance.Anchor = AnchorStyles.Left;
            labelTolerance.AutoSize = true;
            labelTolerance.Location = new Point(3, 6);
            labelTolerance.Name = "labelTolerance";
            labelTolerance.Size = new Size(79, 15);
            labelTolerance.TabIndex = 0;
            labelTolerance.Text = "d値の許容誤差";
            //
            // comboBoxTolerance
            //
            comboBoxTolerance.Anchor = AnchorStyles.Left;
            comboBoxTolerance.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxTolerance.Items.AddRange(new object[] { "0.2 %", "0.5 % (既定)", "1 %", "2 %" });
            comboBoxTolerance.Location = new Point(106, 2);
            comboBoxTolerance.Margin = new Padding(3, 2, 3, 2);
            comboBoxTolerance.Name = "comboBoxTolerance";
            comboBoxTolerance.Size = new Size(121, 23);
            comboBoxTolerance.TabIndex = 1;
            toolTip.SetToolTip(comboBoxTolerance, "観測された d 値とデータベースの d 値の差が、この割合\r\n以内のときに「一致」とみなします。");
            comboBoxTolerance.SelectedIndexChanged += comboBox_SelectedIndexChanged;
            //
            // labelStretch
            //
            labelStretch.Anchor = AnchorStyles.Left;
            labelStretch.AutoSize = true;
            labelStretch.Location = new Point(3, 33);
            labelStretch.Name = "labelStretch";
            labelStretch.Size = new Size(86, 15);
            labelStretch.TabIndex = 2;
            labelStretch.Text = "格子の伸縮";
            //
            // comboBoxStretch
            //
            comboBoxStretch.Anchor = AnchorStyles.Left;
            comboBoxStretch.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxStretch.Items.AddRange(new object[] { "0 % (既定)", "±2 %", "±5 %", "±10 %" });
            comboBoxStretch.Location = new Point(106, 29);
            comboBoxStretch.Margin = new Padding(3, 2, 3, 2);
            comboBoxStretch.Name = "comboBoxStretch";
            comboBoxStretch.Size = new Size(121, 23);
            comboBoxStretch.TabIndex = 3;
            toolTip.SetToolTip(comboBoxStretch, "高圧・高温などで格子が縮んだ（伸びた）試料のために、\r\n候補のすべての d 値を同じ割合で伸縮して比べます。\r\n大きくすると、偶然一致する候補も増えます。");
            comboBoxStretch.SelectedIndexChanged += comboBox_SelectedIndexChanged;
            //
            // labelSensitivity
            //
            labelSensitivity.Anchor = AnchorStyles.Left;
            labelSensitivity.AutoSize = true;
            labelSensitivity.Location = new Point(3, 60);
            labelSensitivity.Name = "labelSensitivity";
            labelSensitivity.Size = new Size(91, 15);
            labelSensitivity.TabIndex = 4;
            labelSensitivity.Text = "検出感度";
            //
            // comboBoxSensitivity
            //
            comboBoxSensitivity.Anchor = AnchorStyles.Left;
            comboBoxSensitivity.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxSensitivity.Items.AddRange(new object[] { "低", "中 (既定)", "高" });
            comboBoxSensitivity.Location = new Point(106, 56);
            comboBoxSensitivity.Margin = new Padding(3, 2, 3, 2);
            comboBoxSensitivity.Name = "comboBoxSensitivity";
            comboBoxSensitivity.Size = new Size(121, 23);
            comboBoxSensitivity.TabIndex = 5;
            toolTip.SetToolTip(comboBoxSensitivity, "高くすると、弱いピークまで検出します（本数も増えます）。");
            comboBoxSensitivity.SelectedIndexChanged += comboBox_SelectedIndexChanged;
            //
            // checkBoxVerify
            //
            checkBoxVerify.AutoSize = true;
            checkBoxVerify.Checked = true;
            checkBoxVerify.CheckState = CheckState.Checked;
            checkBoxVerify.Location = new Point(3, 84);
            checkBoxVerify.Name = "checkBoxVerify";
            checkBoxVerify.Size = new Size(206, 19);
            checkBoxVerify.TabIndex = 6;
            checkBoxVerify.Text = "候補の回折線をプロファイルと照合";
            toolTip.SetToolTip(checkBoxVerify, "位置の合った候補の回折線と強度を計算し、あるはずの線が\r\nプロファイルにあるかを調べて、順位を付けます（単色の\r\nX 線で、2θ で測定したプロファイルだけ）。強い選択配向などで\r\n強度が当てにならないときは、オフにしてください。");
            checkBoxVerify.UseVisualStyleBackColor = true;
            checkBoxVerify.CheckedChanged += comboBox_SelectedIndexChanged;
            //
            // checkBoxLive
            //
            checkBoxLive.AutoSize = true;
            checkBoxLive.Checked = true;
            checkBoxLive.CheckState = CheckState.Checked;
            checkBoxLive.Location = new Point(3, 109);
            checkBoxLive.Name = "checkBoxLive";
            checkBoxLive.Size = new Size(206, 19);
            checkBoxLive.TabIndex = 7;
            checkBoxLive.Text = "条件を変えるたびに自動で検索";
            toolTip.SetToolTip(checkBoxLive, "一度検索した後は、ピークや元素などを変えるたびに、自動で\r\n検索し直します。検索に 1 秒以上かかるときは、自動では検索\r\nしません（「検索」を押してください）。");
            checkBoxLive.UseVisualStyleBackColor = true;
            checkBoxLive.CheckedChanged += comboBox_SelectedIndexChanged;
            //
            // checkBoxCod
            //
            checkBoxCod.AutoSize = true;
            checkBoxCod.Location = new Point(3, 134);
            checkBoxCod.Name = "checkBoxCod";
            checkBoxCod.Size = new Size(206, 19);
            checkBoxCod.TabIndex = 8;
            checkBoxCod.Text = "COD も検索";
            toolTip.SetToolTip(checkBoxCod, "AMCSD（鉱物など）に加えて、COD（約 50 万件）も検索します。\r\n初めて使うときは、データベースの取得と読み込みに時間がかかり\r\nます。「結晶パラメーター」の COD と共用です。");
            checkBoxCod.UseVisualStyleBackColor = true;
            checkBoxCod.CheckedChanged += comboBox_SelectedIndexChanged;
            //
            // timerLive
            //
            timerLive.Interval = 150;
            timerLive.Tick += timerLive_Tick;
            //
            // tableLayoutPanelResult
            //
            tableLayoutPanelResult.AutoSize = true;
            tableLayoutPanelResult.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelResult.ColumnCount = 3;
            tableLayoutPanelResult.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelResult.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelResult.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelResult.Controls.Add(labelResult, 0, 0);
            tableLayoutPanelResult.Controls.Add(linkLabelMore, 1, 0);
            tableLayoutPanelResult.Controls.Add(linkLabelMinor, 2, 0);
            tableLayoutPanelResult.Dock = DockStyle.Fill;
            tableLayoutPanelResult.Location = new Point(6, 401);
            tableLayoutPanelResult.Margin = new Padding(0);
            tableLayoutPanelResult.Name = "tableLayoutPanelResult";
            tableLayoutPanelResult.RowCount = 1;
            tableLayoutPanelResult.RowStyles.Add(new RowStyle());
            tableLayoutPanelResult.Size = new Size(332, 21);
            tableLayoutPanelResult.TabIndex = 6;
            //
            // labelResult
            //
            labelResult.AutoSize = true;
            labelResult.Dock = DockStyle.Fill;
            labelResult.Location = new Point(3, 4);
            labelResult.Margin = new Padding(3, 4, 3, 2);
            labelResult.Name = "labelResult";
            labelResult.Size = new Size(200, 15);
            labelResult.TabIndex = 0;
            labelResult.Text = "候補 12 相、ピーク 14 本";
            //
            // linkLabelMore
            //
            linkLabelMore.Anchor = AnchorStyles.Right;
            linkLabelMore.AutoSize = true;
            linkLabelMore.Location = new Point(180, 4);
            linkLabelMore.Margin = new Padding(3, 4, 3, 2);
            linkLabelMore.Name = "linkLabelMore";
            linkLabelMore.Size = new Size(57, 15);
            linkLabelMore.TabIndex = 1;
            linkLabelMore.TabStop = true;
            linkLabelMore.Text = "さらに表示";
            linkLabelMore.LinkClicked += linkLabelMore_LinkClicked;
            //
            // linkLabelMinor
            //
            linkLabelMinor.Anchor = AnchorStyles.Right;
            linkLabelMinor.AutoSize = true;
            linkLabelMinor.Location = new Point(230, 4);
            linkLabelMinor.Margin = new Padding(3, 4, 3, 2);
            linkLabelMinor.Name = "linkLabelMinor";
            linkLabelMinor.Size = new Size(99, 15);
            linkLabelMinor.TabIndex = 2;
            linkLabelMinor.TabStop = true;
            linkLabelMinor.Text = "ほかの 300 相も表示";
            toolTip.SetToolTip(linkLabelMinor, "ほかの候補に比べて見込みの小さい相は、普段は表に出し\r\nません。混合物の微量な相を探すときは、表示してください。");
            linkLabelMinor.LinkClicked += linkLabelMinor_LinkClicked;
            //
            // progressBar
            //
            progressBar.Dock = DockStyle.Fill;
            progressBar.Location = new Point(9, 424);
            progressBar.Margin = new Padding(3, 2, 3, 2);
            progressBar.Name = "progressBar";
            progressBar.Size = new Size(326, 8);
            progressBar.TabIndex = 7;
            //
            // dataGridViewResult
            //
            dataGridViewResult.AllowUserToAddRows = false;
            dataGridViewResult.AllowUserToDeleteRows = false;
            dataGridViewResult.AllowUserToResizeRows = false;
            dataGridViewResult.BackgroundColor = SystemColors.Window;
            dataGridViewResult.BorderStyle = BorderStyle.Fixed3D;
            dataGridViewResult.CellBorderStyle = DataGridViewCellBorderStyle.None;
            dataGridViewResult.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridViewResult.Columns.AddRange(new DataGridViewColumn[] { ColumnName, ColumnSpaceGroup, ColumnMatched, ColumnAgreement, ColumnDeviation, ColumnStretch });
            dataGridViewResult.Dock = DockStyle.Fill;
            dataGridViewResult.Location = new Point(9, 437);
            dataGridViewResult.MinimumSize = new Size(0, 88);
            dataGridViewResult.MultiSelect = false;
            dataGridViewResult.Name = "dataGridViewResult";
            dataGridViewResult.ReadOnly = true;
            dataGridViewResult.RowHeadersVisible = false;
            dataGridViewResult.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridViewResult.Size = new Size(326, 88);
            dataGridViewResult.StandardTab = true;
            dataGridViewResult.TabIndex = 8;
            dataGridViewResult.CellMouseClick += dataGridViewResult_CellMouseClick;
            dataGridViewResult.CellMouseDoubleClick += dataGridViewResult_CellMouseDoubleClick;
            dataGridViewResult.SelectionChanged += dataGridViewResult_SelectionChanged;
            dataGridViewResult.KeyDown += dataGridViewResult_KeyDown;
            //
            // ColumnName
            //
            ColumnName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            ColumnName.HeaderText = "結晶名";
            ColumnName.MinimumWidth = 76;
            ColumnName.Name = "ColumnName";
            ColumnName.ReadOnly = true;
            ColumnName.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // ColumnSpaceGroup
            //
            ColumnSpaceGroup.HeaderText = "空間群";
            ColumnSpaceGroup.MinimumWidth = 48;
            ColumnSpaceGroup.Name = "ColumnSpaceGroup";
            ColumnSpaceGroup.ReadOnly = true;
            ColumnSpaceGroup.SortMode = DataGridViewColumnSortMode.NotSortable;
            ColumnSpaceGroup.Width = 86;
            //
            // ColumnMatched
            //
            ColumnMatched.HeaderText = "一致";
            ColumnMatched.ToolTipText = "位置が一致したピークの数 / 検索に用いたピークの数";
            ColumnMatched.MinimumWidth = 48;
            ColumnMatched.Name = "ColumnMatched";
            ColumnMatched.ReadOnly = true;
            ColumnMatched.SortMode = DataGridViewColumnSortMode.NotSortable;
            ColumnMatched.Width = 60;
            //
            // ColumnAgreement
            //
            ColumnAgreement.HeaderText = "整合度";
            ColumnAgreement.ToolTipText = "0〜100。検索に用いたピークの高さのうち、この相で覆える割合から、\nあるはずなのにプロファイルに無い回折線の分を引いた値。\nほかのピークに重なって見えないだけの線は、減点しません。\n存在する確率や量比ではなく、別のプロファイルの値とは比べられません。";
            ColumnAgreement.MinimumWidth = 48;
            ColumnAgreement.Name = "ColumnAgreement";
            ColumnAgreement.ReadOnly = true;
            ColumnAgreement.SortMode = DataGridViewColumnSortMode.NotSortable;
            ColumnAgreement.Width = 74;
            //
            // ColumnDeviation
            //
            ColumnDeviation.HeaderText = "d値のずれ";
            ColumnDeviation.ToolTipText = "一致したピークの、d 値の差（割合）の二乗平均平方根";
            ColumnDeviation.MinimumWidth = 48;
            ColumnDeviation.Name = "ColumnDeviation";
            ColumnDeviation.ReadOnly = true;
            ColumnDeviation.SortMode = DataGridViewColumnSortMode.NotSortable;
            ColumnDeviation.Width = 72;
            //
            // ColumnStretch
            //
            ColumnStretch.HeaderText = "伸縮";
            ColumnStretch.ToolTipText = "観測に合わせるために、候補の格子を伸縮した割合";
            ColumnStretch.MinimumWidth = 48;
            ColumnStretch.Name = "ColumnStretch";
            ColumnStretch.ReadOnly = true;
            ColumnStretch.SortMode = DataGridViewColumnSortMode.NotSortable;
            ColumnStretch.Width = 56;
            //
            // tableLayoutPanelRetry
            //
            tableLayoutPanelRetry.AutoSize = true;
            tableLayoutPanelRetry.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelRetry.ColumnCount = 1;
            tableLayoutPanelRetry.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelRetry.Controls.Add(buttonRetry, 0, 0);
            tableLayoutPanelRetry.Controls.Add(labelRetry, 0, 1);
            tableLayoutPanelRetry.Dock = DockStyle.Fill;
            tableLayoutPanelRetry.Location = new Point(6, 528);
            tableLayoutPanelRetry.Margin = new Padding(0);
            tableLayoutPanelRetry.Name = "tableLayoutPanelRetry";
            tableLayoutPanelRetry.RowCount = 2;
            tableLayoutPanelRetry.RowStyles.Add(new RowStyle());
            tableLayoutPanelRetry.RowStyles.Add(new RowStyle());
            tableLayoutPanelRetry.Size = new Size(332, 44);
            tableLayoutPanelRetry.TabIndex = 9;
            //
            // buttonRetry
            //
            buttonRetry.AutoSize = true;
            buttonRetry.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonRetry.Location = new Point(3, 2);
            buttonRetry.Margin = new Padding(3, 2, 3, 2);
            buttonRetry.MinimumSize = new Size(75, 25);
            buttonRetry.Name = "buttonRetry";
            buttonRetry.Size = new Size(153, 25);
            buttonRetry.TabIndex = 0;
            buttonRetry.Text = "格子の伸縮 ±5 % で再検索";
            buttonRetry.UseVisualStyleBackColor = true;
            buttonRetry.Click += buttonRetry_Click;
            //
            // labelRetry
            //
            labelRetry.AutoSize = true;
            labelRetry.Dock = DockStyle.Fill;
            labelRetry.ForeColor = SystemColors.GrayText;
            labelRetry.Location = new Point(3, 29);
            labelRetry.Name = "labelRetry";
            labelRetry.Size = new Size(326, 15);
            labelRetry.TabIndex = 1;
            labelRetry.Text = "すべての d 値を同じ割合で伸縮します。偶然一致する候補も増えます。";
            //
            // tableLayoutPanelAdd
            //
            tableLayoutPanelAdd.AutoSize = true;
            tableLayoutPanelAdd.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanelAdd.ColumnCount = 2;
            tableLayoutPanelAdd.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelAdd.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanelAdd.Controls.Add(labelPreview, 0, 0);
            tableLayoutPanelAdd.Controls.Add(buttonAdd, 1, 0);
            tableLayoutPanelAdd.Dock = DockStyle.Fill;
            tableLayoutPanelAdd.Location = new Point(6, 572);
            tableLayoutPanelAdd.Margin = new Padding(0);
            tableLayoutPanelAdd.Name = "tableLayoutPanelAdd";
            tableLayoutPanelAdd.RowCount = 1;
            tableLayoutPanelAdd.RowStyles.Add(new RowStyle());
            tableLayoutPanelAdd.Size = new Size(332, 31);
            tableLayoutPanelAdd.TabIndex = 10;
            //
            // labelPreview
            //
            labelPreview.AutoEllipsis = true;
            labelPreview.Dock = DockStyle.Fill;
            labelPreview.Location = new Point(3, 0);
            labelPreview.Name = "labelPreview";
            labelPreview.Size = new Size(198, 31);
            labelPreview.TabIndex = 0;
            labelPreview.Text = "未選択";
            labelPreview.TextAlign = ContentAlignment.MiddleLeft;
            //
            // buttonAdd
            //
            buttonAdd.AutoSize = true;
            buttonAdd.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttonAdd.Location = new Point(207, 3);
            buttonAdd.MinimumSize = new Size(75, 25);
            buttonAdd.Name = "buttonAdd";
            buttonAdd.Size = new Size(122, 25);
            buttonAdd.TabIndex = 1;
            buttonAdd.Text = "結晶リストに追加(&A)";
            toolTip.SetToolTip(buttonAdd, "選択中の候補を、結晶リストに追加します。\r\n押すまで、結晶リストは変わりません。");
            buttonAdd.UseVisualStyleBackColor = true;
            buttonAdd.Click += buttonAdd_Click;
            //
            // labelGuide
            //
            labelGuide.AutoSize = true;
            labelGuide.BackColor = SystemColors.Info;
            labelGuide.BorderStyle = BorderStyle.FixedSingle;
            labelGuide.Dock = DockStyle.Fill;
            labelGuide.ForeColor = SystemColors.InfoText;
            labelGuide.Location = new Point(9, 606);
            labelGuide.Margin = new Padding(3, 3, 3, 0);
            labelGuide.MinimumSize = new Size(0, 36);
            labelGuide.Name = "labelGuide";
            labelGuide.Padding = new Padding(2);
            labelGuide.Size = new Size(326, 36);
            labelGuide.TabIndex = 11;
            labelGuide.Text = "「検索」を押すと、ピークを検出し、その位置から候補を検索します。";
            labelGuide.TextAlign = ContentAlignment.MiddleLeft;
            //
            // toolTip
            //
            toolTip.AutoPopDelay = 10000;
            toolTip.InitialDelay = 500;
            toolTip.IsBalloon = true;
            toolTip.ReshowDelay = 100;
            //
            // FormPhaseFinder
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(460, 660);
            Controls.Add(tableLayoutPanelRoot);
            Font = new Font("Segoe UI", 9F);
            KeyPreview = true;
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new Size(300, 480);
            Name = "FormPhaseFinder";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "結晶相検索";
            FormClosing += FormPhaseFinder_FormClosing;
            VisibleChanged += FormPhaseFinder_VisibleChanged;
            tableLayoutPanelRoot.ResumeLayout(false);
            tableLayoutPanelRoot.PerformLayout();
            tableLayoutPanelTarget.ResumeLayout(false);
            tableLayoutPanelTarget.PerformLayout();
            groupBoxPeaks.ResumeLayout(false);
            groupBoxPeaks.PerformLayout();
            tableLayoutPanelPeaks.ResumeLayout(false);
            tableLayoutPanelPeaks.PerformLayout();
            tableLayoutPanelReplace.ResumeLayout(false);
            tableLayoutPanelReplace.PerformLayout();
            tableLayoutPanelPick.ResumeLayout(false);
            tableLayoutPanelPick.PerformLayout();
            tableLayoutPanelElements.ResumeLayout(false);
            tableLayoutPanelElements.PerformLayout();
            tableLayoutPanelFind.ResumeLayout(false);
            tableLayoutPanelFind.PerformLayout();
            tableLayoutPanelDetails.ResumeLayout(false);
            tableLayoutPanelDetails.PerformLayout();
            tableLayoutPanelDetailItems.ResumeLayout(false);
            tableLayoutPanelDetailItems.PerformLayout();
            tableLayoutPanelResult.ResumeLayout(false);
            tableLayoutPanelResult.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridViewResult).EndInit();
            tableLayoutPanelRetry.ResumeLayout(false);
            tableLayoutPanelRetry.PerformLayout();
            tableLayoutPanelAdd.ResumeLayout(false);
            tableLayoutPanelAdd.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel tableLayoutPanelRoot;
        private TableLayoutPanel tableLayoutPanelTarget;
        private Label labelTarget;
        private Label labelAxis;
        private GroupBox groupBoxPeaks;
        private TableLayoutPanel tableLayoutPanelPeaks;
        private RadioButton radioButtonAuto;
        private Label labelAutoCount;
        private Button buttonCopy;
        private TableLayoutPanel tableLayoutPanelReplace;
        private Label labelReplace;
        private Button buttonReplace;
        private Button buttonReplaceCancel;
        private RadioButton radioButtonManual;
        private Label labelManualCount;
        private TableLayoutPanel tableLayoutPanelPick;
        private Button buttonPick;
        private Button buttonFinishPick;
        private Button buttonClearManual;
        private TableLayoutPanel tableLayoutPanelElements;
        private Button buttonElements;
        private Label labelElements;
        private TableLayoutPanel tableLayoutPanelFind;
        private Button buttonFind;
        private Button buttonStop;
        private TableLayoutPanel tableLayoutPanelDetails;
        private Button buttonDetails;
        private Label labelDetails;
        private TableLayoutPanel tableLayoutPanelDetailItems;
        private Label labelTolerance;
        private ComboBox comboBoxTolerance;
        private Label labelStretch;
        private ComboBox comboBoxStretch;
        private Label labelSensitivity;
        private ComboBox comboBoxSensitivity;
        private CheckBox checkBoxVerify;
        private CheckBox checkBoxKnown;
        private CheckBox checkBoxLive;
        private CheckBox checkBoxCod;
        private System.Windows.Forms.Timer timerLive;
        private TableLayoutPanel tableLayoutPanelResult;
        private Label labelResult;
        private LinkLabel linkLabelMore;
        private LinkLabel linkLabelMinor;
        private ProgressBar progressBar;
        private Crystallography.Controls.DpiAwareDataGridView dataGridViewResult;
        private DataGridViewTextBoxColumn ColumnName;
        private DataGridViewTextBoxColumn ColumnSpaceGroup;
        private DataGridViewTextBoxColumn ColumnMatched;
        private DataGridViewTextBoxColumn ColumnAgreement;
        private DataGridViewTextBoxColumn ColumnDeviation;
        private DataGridViewTextBoxColumn ColumnStretch;
        private TableLayoutPanel tableLayoutPanelRetry;
        private Button buttonRetry;
        private Label labelRetry;
        private TableLayoutPanel tableLayoutPanelAdd;
        private Label labelPreview;
        private Button buttonAdd;
        private Label labelGuide;
        private ToolTip toolTip;
    }
}
