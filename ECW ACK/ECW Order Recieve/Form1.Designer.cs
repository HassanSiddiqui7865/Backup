namespace ECW_Order_Recieve
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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

        private TextBox txtPort;
        private Button btnStart;
        private Button btnStop;
        private Label lblPort;
        private Label lblStatus;
        private TextBox txtLogs;
        private Label lblLogs;
        private Label lblUrl;

        private void InitializeComponent()
        {
            txtPort = new TextBox();
            btnStart = new Button();
            btnStop = new Button();
            lblPort = new Label();
            lblStatus = new Label();
            txtLogs = new TextBox();
            lblLogs = new Label();
            lblUrl = new Label();

            SuspendLayout();

            // Port Label
            lblPort.AutoSize = true;
            lblPort.Location = new Point(20, 15);
            lblPort.Name = "lblPort";
            lblPort.Size = new Size(32, 15);
            lblPort.Text = "Port:";

            // Port TextBox
            txtPort.Location = new Point(60, 12);
            txtPort.Name = "txtPort";
            txtPort.Size = new Size(80, 23);
            txtPort.Text = "8080";

            // URL Label
            lblUrl.AutoSize = true;
            lblUrl.Location = new Point(150, 15);
            lblUrl.Name = "lblUrl";
            lblUrl.Size = new Size(300, 15);
            lblUrl.Text = "URL: http://localhost:8080/orders/";

            // Start Button
            btnStart.Location = new Point(400, 11);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(75, 25);
            btnStart.Text = "Start";
            btnStart.UseVisualStyleBackColor = true;
            btnStart.Click += btnStart_Click;

            // Stop Button
            btnStop.Location = new Point(485, 11);
            btnStop.Name = "btnStop";
            btnStop.Size = new Size(75, 25);
            btnStop.Text = "Stop";
            btnStop.UseVisualStyleBackColor = true;
            btnStop.Enabled = false;
            btnStop.Click += btnStop_Click;

            // Status Label
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(20, 45);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(100, 15);
            lblStatus.Text = "Status: Stopped";
            lblStatus.ForeColor = Color.Red;

            // Logs Label
            lblLogs.AutoSize = true;
            lblLogs.Location = new Point(20, 70);
            lblLogs.Name = "lblLogs";
            lblLogs.Size = new Size(38, 15);
            lblLogs.Text = "Logs:";

            // Logs TextBox
            txtLogs.Location = new Point(20, 90);
            txtLogs.Multiline = true;
            txtLogs.ScrollBars = ScrollBars.Vertical;
            txtLogs.Name = "txtLogs";
            txtLogs.Size = new Size(540, 280);
            txtLogs.ReadOnly = true;
            txtLogs.BackColor = Color.White;

            // Form Settings
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(580, 390);
            Controls.Add(lblPort);
            Controls.Add(txtPort);
            Controls.Add(lblUrl);
            Controls.Add(btnStart);
            Controls.Add(btnStop);
            Controls.Add(lblStatus);
            Controls.Add(lblLogs);
            Controls.Add(txtLogs);
            Name = "Form1";
            Text = "ECW Order Receive - Bridge ReceivedOrdersService";
            Load += Form1_Load;

            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
    }
}
