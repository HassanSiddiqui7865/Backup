namespace ECW_Result_Publish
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

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private TextBox txtIP;
        private TextBox txtPort;
        private TextBox txtMessage;
        private Button btnSend;
        private TextBox txtLogs;
        private Label lblIP;
        private Label lblPort;
        private Label lblMessage;
        private Label lblLogs;
        
        private void InitializeComponent()
        {
            txtIP = new TextBox();
            txtPort = new TextBox();
            txtMessage = new TextBox();
            btnSend = new Button();
            txtLogs = new TextBox();
            lblIP = new Label();
            lblPort = new Label();
            lblMessage = new Label();
            lblLogs = new Label();

            SuspendLayout();

            // IP Label
            lblIP.AutoSize = true;
            lblIP.Location = new Point(20, 20);
            lblIP.Name = "lblIP";
            lblIP.Size = new Size(60, 15);
            lblIP.Text = "Bridge IP:";

            // IP TextBox
            txtIP.Location = new Point(100, 17);
            txtIP.Name = "txtIP";
            txtIP.Size = new Size(150, 23);
            txtIP.Text = "127.0.0.1"; // default

            // Port Label
            lblPort.AutoSize = true;
            lblPort.Location = new Point(270, 20);
            lblPort.Name = "lblPort";
            lblPort.Size = new Size(32, 15);
            lblPort.Text = "Port:";

            // Port TextBox
            txtPort.Location = new Point(310, 17);
            txtPort.Name = "txtPort";
            txtPort.Size = new Size(80, 23);
            txtPort.Text = "11594"; // Bridge ResultPublishService port

            // Message Label
            lblMessage.AutoSize = true;
            lblMessage.Location = new Point(20, 60);
            lblMessage.Name = "lblMessage";
            lblMessage.Size = new Size(100, 15);
            lblMessage.Text = "HL7 Result Message:";

            // Message TextBox
            txtMessage.Location = new Point(20, 80);
            txtMessage.Multiline = true;
            txtMessage.ScrollBars = ScrollBars.Vertical;
            txtMessage.Name = "txtMessage";
            txtMessage.Size = new Size(550, 120);

            // Send Button
            btnSend.Location = new Point(470, 210);
            btnSend.Name = "btnSend";
            btnSend.Size = new Size(100, 30);
            btnSend.Text = "Send Result";
            btnSend.UseVisualStyleBackColor = true;
            btnSend.Click += btnSend_Click;

            // Logs Label
            lblLogs.AutoSize = true;
            lblLogs.Location = new Point(20, 250);
            lblLogs.Name = "lblLogs";
            lblLogs.Size = new Size(38, 15);
            lblLogs.Text = "Logs:";

            // Logs TextBox
            txtLogs.Location = new Point(20, 270);
            txtLogs.Multiline = true;
            txtLogs.ScrollBars = ScrollBars.Vertical;
            txtLogs.Name = "txtLogs";
            txtLogs.Size = new Size(550, 150);
            txtLogs.ReadOnly = true;
            txtLogs.BackColor = Color.White;

            // Form Settings
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.Snow;
            ClientSize = new Size(600, 450);
            Controls.Add(lblIP);
            Controls.Add(txtIP);
            Controls.Add(lblPort);
            Controls.Add(txtPort);
            Controls.Add(lblMessage);
            Controls.Add(txtMessage);
            Controls.Add(btnSend);
            Controls.Add(lblLogs);
            Controls.Add(txtLogs);
            Name = "Form1";
            Text = "ECW Result Publish - Send Results to Bridge";
            Load += Form1_Load;

            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
    }
}
