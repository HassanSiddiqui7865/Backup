using System.Net.Sockets;
using System.Text;

namespace Test_Sender
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Default HL7 Order message for Bridge ReceivedOrdersService (port 11595)
            txtMessage.Text = "MSH|^~\\&|SendingApp|SendingFac|ReceivingApp|ReceivingFac|202507131245||ORM^O01|123456|P|2.3\r" +
                            "PID|1||123456^^^Hospital^MR||Doe^John||19800101|M\r" +
                            "ORC|NW|12345|||^^^202507131245|||^OrderingProvider^Name\r" +
                            "OBR|1|12345|LAB123|CBC^Complete Blood Count|||202507131245\r";
            txtPort.Text = "11595"; // Default to ReceivedOrdersService port
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            string ip = txtIP.Text.Trim();
            if (!int.TryParse(txtPort.Text.Trim(), out int port))
            {
                Log("Invalid port.");
                return;
            }

            string message = txtMessage.Text;
            if (string.IsNullOrWhiteSpace(message))
            {
                Log("Message is empty.");
                return;
            }

            try
            {
                using (TcpClient client = new TcpClient(ip, port))
                using (NetworkStream stream = client.GetStream())
                {
                    // Send raw UTF-8 data to Bridge ReceivedOrdersService (port 11595)
                    // Bridge will receive, log it, and forward to API
                    byte[] data = Encoding.UTF8.GetBytes(message);
                    
                    stream.Write(data, 0, data.Length);
                    stream.Flush();
                    Log($"Order sent to Bridge ReceivedOrdersService ({ip}:{port})");
                    Log("Bridge will receive, log it, and forward to API");
                }
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
            }
        }

        private void Log(string msg)
        {
            if (txtLogs.InvokeRequired)
            {
                txtLogs.Invoke(new Action(() =>
                {
                    txtLogs.AppendText($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} - {msg}\r\n");
                    txtLogs.SelectionStart = txtLogs.Text.Length;
                    txtLogs.ScrollToCaret();
                }));
            }
            else
            {
                txtLogs.AppendText($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} - {msg}\r\n");
                txtLogs.SelectionStart = txtLogs.Text.Length;
                txtLogs.ScrollToCaret();
            }
        }
    }
}
