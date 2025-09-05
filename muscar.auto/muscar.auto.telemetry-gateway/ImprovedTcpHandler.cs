using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Muscar.Auto.Shared;

namespace TelemetryGateway
{
    /// <summary>
    /// Improved TCP client handler with better performance and reliability
    /// </summary>
    public class ImprovedTcpClientHandler
    {
        private readonly ArrayPool<byte> _bufferPool = ArrayPool<byte>.Shared;
        private readonly ConcurrentDictionary<string, ClientMetrics> _clientMetrics = new();
        private readonly SemaphoreSlim _processingSemaphore;
        private readonly int _maxConcurrentProcessing;

        public ImprovedTcpClientHandler(int maxConcurrentProcessing = 10)
        {
            _maxConcurrentProcessing = maxConcurrentProcessing;
            _processingSemaphore = new SemaphoreSlim(maxConcurrentProcessing, maxConcurrentProcessing);
        }

        public async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken = default)
        {
            var clientId = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
            var metrics = _clientMetrics.GetOrAdd(clientId, _ => new ClientMetrics());
            
            try
            {
                using (client)
                using (var stream = client.GetStream())
                {
                    // Set timeouts
                    client.ReceiveTimeout = 30000; // 30 seconds
                    client.SendTimeout = 10000;    // 10 seconds

                    var messageBuffer = new MessageBuffer();
                    
                    while (!cancellationToken.IsCancellationRequested)
                    {
                        // Rent buffer from pool
                        var buffer = _bufferPool.Rent(4096);
                        try
                        {
                            var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                            if (bytesRead == 0)
                            {
                                // Client disconnected gracefully
                                break;
                            }

                            metrics.BytesReceived += bytesRead;
                            metrics.MessagesReceived++;

                            // Process received data
                            await ProcessReceivedData(buffer, bytesRead, messageBuffer, clientId, cancellationToken);
                        }
                        finally
                        {
                            // Return buffer to pool
                            _bufferPool.Return(buffer);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation is requested
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
            {
                Console.WriteLine($"⚠️  Client {clientId} timed out");
                metrics.Timeouts++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error handling client {clientId}: {ex.Message}");
                metrics.Errors++;
            }
            finally
            {
                _clientMetrics.TryRemove(clientId, out _);
                Console.WriteLine($"📊 Client {clientId} disconnected. Stats: {metrics}");
            }
        }

        private async Task ProcessReceivedData(byte[] buffer, int bytesRead, MessageBuffer messageBuffer, 
            string clientId, CancellationToken cancellationToken)
        {
            // Add data to message buffer
            messageBuffer.Append(buffer, bytesRead);

            // Process complete messages
            while (messageBuffer.TryGetNextMessage(out var message))
            {
                // Use semaphore to limit concurrent processing
                await _processingSemaphore.WaitAsync(cancellationToken);
                
                // Process message asynchronously without blocking the client
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await ProcessMessageAsync(message, clientId, cancellationToken);
                    }
                    finally
                    {
                        _processingSemaphore.Release();
                    }
                }, cancellationToken);
            }
        }

        private async Task ProcessMessageAsync(string message, string clientId, CancellationToken cancellationToken)
        {
            try
            {
                // Try to parse as JSON first
                var telemetry = TelemetryData.FromJson(message);
                if (telemetry != null)
                {
                    Console.WriteLine($"📊 [{clientId}] JSON: {telemetry}");
                }
                else
                {
                    // Fallback to legacy format
                    telemetry = TelemetryData.FromLegacyFormat(message);
                    if (telemetry != null)
                    {
                        Console.WriteLine($"📊 [{clientId}] Legacy: {telemetry}");
                    }
                    else
                    {
                        Console.WriteLine($"📊 [{clientId}] Raw: {message}");
                    }
                }

                // TODO: Send to actual pipeline (message queue, database, etc.)
                await Task.Delay(10, cancellationToken); // Simulate processing
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error processing message from {clientId}: {ex.Message}");
            }
        }

        public void PrintStatistics()
        {
            Console.WriteLine("\n📊 === Client Statistics ===");
            foreach (var kvp in _clientMetrics)
            {
                Console.WriteLine($"Client {kvp.Key}: {kvp.Value}");
            }
            Console.WriteLine($"Active connections: {_clientMetrics.Count}");
            Console.WriteLine($"Available processing slots: {_processingSemaphore.CurrentCount}/{_maxConcurrentProcessing}");
        }
    }

    /// <summary>
    /// Buffer for handling message boundaries
    /// </summary>
    public class MessageBuffer
    {
        private readonly StringBuilder _buffer = new StringBuilder();
        private const string MessageDelimiter = "\n"; // Assuming newline-delimited messages

        public void Append(byte[] data, int length)
        {
            var text = Encoding.UTF8.GetString(data, 0, length);
            _buffer.Append(text);
        }

        public bool TryGetNextMessage(out string message)
        {
            message = string.Empty;
            
            var bufferText = _buffer.ToString();
            var delimiterIndex = bufferText.IndexOf(MessageDelimiter);
            
            if (delimiterIndex >= 0)
            {
                message = bufferText.Substring(0, delimiterIndex);
                _buffer.Remove(0, delimiterIndex + MessageDelimiter.Length);
                return true;
            }
            
            return false;
        }
    }

    /// <summary>
    /// Metrics for tracking client performance
    /// </summary>
    public class ClientMetrics
    {
        public long BytesReceived { get; set; }
        public long MessagesReceived { get; set; }
        public int Errors { get; set; }
        public int Timeouts { get; set; }
        public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;

        public override string ToString()
        {
            var duration = DateTime.UtcNow - ConnectedAt;
            return $"Bytes: {BytesReceived:N0}, Messages: {MessagesReceived:N0}, " +
                   $"Errors: {Errors}, Timeouts: {Timeouts}, Duration: {duration:mm\\:ss}";
        }
    }
}
