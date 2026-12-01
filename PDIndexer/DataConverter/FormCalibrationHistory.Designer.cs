using System.Drawing;
using System.Windows.Forms;

namespace PDIndexer
{
    partial class FormCalibrationHistory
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
            tableLayoutPanel = new TableLayoutPanel();
            textBoxPath = new TextBox();
            buttonOpen = new Button();
            labelHeading = new Label();
            comboBoxHeading = new ComboBox();
            dataGridView = new Crystallography.Controls.DpiAwareDataGridView();
            ColumnChannel = new DataGridViewTextBoxColumn();
            ColumnHistory = new DataGridViewComboBoxColumn();
            ColumnA0 = new DataGridViewTextBoxColumn();
            ColumnA1 = new DataGridViewTextBoxColumn();
            ColumnA2 = new DataGridViewTextBoxColumn();
            labelStatus = new Label();
            flowLayoutPanel = new FlowLayoutPanel();
            buttonCancel = new Button();
            buttonOK = new Button();
            tableLayoutPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView).BeginInit();
            flowLayoutPanel.SuspendLayout();
            SuspendLayout();
            //
            // tableLayoutPanel
            //
            tableLayoutPanel.ColumnCount = 3;
            tableLayoutPanel.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanel.Controls.Add(textBoxPath, 0, 0);
            tableLayoutPanel.Controls.Add(buttonOpen, 2, 0);
            tableLayoutPanel.Controls.Add(labelHeading, 0, 1);
            tableLayoutPanel.Controls.Add(comboBoxHeading, 1, 1);
            tableLayoutPanel.Controls.Add(dataGridView, 0, 2);
            tableLayoutPanel.Controls.Add(labelStatus, 0, 3);
            tableLayoutPanel.Controls.Add(flowLayoutPanel, 0, 4);
            tableLayoutPanel.Dock = DockStyle.Fill;
            tableLayoutPanel.Location = new Point(0, 0);
            tableLayoutPanel.Name = "tableLayoutPanel";
            tableLayoutPanel.Padding = new Padding(6);
            tableLayoutPanel.RowCount = 5;
            tableLayoutPanel.RowStyles.Add(new RowStyle());
            tableLayoutPanel.RowStyles.Add(new RowStyle());
            tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanel.RowStyles.Add(new RowStyle());
            tableLayoutPanel.RowStyles.Add(new RowStyle());
            tableLayoutPanel.Size = new Size(444, 291);
            tableLayoutPanel.TabIndex = 0;
            //
            // textBoxPath
            //
            textBoxPath.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            tableLayoutPanel.SetColumnSpan(textBoxPath, 2);
            textBoxPath.Location = new Point(9, 11);
            textBoxPath.Name = "textBoxPath";
            textBoxPath.ReadOnly = true;
            textBoxPath.Size = new Size(345, 23);
            textBoxPath.TabIndex = 0;
            //
            // buttonOpen
            //
            buttonOpen.AutoSize = true;
            buttonOpen.Location = new Point(360, 9);
            buttonOpen.MinimumSize = new Size(75, 27);
            buttonOpen.Name = "buttonOpen";
            buttonOpen.Size = new Size(75, 27);
            buttonOpen.TabIndex = 1;
            buttonOpen.Text = "Open...";
            buttonOpen.UseVisualStyleBackColor = true;
            buttonOpen.Click += buttonOpen_Click;
            //
            // labelHeading
            //
            labelHeading.Anchor = AnchorStyles.Left;
            labelHeading.AutoSize = true;
            labelHeading.Location = new Point(9, 46);
            labelHeading.Name = "labelHeading";
            labelHeading.Size = new Size(34, 15);
            labelHeading.TabIndex = 2;
            labelHeading.Text = "Entry";
            //
            // comboBoxHeading
            //
            comboBoxHeading.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            tableLayoutPanel.SetColumnSpan(comboBoxHeading, 2);
            comboBoxHeading.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxHeading.Location = new Point(49, 42);
            comboBoxHeading.Name = "comboBoxHeading";
            comboBoxHeading.Size = new Size(386, 23);
            comboBoxHeading.TabIndex = 3;
            comboBoxHeading.SelectedIndexChanged += comboBoxHeading_SelectedIndexChanged;
            //
            // dataGridView
            //
            dataGridView.AllowUserToAddRows = false;
            dataGridView.AllowUserToDeleteRows = false;
            dataGridView.AllowUserToResizeRows = false;
            dataGridView.BackgroundColor = SystemColors.Window;
            dataGridView.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView.Columns.AddRange(new DataGridViewColumn[] { ColumnChannel, ColumnHistory, ColumnA0, ColumnA1, ColumnA2 });
            tableLayoutPanel.SetColumnSpan(dataGridView, 3);
            dataGridView.Dock = DockStyle.Fill;
            dataGridView.Location = new Point(9, 71);
            dataGridView.Name = "dataGridView";
            dataGridView.EditMode = DataGridViewEditMode.EditOnEnter;
            dataGridView.RowHeadersVisible = false;
            dataGridView.Size = new Size(426, 152);
            dataGridView.TabIndex = 4;
            dataGridView.CellValueChanged += dataGridView_CellValueChanged;
            dataGridView.CurrentCellDirtyStateChanged += dataGridView_CurrentCellDirtyStateChanged;
            //
            // ColumnChannel
            //
            ColumnChannel.HeaderText = "Data";
            ColumnChannel.Name = "ColumnChannel";
            ColumnChannel.ReadOnly = true;
            ColumnChannel.SortMode = DataGridViewColumnSortMode.NotSortable;
            ColumnChannel.Width = 60;
            //
            // ColumnHistory
            //
            ColumnHistory.FlatStyle = FlatStyle.Flat;
            ColumnHistory.HeaderText = "History";
            ColumnHistory.Name = "ColumnHistory";
            ColumnHistory.Width = 70;
            //
            // ColumnA0
            //
            ColumnA0.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            ColumnA0.HeaderText = "a0 (eV)";
            ColumnA0.Name = "ColumnA0";
            ColumnA0.ReadOnly = true;
            ColumnA0.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // ColumnA1
            //
            ColumnA1.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            ColumnA1.HeaderText = "a1 (eV/ch)";
            ColumnA1.Name = "ColumnA1";
            ColumnA1.ReadOnly = true;
            ColumnA1.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // ColumnA2
            //
            ColumnA2.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            ColumnA2.HeaderText = "a2 (eV/ch²)";
            ColumnA2.Name = "ColumnA2";
            ColumnA2.ReadOnly = true;
            ColumnA2.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // labelStatus
            //
            labelStatus.AutoSize = true;
            tableLayoutPanel.SetColumnSpan(labelStatus, 3);
            labelStatus.Dock = DockStyle.Fill;
            labelStatus.Location = new Point(9, 226);
            labelStatus.MinimumSize = new Size(0, 18);
            labelStatus.Name = "labelStatus";
            labelStatus.Size = new Size(426, 18);
            labelStatus.TabIndex = 5;
            labelStatus.Text = "Data ch00, ch01 · History d1, d2";
            //
            // flowLayoutPanel
            //
            flowLayoutPanel.AutoSize = true;
            flowLayoutPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tableLayoutPanel.SetColumnSpan(flowLayoutPanel, 3);
            flowLayoutPanel.Controls.Add(buttonCancel);
            flowLayoutPanel.Controls.Add(buttonOK);
            flowLayoutPanel.Dock = DockStyle.Fill;
            flowLayoutPanel.FlowDirection = FlowDirection.RightToLeft;
            flowLayoutPanel.Location = new Point(9, 247);
            flowLayoutPanel.Name = "flowLayoutPanel";
            flowLayoutPanel.Size = new Size(426, 35);
            flowLayoutPanel.TabIndex = 6;
            //
            // buttonCancel
            //
            buttonCancel.DialogResult = DialogResult.Cancel;
            buttonCancel.Location = new Point(348, 3);
            buttonCancel.Name = "buttonCancel";
            buttonCancel.Size = new Size(75, 27);
            buttonCancel.TabIndex = 1;
            buttonCancel.Text = "Cancel";
            buttonCancel.UseVisualStyleBackColor = true;
            //
            // buttonOK
            //
            buttonOK.DialogResult = DialogResult.OK;
            buttonOK.Location = new Point(267, 3);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new Size(75, 27);
            buttonOK.TabIndex = 0;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            //
            // FormCalibrationHistory
            //
            AcceptButton = buttonOK;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            CancelButton = buttonCancel;
            ClientSize = new Size(444, 291);
            Controls.Add(tableLayoutPanel);
            Font = new Font("Segoe UI", 9F);
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new Size(360, 260);
            Name = "FormCalibrationHistory";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Calibration history";
            tableLayoutPanel.ResumeLayout(false);
            tableLayoutPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView).EndInit();
            flowLayoutPanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel tableLayoutPanel;
        private TextBox textBoxPath;
        private Button buttonOpen;
        private Label labelHeading;
        private ComboBox comboBoxHeading;
        private Crystallography.Controls.DpiAwareDataGridView dataGridView;
        private DataGridViewTextBoxColumn ColumnChannel;
        private DataGridViewComboBoxColumn ColumnHistory;
        private DataGridViewTextBoxColumn ColumnA0;
        private DataGridViewTextBoxColumn ColumnA1;
        private DataGridViewTextBoxColumn ColumnA2;
        private Label labelStatus;
        private FlowLayoutPanel flowLayoutPanel;
        private Button buttonCancel;
        private Button buttonOK;
    }
}
