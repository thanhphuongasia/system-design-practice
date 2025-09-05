using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Muscar.Auto.Shared;

namespace TelemetryGateway
{
    public class TcpServer
    {
        private int port;
        private readonly bool _useImprovedHandler;
        private readonly ImprovedTcpClientHandler? _improvedHandler;
        
        public TcpServer(int port, bool useImprovedHandler = false)
        {
            this.port = port;
            _useImprovedHandler = useImprovedHandler;
            
            if (_useImprovedHandler)
            {
                _improvedHandler = new ImprovedTcpClientHandler(maxConcurrentProcessing: 10);
                Console.WriteLine("🚀 Using IMPROVED TCP Handler (High Performance Mode)");
            }
            else
            {
                Console.WriteLine("📝 Using ORIGINAL TCP Handler (Compatibility Mode)");
            }
        }
        
        public async Task StartAsync()
        {
            TcpListener server = null;
            try
            {
                // Check if port is available
                if (!IsPortAvailable(port))
                {
                    Console.WriteLine($"⚠️  Port {port} is already in use. Trying to find alternative port...");
                    int alternativePort = FindAvailablePort(port);
                    if (alternativePort != port)
                    {
                        Console.WriteLine($"🔄 Using alternative port: {alternativePort}");
                        port = alternativePort;
                    }
                }

                server = new TcpListener(IPAddress.Any, port);
                server.Start();

                Console.WriteLine($"✅ Telemetry Gateway started on port {port}...");

                while (true)
                {
                    TcpClient client = await server.AcceptTcpClientAsync();
                    
                    if (_useImprovedHandler && _improvedHandler != null)
                    {
                        // Use improved handler
                        _ = _improvedHandler.HandleClientAsync(client);
                    }
                    else
                    {
                        // Use original handler
                        _ = HandleClientAsync(client);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception: {ex}");
            }
            finally
            {
                server?.Stop();
            }
        }

        // ========================================
        // ORIGINAL IMPLEMENTATION (for benchmarking)
        // ========================================
        private async Task HandleClientAsync(TcpClient client)
        {
            try
            {
                using (var stream = client.GetStream())
                {
                    byte[] buffer = new byte[4096];  // ❌ Memory leak risk
                    int bytesRead;
                    while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    {
                        string telemetryData = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        
                        // ❌ Blocking pipeline processing
                        await PushToPipeline(telemetryData);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception: {ex}");
            }
            finally
            {
                client.Close();
            }
        }

        private Task PushToPipeline(string telemetryData)
        {
            try
            {
                // Try to parse as JSON first
                var telemetry = TelemetryData.FromJson(telemetryData);
                if (telemetry != null)
                {
                    Console.WriteLine($"📊 Telemetry Gateway received JSON: {telemetry}");
                }
                else
                {
                    // Fallback to legacy format
                    telemetry = TelemetryData.FromLegacyFormat(telemetryData);
                    if (telemetry != null)
                    {
                        Console.WriteLine($"📊 Telemetry Gateway received (legacy): {telemetry}");
                    }
                    else
                    {
                        Console.WriteLine($"📊 Telemetry Gateway received (raw): {telemetryData}");
                    }
                }

                // TODO: Implement logic to push telemetry data to the pipeline
                // This could involve adding data to a message queue (Azure Service Bus, RabbitMQ, etc.)
                // or directly calling an API endpoint
                
                // Simulate processing delay
                Task.Delay(10).Wait();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error processing telemetry data: {ex.Message}");
            }
            
            return Task.CompletedTask;
        }

        /// <summary>
        /// Check if a port is available for use
        /// </summary>
        private bool IsPortAvailable(int port)
        {
            try
            {
                var listener = new TcpListener(IPAddress.Any, port);
                listener.Start();
                listener.Stop();
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Find an available port starting from the preferred port
        /// </summary>
        private int FindAvailablePort(int preferredPort = 12345)
        {
            for (int port = preferredPort; port < preferredPort + 100; port++)
            {
                if (IsPortAvailable(port))
                    return port;
            }
            throw new Exception($"No available ports found in range {preferredPort}-{preferredPort + 99}");
        }
    }

    /*class Program
    {
        static async Task Main(string[] args)
        {
            var server = new TcpServer(12345);
            await server.StartAsync();
        }
    }*/
}
