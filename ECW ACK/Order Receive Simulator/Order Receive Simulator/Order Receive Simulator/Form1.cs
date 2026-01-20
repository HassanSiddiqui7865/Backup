using System.Net;
using System.Text;

namespace Order_Receive_Simulator
{
    public partial class Form1 : Form
    {
        private HttpListener? _httpListener;
        private Thread? _listenerThread;
        private bool _isListening = false;
        private CancellationTokenSource? _cancellationTokenSource;
        private int _port = 8080;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            _writeLog("Order Receive Simulator Started - Ready to receive orders from Bridge");
            UpdateStatus("Stopped", Color.Red);
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            if (_isListening)
            {
                _writeLog("HTTP listener is already running");
                return;
            }

            if (!int.TryParse(txtPort.Text.Trim(), out _port) || _port < 1 || _port > 65535)
            {
                MessageBox.Show("Invalid port number. Please enter a port between 1 and 65535.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Disable controls during start
            txtPort.Enabled = false;
            btnStart.Enabled = false;
            btnStop.Enabled = true;

            _cancellationTokenSource = new CancellationTokenSource();
            _listenerThread = new Thread(() => StartHttpListener(_port, _cancellationTokenSource.Token));
            _listenerThread.IsBackground = true;
            _listenerThread.Start();
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            StopHttpListener();
        }

        private void StopHttpListener()
        {
            if (!_isListening)
                return;

            _writeLog("Stopping HTTP Listener...");
            _isListening = false;
            _cancellationTokenSource?.Cancel();

            try
            {
                _httpListener?.Stop();
                _httpListener?.Close();
            }
            catch (Exception ex)
            {
                _writeLog($"Error stopping HTTP listener: {ex.Message}");
            }

            // Re-enable controls
            txtPort.Enabled = true;
            btnStart.Enabled = true;
            btnStop.Enabled = false;

            UpdateStatus("Stopped", Color.Red);
            UpdateUrlLabel();
            _writeLog("HTTP Listener Stopped");
        }

        private async void StartHttpListener(int port, CancellationToken cancellationToken)
        {
            try
            {
                string url = $"http://localhost:{port}/orders/";
                _httpListener = new HttpListener();
                _httpListener.Prefixes.Add(url);
                _httpListener.Start();
                _isListening = true;

                _writeLog($"HTTP Listener Started on {url}");
                _writeLog("Waiting for orders from Bridge ReceivedOrdersService...");
                UpdateStatus($"Listening on port {port}", Color.Green);
                UpdateUrlLabel(url);

                while (!cancellationToken.IsCancellationRequested && _isListening)
                {
                    try
                    {
                        var context = await _httpListener.GetContextAsync();
                        
                        if (cancellationToken.IsCancellationRequested)
                        {
                            context.Response.StatusCode = 503;
                            context.Response.Close();
                            break;
                        }

                        // Handle request in background thread (fire-and-forget)
                        _ = Task.Run(() => HandleRequest(context, cancellationToken), cancellationToken);
                    }
                    catch (HttpListenerException ex) when (ex.ErrorCode == 995) // Operation aborted
                    {
                        // Listener was stopped
                        break;
                    }
                    catch (ObjectDisposedException)
                    {
                        // Listener was stopped
                        break;
                    }
                    catch (Exception ex)
                    {
                        if (!cancellationToken.IsCancellationRequested && _isListening)
                        {
                            // Fire-and-forget error - log but don't stop
                            _writeLog($"Error accepting HTTP request: {ex.Message}");
                            Thread.Sleep(1000);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _writeLog("HTTP Listener Error: " + ex.Message);
                UpdateStatus("Error: " + ex.Message, Color.Red);

                // Re-enable controls on error
                if (InvokeRequired)
                {
                    Invoke(new Action(() =>
                    {
                        txtPort.Enabled = true;
                        btnStart.Enabled = true;
                        btnStop.Enabled = false;
                    }));
                }
                else
                {
                    txtPort.Enabled = true;
                    btnStart.Enabled = true;
                    btnStop.Enabled = false;
                }
            }
        }

        private async Task HandleRequest(HttpListenerContext context, CancellationToken cancellationToken)
        {
            HttpListenerRequest request = context.Request;
            HttpListenerResponse response = context.Response;

            try
            {
                string clientInfo = $"{request.RemoteEndPoint}";
                _writeLog($"******************Order Received from Bridge ({DateTime.Now:MM/dd/yyyy HH:mm:ss:fff})***************");
                _writeLog($"Method: {request.HttpMethod}");
                _writeLog($"URL: {request.Url}");
                _writeLog($"Client: {clientInfo}");

                // Read request body
                string orderData = string.Empty;
                if (request.HasEntityBody)
                {
                    using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
                    {
                        orderData = await reader.ReadToEndAsync();
                    }
                }

                if (!string.IsNullOrEmpty(orderData))
                {
                    _writeLog("Order Data:");
                    _writeLog(orderData);

                    // Save received order (fire-and-forget)
                    _ = Task.Run(() => SaveReceivedOrder(orderData), cancellationToken);
                }
                else
                {
                    _writeLog("Warning: Empty order data received");
                }

                // Send success response
                string responseString = "{\"status\":\"success\",\"message\":\"Order received successfully\",\"timestamp\":\"" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\"}";
                byte[] buffer = Encoding.UTF8.GetBytes(responseString);

                response.ContentType = "application/json";
                response.ContentLength64 = buffer.Length;
                response.StatusCode = 200;

                await response.OutputStream.WriteAsync(buffer, 0, buffer.Length, cancellationToken);
                response.Close();

                _writeLog("******************Response Sent to Bridge***************");
                _writeLog($"Status: 200 OK");
                _writeLog($"Response: {responseString}");
            }
            catch (Exception ex)
            {
                // Fire-and-forget error - log but don't crash
                _writeLog($"Error handling HTTP request: {ex.Message}");
                try
                {
                    response.StatusCode = 500;
                    response.Close();
                }
                catch { }
            }
        }

        private void SaveReceivedOrder(string orderData)
        {
            try
            {
                string targetPath = $@"C:\TCP\{DateTime.Now.Year}\{DateTime.Now.Month}\{DateTime.Now.Day}\Orders-log\";
                Directory.CreateDirectory(targetPath);
                string fileName = $"Order_{DateTime.Now:yyyyMMddHHmmssfff}.txt";
                File.WriteAllText(Path.Combine(targetPath, fileName), orderData);
                _writeLog($"Order saved to: {Path.Combine(targetPath, fileName)}");
            }
            catch (Exception ex)
            {
                _writeLog($"Error saving order file: {ex.Message}");
            }
        }

        private void UpdateStatus(string status, Color color)
        {
            if (lblStatus.InvokeRequired)
            {
                lblStatus.Invoke(new Action(() =>
                {
                    lblStatus.Text = "Status: " + status;
                    lblStatus.ForeColor = color;
                }));
            }
            else
            {
                lblStatus.Text = "Status: " + status;
                lblStatus.ForeColor = color;
            }
        }

        private void UpdateUrlLabel(string? url = null)
        {
            if (lblUrl.InvokeRequired)
            {
                lblUrl.Invoke(new Action(() =>
                {
                    if (url != null)
                        lblUrl.Text = $"URL: {url}";
                    else
                        lblUrl.Text = $"URL: http://localhost:{txtPort.Text}/orders/";
                }));
            }
            else
            {
                if (url != null)
                    lblUrl.Text = $"URL: {url}";
                else
                    lblUrl.Text = $"URL: http://localhost:{txtPort.Text}/orders/";
            }
        }

        public void _writeLog(string data)
        {
            try
            {
                string logPath = $@"C:\TCP\OrderReceiveLog\{DateTime.Now.Year}\{DateTime.Now.Month}\{DateTime.Now.Day}\";
                Directory.CreateDirectory(logPath);

                string logFile = Path.Combine(logPath, "log.txt");
                File.AppendAllText(logFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " - " + data + Environment.NewLine);

                // Update UI log textbox
                if (txtLogs.InvokeRequired)
                {
                    txtLogs.Invoke(new Action(() =>
                    {
                        txtLogs.AppendText(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " - " + data + Environment.NewLine);
                        txtLogs.SelectionStart = txtLogs.Text.Length;
                        txtLogs.ScrollToCaret();
                    }));
                }
                else
                {
                    txtLogs.AppendText(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " - " + data + Environment.NewLine);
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
            StopHttpListener();
            base.OnFormClosing(e);
        }
    }
}

