namespace Simulated_Ack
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
        /// 
        private TextBox txtLogs;
        private Label lblLogs;

        private void InitializeComponent()
        {
            txtLogs = new TextBox();
            lblLogs = new Label();

            txtLogs.Multiline = true;
            txtLogs.ReadOnly = true;
            txtLogs.ScrollBars = ScrollBars.Vertical;

            SuspendLayout();

            // Logs Label
            lblLogs.AutoSize = true;
            lblLogs.Location = new Point(20, 15);
            lblLogs.Name = "lblLogs";
            lblLogs.Size = new Size(38, 15);
            lblLogs.Text = "Logs:";

            // Logs TextBox
            txtLogs.Location = new Point(20, 35);
            txtLogs.Multiline = true;
            txtLogs.ScrollBars = ScrollBars.Vertical;
            txtLogs.Name = "txtLogs";
            txtLogs.Size = new Size(560, 300);
            txtLogs.ReadOnly = true;
            txtLogs.BackColor = Color.White;

            // Form Settings
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(600, 360);
            Controls.Add(lblLogs);
            Controls.Add(txtLogs);
            Name = "Form1";
            Text = "ECW ACK Simulator - Bridge ECW Client (Port 11598)";
            Load += Form1_Load;

            ResumeLayout(false);
            PerformLayout();
        }


        #endregion
    }
}
