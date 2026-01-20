using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Simulated_Ack
{
    public partial class Form1 : Form
    {
        private TcpListener? _tcpListener;
        private Thread? _listenerThread;
        private bool _isListening = false;
        private CancellationTokenSource? _cancellationTokenSource;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            _writeLog("ECW ACK Simulator Started - Ready to listen on port 11598");
            // Auto-start listener on port 11598
            StartTcpListener();
        }

        private void StartTcpListener()
        {
            if (_isListening)
            {
                _writeLog("Server is already running");
                return;
            }

            try
            {
                int port = 11598; // Bridge ECW Client port
                IPAddress localAddr = IPAddress.Parse("0.0.0.0"); // Listen on all interfaces

                // Check if port is already in use
                if (IsPortInUse(localAddr, port))
                {
                    _writeLog($"ERROR: Port {port} is already in use!");
                    _writeLog($"Please stop the application using port {port} (e.g., ECW Result Listener, Bridge, or another instance of ECW ACK Simulator)");
                    _writeLog($"Note: Bridge ResultPublishService uses port 11594, Bridge ReceivedOrdersService uses 11595, ECW ACK Simulator uses 11598");
                    _isListening = false;
                    return;
                }

                _tcpListener = new TcpListener(localAddr, port);
                _tcpListener.Start();
                _isListening = true;

                _writeLog($"ECW ACK Simulator Started - Listening on 0.0.0.0:{port}");
                _writeLog("Waiting for connections from Bridge...");

                _cancellationTokenSource = new CancellationTokenSource();
                _listenerThread = new Thread(() => AcceptConnections(_cancellationTokenSource.Token));
                _listenerThread.IsBackground = true;
                _listenerThread.Start();
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                _writeLog($"ERROR: Port 11598 is already in use!");
                _writeLog($"Please stop the application using port 11598 (e.g., ECW Result Listener, Bridge, or another instance of ECW ACK Simulator)");
                _writeLog($"Note: Bridge ResultPublishService uses port 11594, Bridge ReceivedOrdersService uses 11595, ECW ACK Simulator uses 11598");
                _isListening = false;
            }
            catch (Exception ex)
            {
                _writeLog($"Server Error: {ex.Message}");
                _isListening = false;
            }
        }

        private bool IsPortInUse(IPAddress ipAddress, int port)
        {
            try
            {
                using (var testListener = new TcpListener(ipAddress, port))
                {
                    testListener.Start();
                    testListener.Stop();
                    return false; // Port is available
                }
            }
            catch (SocketException)
            {
                return true; // Port is in use
            }
        }

        private void AcceptConnections(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _isListening && _tcpListener != null)
            {
                try
                {
                    TcpClient client = _tcpListener.AcceptTcpClient();
                    string clientEndPoint = client.Client.RemoteEndPoint?.ToString() ?? "Unknown";
                    _writeLog($"Bridge connected from {clientEndPoint} at {DateTime.Now:MM/dd/yyyy HH:mm:ss:fff}");

                    // Handle each client in background (fire-and-forget)
                    _ = Task.Run(async () => await HandleClient(client, clientEndPoint, cancellationToken), cancellationToken);
                }
                catch (ObjectDisposedException)
                {
                    // Listener was stopped
                    break;
                }
                catch (SocketException ex) when (ex.SocketErrorCode == SocketError.Interrupted)
                {
                    // Listener was stopped
                    break;
                }
                catch (Exception ex)
                {
                    // Fire-and-forget error handling - log but don't stop
                    _writeLog($"Error accepting connection: {ex.Message}");
                    Thread.Sleep(1000); // Brief delay before retry
                }
            }
        }

        private async Task HandleClient(TcpClient client, string clientEndPoint, CancellationToken cancellationToken)
        {
            try
            {
                using (client)
                using (var stream = client.GetStream())
                {
                    if (!stream.CanRead)
                    {
                        _writeLog($"Stream from {clientEndPoint} is not readable");
                        return;
                    }

                    // Read complete message asynchronously
                    string data = await ReadCompleteMessageAsync(stream, cancellationToken);

                    if (string.IsNullOrEmpty(data))
                    {
                        _writeLog($"No data received from {clientEndPoint}");
                        return;
                    }

                    _writeLog($"******************Data Received from Bridge ({DateTime.Now:MM/dd/yyyy HH:mm:ss:fff})***************");
                    _writeLog(data);

                    // Save to file (fire-and-forget)
                    _ = Task.Run(() => SaveReceivedData(data), cancellationToken);

                    // Send ACK back to Bridge immediately
                    SendAck(data, stream, clientEndPoint);
                }
            }
            catch (Exception ex)
            {
                // Fire-and-forget error - log but don't crash
                _writeLog($"Error handling client {clientEndPoint}: {ex.Message}");
            }
        }

        private async Task<string> ReadCompleteMessageAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            var data = new StringBuilder();
            var buffer = new byte[4096];
            int consecutiveEmptyReads = 0;
            const int maxEmptyReads = 10;
            const int readTimeoutMs = 200;

            try
            {
                // Set read timeout
                stream.ReadTimeout = 5000; // 5 second timeout
                
                // Wait a bit for data to arrive
                await Task.Delay(100, cancellationToken);
                
                // Try to read data - don't rely on DataAvailable, just try reading
                while (!cancellationToken.IsCancellationRequested && consecutiveEmptyReads < maxEmptyReads)
                {
                    try
                    {
                        // Try reading directly - async read will wait for data or timeout
                        int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                        
                        if (bytesRead > 0)
                        {
                            data.Append(Encoding.ASCII.GetString(buffer, 0, bytesRead));
                            consecutiveEmptyReads = 0;
                            
                            // Check if more data is immediately available
                            if (stream.DataAvailable)
                            {
                                continue; // Read more immediately
                            }
                            
                            // Small delay to allow more data to arrive
                            await Task.Delay(readTimeoutMs, cancellationToken);
                            
                            // Check again after delay
                            if (stream.DataAvailable)
                            {
                                consecutiveEmptyReads = 0;
                                continue;
                            }
                            else
                            {
                                // No more data available, we likely have the complete message
                                break;
                            }
                        }
                        else
                        {
                            // Zero bytes read - connection might be closed
                            if (data.Length > 0)
                            {
                                break; // We have data, return it
                            }
                            consecutiveEmptyReads++;
                        }
                    }
                    catch (System.IO.IOException ioEx)
                    {
                        // Read timeout or connection closed
                        if (data.Length > 0)
                        {
                            break; // We have some data, return it
                        }
                        
                        // If we haven't read anything yet, wait a bit and try again
                        consecutiveEmptyReads++;
                        if (consecutiveEmptyReads < maxEmptyReads)
                        {
                            await Task.Delay(readTimeoutMs, cancellationToken);
                        }
                        else
                        {
                            // Max retries reached, break
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _writeLog($"Error reading message: {ex.Message}");
            }

            return data.ToString();
        }

        private void SaveReceivedData(string data)
        {
            try
            {
                string targetPath = $@"C:\TCP\{DateTime.Now.Year}\{DateTime.Now.Month}\{DateTime.Now.Day}\Res-log\";
                Directory.CreateDirectory(targetPath);
                string fileName = $"ECW_Received_{DateTime.Now:yyyyMMddHHmmssfff}.HL7";
                File.WriteAllText(Path.Combine(targetPath, fileName), data);
            }
            catch (Exception ex)
            {
                _writeLog($"Error saving file: {ex.Message}");
            }
        }

        private void SendAck(string data, NetworkStream stream, string clientEndPoint)
        {
            try
            {
                if (!stream.CanWrite)
                {
                    _writeLog($"Stream to {clientEndPoint} is not writable");
                    return;
                }

                string[] strres = data.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                string messageControlId = "";

                foreach (var seg in strres)
                {
                    if (seg.StartsWith("MSH|"))
                    {
                        string[] fields = seg.Split('|');
                        if (fields.Length > 9)
                            messageControlId = fields[9].Trim();
                        break;
                    }
                }

                if (string.IsNullOrEmpty(messageControlId))
                {
                    messageControlId = DateTime.Now.ToString("yyyyMMddHHmmss");
                }

                // Generate ECW ACK message
                string dummyMSH = $"MSH|^~\\&|COVE|COVE|ECW|305056|{DateTime.Now:yyyyMMddHHmm}||ACK|{messageControlId}|T|2.3|LABHUBACK";
                string dummyMSA = $"MSA|AA|{messageControlId}|";

                // Add proper message terminators
                string simulatedAck = dummyMSH + "\r" + dummyMSA + "\r";

                byte[] ackBytes = Encoding.ASCII.GetBytes(simulatedAck);
                stream.Write(ackBytes, 0, ackBytes.Length);
                stream.Flush();

                _writeLog($"******************ECW ACK Sent to Bridge ({clientEndPoint})***************");
                _writeLog(simulatedAck);
            }
            catch (Exception ex)
            {
                // Fire-and-forget error - log but don't crash
                _writeLog($"Error sending ACK to {clientEndPoint}: {ex.Message}");
            }
        }
        public void _writeLog(string data)
        {
            try
            {
                string logPath = $@"C:\TCP\ECWAckLog\{DateTime.Now.Year}\{DateTime.Now.Month}\{DateTime.Now.Day}\";
                Directory.CreateDirectory(logPath);

                string logFile = Path.Combine(logPath, "log.txt");
                string logEntry = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " - " + data;
                File.AppendAllText(logFile, logEntry + Environment.NewLine);

                // Update UI log textbox
                if (txtLogs.InvokeRequired)
                {
                    txtLogs.Invoke(new Action(() => {
                        txtLogs.AppendText(logEntry + Environment.NewLine);
                        txtLogs.SelectionStart = txtLogs.Text.Length;
                        txtLogs.ScrollToCaret();
                    }));
                }
                else
                {
                    txtLogs.AppendText(logEntry + Environment.NewLine);
                    txtLogs.SelectionStart = txtLogs.Text.Length;
                    txtLogs.ScrollToCaret();
                }
            }
            catch
            {
                // Fire-and-forget - avoid crashing if log writing fails
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _isListening = false;
            _cancellationTokenSource?.Cancel();
            try
            {
                _tcpListener?.Stop();
            }
            catch { }
            base.OnFormClosing(e);
        }
    }
}
