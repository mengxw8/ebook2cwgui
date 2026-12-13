namespace CW
{
    partial class Player
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Player));
            noiseGroupBox = new GroupBox();
            noiseCheckBox = new CheckBox();
            snrLabel = new Label();
            snrBox = new NumericUpDown();
            groupBox5 = new FlowLayoutPanel();
            groupBox4 = new GroupBox();
            ExportBtn = new Button();
            groupBox3 = new GroupBox();
            StartBtn = new Button();
            StopBtn = new Button();
            ReplayBtn = new Button();
            ContinueBtn = new Button();
            PauseBtn = new Button();
            groupBox2 = new GroupBox();
            waveList = new ComboBox();
            label4 = new Label();
            CodingDefinitionBtn = new Button();
            speedBox = new NumericUpDown();
            toneBox = new NumericUpDown();
            label2 = new Label();
            label1 = new Label();
            groupBox1 = new GroupBox();
            FilePathLbl = new Label();
            label3 = new Label();
            SelectFileBtn = new Button();
            groupBox6 = new GroupBox();
            ContentTxb = new RichTextBox();
            noiseGroupBox.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)snrBox).BeginInit();
            groupBox5.SuspendLayout();
            groupBox4.SuspendLayout();
            groupBox3.SuspendLayout();
            groupBox2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)speedBox).BeginInit();
            ((System.ComponentModel.ISupportInitialize)toneBox).BeginInit();
            groupBox1.SuspendLayout();
            groupBox6.SuspendLayout();
            SuspendLayout();
            // 
            // groupBox5
            // 
            // 文件和参数作为一个整体换行，正文始终占据配置区下方的剩余空间。
            var fileSettings = new Panel { Size = new Size(595, 114) };
            fileSettings.Controls.AddRange(new Control[] { groupBox1, groupBox2 });
            groupBox5.Dock = DockStyle.Top;
            groupBox5.AutoSize = true;
            groupBox5.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            groupBox5.WrapContents = true;
            groupBox5.Controls.AddRange(new Control[] { fileSettings, groupBox3, groupBox4, noiseGroupBox });
            groupBox5.Name = "groupBox5";
            groupBox5.Size = new Size(1314, 111);
            groupBox5.TabIndex = 0;
            groupBox5.TabStop = false;
            groupBox5.Text = "配置";
            // 
            // noiseGroupBox
            //
            noiseGroupBox.Controls.Add(noiseCheckBox);
            noiseGroupBox.Controls.Add(snrLabel);
            noiseGroupBox.Controls.Add(snrBox);
            channelModeBox = new ComboBox { Name = "channelModeBox", DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(188, 19), Width = 155 };
            channelModeBox.Items.AddRange(new object[] { "白噪声", "衰落信道", "脉冲干扰", "多径回声" });
            channelModeBox.SelectedIndex = 0;
            channelModeBox.SelectedIndexChanged += NoiseSettingsChanged;
            channelStrengthLabel = new Label { Text = "强度(%):", AutoSize = true, Location = new Point(188, 54) };
            channelStrengthBox = new NumericUpDown { Name = "channelStrengthBox", Minimum = 0, Maximum = 200, Value = 100, Increment = 5, Location = new Point(270, 50), Width = 73 };
            channelStrengthBox.ValueChanged += NoiseSettingsChanged;
            noiseGroupBox.Controls.AddRange(new Control[] { channelModeBox, channelStrengthLabel, channelStrengthBox });
            noiseGroupBox.Location = new Point(909, 14);
            noiseGroupBox.Name = "noiseGroupBox";
            noiseGroupBox.Size = new Size(360, 90);
            noiseGroupBox.TabIndex = 4;
            noiseGroupBox.TabStop = false;
            noiseGroupBox.Text = "信道设置";
            noiseCheckBox.AutoSize = true;
            noiseCheckBox.Location = new Point(10, 20);
            noiseCheckBox.Name = "noiseCheckBox";
            noiseCheckBox.TabIndex = 13;
            noiseCheckBox.Text = "启用背景噪声";
            noiseCheckBox.CheckedChanged += NoiseSettingsChanged;
            snrLabel.AutoSize = true;
            snrLabel.Location = new Point(10, 54);
            snrLabel.Text = "信噪比(dB):";
            snrBox.Location = new Point(92, 50);
            snrBox.Name = "snrBox";
            snrBox.Minimum = -10;
            snrBox.Maximum = 10;
            snrBox.Size = new Size(72, 23);
            snrBox.TabIndex = 21;
            snrBox.Enabled = false;
            snrBox.ValueChanged += NoiseSettingsChanged;
            //
            // groupBox4
            // 
            groupBox4.Controls.Add(ExportBtn);
            groupBox4.Location = new Point(780, 14);
            groupBox4.Name = "groupBox4";
            groupBox4.Size = new Size(123, 90);
            groupBox4.TabIndex = 3;
            groupBox4.TabStop = false;
            groupBox4.Text = "导出";
            // 
            // ExportBtn
            // 
            ExportBtn.Location = new Point(24, 42);
            ExportBtn.Name = "ExportBtn";
            ExportBtn.Size = new Size(75, 31);
            ExportBtn.TabIndex = 20;
            ExportBtn.Text = "导出音频";
            ExportBtn.UseVisualStyleBackColor = true;
            ExportBtn.Click += ExportBtn_Click;
            // 
            // groupBox3
            // 
            groupBox3.Controls.Add(StartBtn);
            groupBox3.Controls.Add(StopBtn);
            groupBox3.Controls.Add(ReplayBtn);
            groupBox3.Controls.Add(ContinueBtn);
            groupBox3.Controls.Add(PauseBtn);
            groupBox3.Location = new Point(608, 14);
            groupBox3.Name = "groupBox3";
            groupBox3.Size = new Size(169, 124);
            groupBox3.TabIndex = 2;
            groupBox3.TabStop = false;
            groupBox3.Text = "播放设置";
            // 
            // StartBtn
            // 
            StartBtn.Location = new Point(6, 20);
            StartBtn.Name = "StartBtn";
            StartBtn.Size = new Size(75, 31);
            StartBtn.TabIndex = 6;
            StartBtn.Text = "开始";
            StartBtn.UseVisualStyleBackColor = true;
            StartBtn.Click += StartBtn_Click;
            // 
            // StopBtn
            // 
            StopBtn.Location = new Point(87, 88);
            StopBtn.Name = "StopBtn";
            StopBtn.Size = new Size(75, 31);
            StopBtn.TabIndex = 23;
            StopBtn.Text = "停止";
            StopBtn.UseVisualStyleBackColor = true;
            StopBtn.Click += StopBtn_Click;
            // 
            // ReplayBtn
            // 
            ReplayBtn.Location = new Point(87, 54);
            ReplayBtn.Name = "ReplayBtn";
            ReplayBtn.Size = new Size(75, 31);
            ReplayBtn.TabIndex = 18;
            ReplayBtn.Text = "重播";
            ReplayBtn.UseVisualStyleBackColor = true;
            ReplayBtn.Click += ReplayBtn_Click;
            // 
            // ContinueBtn
            // 
            ContinueBtn.Location = new Point(6, 88);
            ContinueBtn.Name = "ContinueBtn";
            ContinueBtn.Size = new Size(75, 31);
            ContinueBtn.TabIndex = 24;
            ContinueBtn.Text = "继续";
            ContinueBtn.UseVisualStyleBackColor = true;
            ContinueBtn.Click += ContinueBtn_Click;
            // 
            // PauseBtn
            // 
            PauseBtn.Location = new Point(6, 54);
            PauseBtn.Name = "PauseBtn";
            PauseBtn.Size = new Size(75, 31);
            PauseBtn.TabIndex = 19;
            PauseBtn.Text = "暂停";
            PauseBtn.UseVisualStyleBackColor = true;
            PauseBtn.Click += PauseBtn_Click;
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(waveList);
            groupBox2.Controls.Add(label4);
            groupBox2.Controls.Add(CodingDefinitionBtn);
            groupBox2.Controls.Add(speedBox);
            groupBox2.Controls.Add(toneBox);
            groupBox2.Controls.Add(label2);
            groupBox2.Controls.Add(label1);
            groupBox2.Location = new Point(0, 57);
            groupBox2.Name = "groupBox2";
            groupBox2.Size = new Size(595, 55);
            groupBox2.TabIndex = 22;
            groupBox2.TabStop = false;
            groupBox2.Text = "莫尔斯配置";
            // 
            // waveList
            // 
            waveList.DropDownStyle = ComboBoxStyle.DropDownList;
            waveList.FormattingEnabled = true;
            waveList.Items.AddRange(new object[] { "正弦波", "锯齿波", "方波" });
            waveList.Location = new Point(281, 16);
            waveList.Name = "waveList";
            waveList.Size = new Size(87, 25);
            waveList.TabIndex = 8;
            waveList.SelectedIndexChanged += waveList_SelectedIndexChanged;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(244, 20);
            label4.Name = "label4";
            label4.Size = new Size(35, 17);
            label4.TabIndex = 15;
            label4.Text = "波形:";
            // 
            // CodingDefinitionBtn
            // 
            CodingDefinitionBtn.Location = new Point(503, 19);
            CodingDefinitionBtn.Name = "CodingDefinitionBtn";
            CodingDefinitionBtn.Size = new Size(83, 31);
            CodingDefinitionBtn.TabIndex = 5;
            CodingDefinitionBtn.Text = "编码设置";
            CodingDefinitionBtn.UseVisualStyleBackColor = true;
            CodingDefinitionBtn.Click += CodingDefinitionBtn_Click;
            // 
            // speedBox
            // 
            speedBox.Location = new Point(87, 18);
            speedBox.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            speedBox.Name = "speedBox";
            speedBox.Size = new Size(48, 23);
            speedBox.TabIndex = 9;
            speedBox.Value = new decimal(new int[] { 20, 0, 0, 0 });
            speedBox.ValueChanged += SpeedBox_ValueChanged;
            // 
            // toneBox
            // 
            toneBox.Location = new Point(192, 18);
            toneBox.Maximum = new decimal(new int[] { 99999, 0, 0, 0 });
            toneBox.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            toneBox.Name = "toneBox";
            toneBox.Size = new Size(46, 23);
            toneBox.TabIndex = 10;
            toneBox.Value = new decimal(new int[] { 600, 0, 0, 0 });
            toneBox.ValueChanged += ToneBox_ValueChanged;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(135, 21);
            label2.Name = "label2";
            label2.Size = new Size(58, 17);
            label2.TabIndex = 17;
            label2.Text = "频率(Hz):";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(11, 21);
            label1.Name = "label1";
            label1.Size = new Size(74, 17);
            label1.TabIndex = 16;
            label1.Text = "速度(WPM):";
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(FilePathLbl);
            groupBox1.Controls.Add(label3);
            groupBox1.Controls.Add(SelectFileBtn);
            groupBox1.Location = new Point(0, 0);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(595, 55);
            groupBox1.TabIndex = 1;
            groupBox1.TabStop = false;
            groupBox1.Text = "播放源";
            // 
            // FilePathLbl
            // 
            FilePathLbl.AutoSize = false;
            FilePathLbl.AutoEllipsis = true;
            FilePathLbl.UseMnemonic = false;
            FilePathLbl.Location = new Point(170, 19);
            FilePathLbl.Name = "FilePathLbl";
            FilePathLbl.Size = new Size(415, 23);
            FilePathLbl.TabIndex = 14;
            FilePathLbl.Text = "未选择";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(88, 19);
            label3.Name = "label3";
            label3.Size = new Size(68, 17);
            label3.TabIndex = 12;
            label3.Text = "文件路径：";
            // 
            // SelectFileBtn
            // 
            SelectFileBtn.Location = new Point(9, 19);
            SelectFileBtn.Name = "SelectFileBtn";
            SelectFileBtn.Size = new Size(75, 31);
            SelectFileBtn.TabIndex = 7;
            SelectFileBtn.Text = "选择文件";
            SelectFileBtn.UseVisualStyleBackColor = true;
            SelectFileBtn.Click += SelectFileBtn_Click;
            // 
            // groupBox6
            // 
            groupBox6.Dock = DockStyle.Fill;
            groupBox6.Controls.Add(ContentTxb);
            groupBox6.Location = new Point(1, 118);
            groupBox6.Name = "groupBox6";
            groupBox6.Size = new Size(1320, 611);
            groupBox6.TabIndex = 25;
            groupBox6.TabStop = false;
            groupBox6.Text = "内容";
            // 
            // ContentTxb
            // 
            ContentTxb.Dock = DockStyle.Fill;
            ContentTxb.Font = new Font("Microsoft YaHei UI", 30F);
            ContentTxb.Location = new Point(3, 19);
            ContentTxb.Name = "ContentTxb";
            ContentTxb.ReadOnly = true;
            ContentTxb.Size = new Size(1314, 589);
            ContentTxb.TabIndex = 11;
            ContentTxb.Text = "";
            // 
            // Player
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            MinimumSize = new Size(640, 470);
            ClientSize = new Size(1320, 729);
            Controls.Add(groupBox6);
            Controls.Add(groupBox5);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "Player";
            Text = "滴答播放器";
            FormClosing += Player_FormClosing;
            Load += Player_Load;
            noiseGroupBox.ResumeLayout(false);
            noiseGroupBox.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)snrBox).EndInit();
            groupBox5.ResumeLayout(false);
            groupBox4.ResumeLayout(false);
            groupBox3.ResumeLayout(false);
            groupBox2.ResumeLayout(false);
            groupBox2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)speedBox).EndInit();
            ((System.ComponentModel.ISupportInitialize)toneBox).EndInit();
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            groupBox6.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private GroupBox noiseGroupBox;
        private CheckBox noiseCheckBox;
        private Label snrLabel;
        private NumericUpDown snrBox;
        private FlowLayoutPanel groupBox5;
        private GroupBox groupBox4;
        private Button ExportBtn;
        private GroupBox groupBox3;
        private Button StopBtn;
        private Button ReplayBtn;
        private Button ContinueBtn;
        private Button PauseBtn;
        private GroupBox groupBox2;
        private Button CodingDefinitionBtn;
        private NumericUpDown speedBox;
        private NumericUpDown toneBox;
        private Label label2;
        private Label label1;
        private GroupBox groupBox1;
        private Label FilePathLbl;
        private Label label3;
        private Button SelectFileBtn;
        private GroupBox groupBox6;
        private RichTextBox ContentTxb;
        private Button StartBtn;
        private Label label4;
        private ComboBox waveList;
    }
}
