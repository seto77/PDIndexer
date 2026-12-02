namespace PDIndexer
{
    partial class FormDataConverter
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.ToolTip toolTip; // 260531Cl 追加

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormDataConverter));
            components = new System.ComponentModel.Container(); // 260531Cl 追加: ToolTip 用 IContainer を生成(Dispose は既存の components.Dispose() が処理)
            toolTip = new System.Windows.Forms.ToolTip(components); // 260531Cl 追加
            groupBoxEDX = new System.Windows.Forms.GroupBox();
            panel1 = new System.Windows.Forms.Panel();
            buttonCalibrationHistory = new System.Windows.Forms.Button();
            numericBoxLowEnergyCutoff = new Crystallography.Controls.NumericBox();
            checkBoxLowEnergyCutoff = new System.Windows.Forms.CheckBox();
            flowLayoutPanelEDX = new System.Windows.Forms.FlowLayoutPanel();
            label2 = new System.Windows.Forms.Label();
            textBox = new System.Windows.Forms.TextBox();
            buttonOK = new System.Windows.Forms.Button();
            buttonCancel = new System.Windows.Forms.Button();
            flowLayoutPanel1 = new System.Windows.Forms.FlowLayoutPanel();
            label6 = new System.Windows.Forms.Label();
            groupBox1 = new System.Windows.Forms.GroupBox();
            label1 = new System.Windows.Forms.Label();
            groupBox2 = new System.Windows.Forms.GroupBox();
            numericalTextBox1 = new Crystallography.Controls.NumericBox();
            horizontalAxisUserControl = new Crystallography.Controls.HorizontalAxisUserControl();
            groupBoxEDX.SuspendLayout();
            panel1.SuspendLayout();
            flowLayoutPanel1.SuspendLayout();
            groupBox1.SuspendLayout();
            groupBox2.SuspendLayout();
            SuspendLayout();
            // 
            // groupBoxEDX
            // 
            resources.ApplyResources(groupBoxEDX, "groupBoxEDX");
            groupBoxEDX.Controls.Add(panel1);
            groupBoxEDX.Controls.Add(flowLayoutPanelEDX);
            groupBoxEDX.Controls.Add(label2);
            groupBoxEDX.Name = "groupBoxEDX";
            groupBoxEDX.TabStop = false;
            // 
            // panel1
            // 
            resources.ApplyResources(panel1, "panel1");
            panel1.Controls.Add(buttonCalibrationHistory);
            panel1.Controls.Add(numericBoxLowEnergyCutoff);
            panel1.Controls.Add(checkBoxLowEnergyCutoff);
            panel1.Name = "panel1";
            // 
            // buttonCalibrationHistory
            //
            buttonCalibrationHistory.AutoSize = true;
            buttonCalibrationHistory.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            buttonCalibrationHistory.Dock = System.Windows.Forms.DockStyle.Right;
            buttonCalibrationHistory.Name = "buttonCalibrationHistory";
            buttonCalibrationHistory.TabIndex = 2;
            buttonCalibrationHistory.Text = "Calibration history...";
            buttonCalibrationHistory.UseVisualStyleBackColor = true;
            buttonCalibrationHistory.Click += buttonCalibrationHistory_Click;
            //
            // numericBoxLowEnergyCutoff
            //
            numericBoxLowEnergyCutoff.BackColor = System.Drawing.Color.Transparent;
            resources.ApplyResources(numericBoxLowEnergyCutoff, "numericBoxLowEnergyCutoff");
            numericBoxLowEnergyCutoff.Name = "numericBoxLowEnergyCutoff";
            numericBoxLowEnergyCutoff.RadianValue = 174.53292519943295D;
            numericBoxLowEnergyCutoff.RoundErrorAccuracy = -1;
            numericBoxLowEnergyCutoff.ShowUpDown = true;
            numericBoxLowEnergyCutoff.SmartIncrement = true;
            numericBoxLowEnergyCutoff.Value = 10000D;
            // 
            // checkBoxLowEnergyCutoff
            // 
            resources.ApplyResources(checkBoxLowEnergyCutoff, "checkBoxLowEnergyCutoff");
            checkBoxLowEnergyCutoff.Name = "checkBoxLowEnergyCutoff";
            checkBoxLowEnergyCutoff.UseVisualStyleBackColor = true;
            // 
            // flowLayoutPanelEDX
            // 
            resources.ApplyResources(flowLayoutPanelEDX, "flowLayoutPanelEDX");
            flowLayoutPanelEDX.Name = "flowLayoutPanelEDX";
            // 
            // label2
            // 
            resources.ApplyResources(label2, "label2");
            label2.Name = "label2";
            // 
            // textBox
            // 
            resources.ApplyResources(textBox, "textBox");
            textBox.Name = "textBox";
            textBox.ReadOnly = true;
            // 
            // buttonOK
            // 
            resources.ApplyResources(buttonOK, "buttonOK");
            buttonOK.DialogResult = System.Windows.Forms.DialogResult.OK;
            buttonOK.Name = "buttonOK";
            buttonOK.UseVisualStyleBackColor = true;
            // 
            // buttonCancel
            // 
            resources.ApplyResources(buttonCancel, "buttonCancel");
            buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            buttonCancel.Name = "buttonCancel";
            buttonCancel.UseVisualStyleBackColor = true;
            // 
            // flowLayoutPanel1
            // 
            resources.ApplyResources(flowLayoutPanel1, "flowLayoutPanel1");
            flowLayoutPanel1.Controls.Add(buttonCancel);
            flowLayoutPanel1.Controls.Add(buttonOK);
            flowLayoutPanel1.Name = "flowLayoutPanel1";
            // 
            // label6
            // 
            resources.ApplyResources(label6, "label6");
            label6.Name = "label6";
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(label1);
            resources.ApplyResources(groupBox1, "groupBox1");
            groupBox1.Name = "groupBox1";
            groupBox1.TabStop = false;
            // 
            // label1
            // 
            resources.ApplyResources(label1, "label1");
            label1.Name = "label1";
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(label6);
            groupBox2.Controls.Add(numericalTextBox1);
            resources.ApplyResources(groupBox2, "groupBox2");
            groupBox2.Name = "groupBox2";
            groupBox2.TabStop = false;
            // 
            // numericalTextBox1
            // 
            resources.ApplyResources(numericalTextBox1, "numericalTextBox1");
            numericalTextBox1.BackColor = System.Drawing.SystemColors.Control;
            numericalTextBox1.FooterBackColor = System.Drawing.SystemColors.Control;
            numericalTextBox1.HeaderBackColor = System.Drawing.SystemColors.Control;
            numericalTextBox1.Name = "numericalTextBox1";
            numericalTextBox1.RadianValue = 0.017453292519943295D;
            numericalTextBox1.RoundErrorAccuracy = -1;
            numericalTextBox1.SkipEventDuringInput = false;
            numericalTextBox1.SmartIncrement = true;
            numericalTextBox1.ThousandsSeparator = true;
            numericalTextBox1.Value = 1D;
            // 
            // horizontalAxisUserControl
            // 
            resources.ApplyResources(horizontalAxisUserControl, "horizontalAxisUserControl");
            horizontalAxisUserControl.AxisMode = Crystallography.HorizontalAxis.NeutronTOF;
            horizontalAxisUserControl.DspacingUnit = Crystallography.LengthUnitEnum.Angstrom;
            horizontalAxisUserControl.ElectronAccVol = 34.49324999D;
            horizontalAxisUserControl.ElectronAccVoltageText = "34.49324999";
            horizontalAxisUserControl.EnergyUnit = Crystallography.EnergyUnitEnum.eV;
            horizontalAxisUserControl.HorizontalAxisProperty = (Crystallography.HorizontalAxisProperty)resources.GetObject("horizontalAxisUserControl.HorizontalAxisProperty");
            horizontalAxisUserControl.Name = "horizontalAxisUserControl";
            horizontalAxisUserControl.TakeoffAngle = 0.087266462599716474D;
            horizontalAxisUserControl.TakeoffAngleText = "5";
            horizontalAxisUserControl.TofAngle = 1.5707963267948966D;
            horizontalAxisUserControl.TofAngleText = "90";
            horizontalAxisUserControl.TofLength = 42D;
            horizontalAxisUserControl.TofTimeUnit = Crystallography.TimeUnitEnum.MicroSecond;
            horizontalAxisUserControl.TwoThetaUnit = Crystallography.AngleUnitEnum.Degree;
            horizontalAxisUserControl.WaveColor = Crystallography.WaveColor.FlatWhite;
            horizontalAxisUserControl.WaveLength = 0.154D;
            horizontalAxisUserControl.WaveLengthText = "1.54";
            horizontalAxisUserControl.WaveNumberUnit = Crystallography.LengthUnitEnum.AngstromInverse;
            horizontalAxisUserControl.WaveSource = Crystallography.WaveSource.Neutron;
            horizontalAxisUserControl.XrayLine = Crystallography.XrayLine.Ka1;
            horizontalAxisUserControl.XrayNumber = 0;
            horizontalAxisUserControl.AxisPropertyChanged += horizontalAxisUserControl_AxisPropertyChanged;
            // 
            // FormDataConverter
            // 
            AcceptButton = buttonOK;
            resources.ApplyResources(this, "$this");
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = buttonCancel;
            ControlBox = false;
            Controls.Add(textBox);
            Controls.Add(groupBox2);
            Controls.Add(groupBoxEDX);
            Controls.Add(groupBox1);
            Controls.Add(horizontalAxisUserControl);
            Controls.Add(flowLayoutPanel1);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            Name = "FormDataConverter";
            groupBoxEDX.ResumeLayout(false);
            groupBoxEDX.PerformLayout();
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            flowLayoutPanel1.ResumeLayout(false);
            flowLayoutPanel1.PerformLayout();
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            groupBox2.ResumeLayout(false);
            groupBox2.PerformLayout();
            // 260531Cl 追加: ToolTip 表示設定(バルーン統一・長文向け遅延)。AutomaticDelay は設定しない(5000ちょうど回避)
            toolTip.IsBalloon = true;
            toolTip.AutoPopDelay = 10000;
            toolTip.InitialDelay = 500;
            toolTip.ReshowDelay = 100;
            // 260531Cl 追加: ToolTip 配線(文案は resx/ja.resx)
            toolTip.SetToolTip(numericalTextBox1, resources.GetString("numericalTextBox1.ToolTip"));
            toolTip.SetToolTip(checkBoxLowEnergyCutoff, resources.GetString("checkBoxLowEnergyCutoff.ToolTip"));
            toolTip.SetToolTip(numericBoxLowEnergyCutoff, resources.GetString("numericBoxLowEnergyCutoff.ToolTip"));
            toolTip.SetToolTip(horizontalAxisUserControl, resources.GetString("horizontalAxisUserControl.ToolTip"));
            toolTip.SetToolTip(buttonOK, resources.GetString("buttonOK.ToolTip"));
            toolTip.SetToolTip(buttonCancel, resources.GetString("buttonCancel.ToolTip"));
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.GroupBox groupBoxEDX;
        private System.Windows.Forms.Button buttonOK;
        private System.Windows.Forms.Button buttonCancel;
        public Crystallography.Controls.HorizontalAxisUserControl horizontalAxisUserControl;
        public System.Windows.Forms.TextBox textBox;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanel1;
        private Crystallography.Controls.NumericBox numericalTextBox1;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private Crystallography.Controls.NumericBox numericBoxLowEnergyCutoff;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Button buttonCalibrationHistory;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanelEDX;
        private System.Windows.Forms.CheckBox checkBoxLowEnergyCutoff;
    }
}