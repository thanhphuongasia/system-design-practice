using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Muscar.Auto.Shared
{
    /// <summary>
    /// Resilient TCP client with automatic reconnection and retry logic
    /// </summary>
    public class ResilientTcpClient : ITcpClient
    {
        private TcpClient? _tcpClient;
        private NetworkStream? _stream;
        private readonly object _lockObject = new object();
        private bool _disposed = false;
        private string _host = string.Empty;
        private int _port;
        private int _maxRetries = 5;
        private int _retryDelayMs = 2000;

        public bool IsConnected 
        { 
            get 
            { 
                lock (_lockObject)
                {
                    return _tcpClient?.Connected == true && _stream != null;
                }
            } 
        }

        public event EventHandler<ConnectionLostEventArgs>? ConnectionLost;
        public event EventHandler<ConnectionRestoredEventArgs>? ConnectionRestored;

        public async Task<bool> ConnectAsync(string host, int port, int maxRetries = 5, int retryDelayMs = 2000)
        {
            _host = host;
            _port = port;
            _maxRetries = maxRetries;
            _retryDelayMs = retryDelayMs;

            return await ConnectWithRetryAsync();
        }

        private async Task<bool> ConnectWithRetryAsync()
        {
            int attempts = 0;
            
            while (attempts < _maxRetries && !_disposed)
            {
                try
                {
                    attempts++;
                    Console.WriteLine($"Attempting to connect to {_host}:{_port} (attempt {attempts}/{_maxRetries})...");
                    
                    lock (_lockObject)
                    {
                        _tcpClient?.Close();
                        _tcpClient = new TcpClient();
                    }
                    
                    await _tcpClient.ConnectAsync(_host, _port);
                    _stream = _tcpClient.GetStream();
                    
                    Console.WriteLine($"Successfully connected to {_host}:{_port}");
                    ConnectionRestored?.Invoke(this, new ConnectionRestoredEventArgs 
                    { 
                        RetryAttempts = attempts,
                        Timestamp = DateTime.UtcNow 
                    });
                    
                    return true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Connection attempt {attempts} failed: {ex.Message}");
                    
                    if (attempts >= _maxRetries)
                    {
                        Console.WriteLine($"Failed to connect after {_maxRetries} attempts. Will retry in background...");
                        ConnectionLost?.Invoke(this, new ConnectionLostEventArgs 
                        { 
                            Reason = $"Failed after {_maxRetries} attempts: {ex.Message}",
                            Timestamp = DateTime.UtcNow 
                        });
                        return false;
                    }
                    
                    await Task.Delay(_retryDelayMs);
                }
            }
            
            return false;
        }

        public async Task<bool> SendAsync(string data)
        {
            if (_disposed)
                return false;

            // Try to send data
            if (IsConnected)
            {
                try
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(data);
                    await _stream!.WriteAsync(bytes, 0, bytes.Length);
                    return true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to send data: {ex.Message}");
                    ConnectionLost?.Invoke(this, new ConnectionLostEventArgs 
                    { 
                        Reason = $"Send failed: {ex.Message}",
                        Timestamp = DateTime.UtcNow 
                    });
                }
            }

            // If not connected or send failed, try to reconnect
            Console.WriteLine("Connection lost, attempting to reconnect...");
            bool reconnected = await ConnectWithRetryAsync();
            
            if (reconnected)
            {
                // Retry sending the data
                try
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(data);
                    await _stream!.WriteAsync(bytes, 0, bytes.Length);
                    return true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to send data after reconnection: {ex.Message}");
                }
            }

            return false;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            
            lock (_lockObject)
            {
                _stream?.Close();
                _tcpClient?.Close();
                _stream?.Dispose();
                _tcpClient?.Dispose();
            }
        }
    }
}
