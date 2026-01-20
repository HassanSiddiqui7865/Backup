using System.Net.Sockets;
using System.Text;

namespace ECW_Result_Publish
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Default HL7 Result message for Bridge ResultPublishService (port 11594)
            txtMessage.Text = "MSH|^~\\&|SendingApp|SendingFac|ReceivingApp|ReceivingFac|202507131245||ORU^R01|123456|P|2.3\r" +
                            "PID|1||123456^^^Hospital^MR||Doe^John||19800101|M\r" +
                            "OBR|1|12345|LAB123|CBC^Complete Blood Count|||202507131245\r" +
                            "OBX|1|NM|WBC^White Blood Count|1|7.5|K/uL|4.0-11.0|N|||F\r" +
                            "OBX|2|NM|RBC^Red Blood Count|1|4.5|M/uL|4.0-6.0|N|||F\r";
            txtPort.Text = "11594"; // Default to Bridge ResultPublishService port
            txtIP.Text = "127.0.0.1"; // Default to localhost
        }

        private async void btnSend_Click(object sender, EventArgs e)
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
                Log($"Connecting to Bridge ResultPublishService at {ip}:{port}...");
                
                using (TcpClient client = new TcpClient(ip, port))
                using (NetworkStream stream = client.GetStream())
                {
                    // Bridge ResultPublishService expects MLLP framing
                    string framedMsg = "\x0B" + message + "\x1C\r";
                    byte[] data = Encoding.ASCII.GetBytes(framedMsg);
                    
                    Log($"Sending HL7 Result message with MLLP framing ({data.Length} bytes)...");
                    Log("Message:");
                    Log(message);
                    
                    await stream.WriteAsync(data, 0, data.Length);
                    await stream.FlushAsync();
                    Log("Message sent successfully. Waiting for ACK from Bridge...");

                    // Bridge will forward ECW ACK back to us
                    try
                    {
                        stream.ReadTimeout = 10000; // 10 second timeout
                        byte[] ackBuffer = new byte[4096];
                        int bytesRead = await stream.ReadAsync(ackBuffer, 0, ackBuffer.Length);
                        
                        if (bytesRead > 0)
                        {
                            string ack = Encoding.ASCII.GetString(ackBuffer, 0, bytesRead);
                            Log("******************ACK Received from Bridge******************");
                            Log("ACK Message:");
                            Log(ack);
                            Log("Flow: ECW Result Publish → Bridge → ECW Simulated Ack → Bridge → ECW Result Publish");
                        }
                        else
                        {
                            Log("No ACK received (empty response).");
                        }
                    }
                    catch (Exception ackEx)
                    {
                        Log($"Error receiving ACK or timeout: {ackEx.Message}");
                        Log("Note: Bridge may still be processing the message.");
                    }
                }
            }
            catch (SocketException sockEx)
            {
                Log($"Connection Error: {sockEx.Message}");
                Log("Make sure Bridge ResultPublishService is running on port " + port);
            }
            catch (Exception ex)
            {
                Log($"Error: {ex.Message}");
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
