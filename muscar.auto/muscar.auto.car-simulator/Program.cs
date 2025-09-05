using System;
using System.Threading;
using System.Threading.Tasks;
using Muscar.Auto.Shared;

namespace CarSimulator
{
    class Program
    {
        private static ITcpClient? _tcpClient;
        private static CancellationTokenSource? _cancellationTokenSource;

        static async Task Main(string[] args)
        {
            // Set the IP address and port of the Telemetry Gateway server
            string ipAddress = "127.0.0.1"; // Localhost - Telemetry Gateway
            int port = 12346; // Port for Telemetry Gateway

            _cancellationTokenSource = new CancellationTokenSource();
            
            // Handle Ctrl+C gracefully
            Console.CancelKeyPress += (sender, e) =>
            {
                e.Cancel = true;
                Console.WriteLine("\nShutting down Car Simulator...");
                _cancellationTokenSource.Cancel();
            };

            try
            {
                _tcpClient = new ResilientTcpClient();
                
                // Subscribe to connection events
                _tcpClient.ConnectionLost += OnConnectionLost;
                _tcpClient.ConnectionRestored += OnConnectionRestored;

                // Connect to the Telemetry Gateway server
                bool connected = await _tcpClient.ConnectAsync(ipAddress, port, maxRetries: 5, retryDelayMs: 2000);
                
                if (connected)
                {
                    Console.WriteLine("Car Simulator connected to Telemetry Gateway...");
                }
                else
                {
                    Console.WriteLine("Failed to connect initially, but will keep trying in background...");
                }

                // Simulate sending telemetry data periodically
                await SendTelemetryDataLoop(_cancellationTokenSource.Token);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception: {ex}");
            }
            finally
            {
                _tcpClient?.Dispose();
                _cancellationTokenSource?.Dispose();
            }
        }

        private static async Task SendTelemetryDataLoop(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // Generate mock telemetry data
                    var telemetryData = GenerateTelemetryData();
                    string jsonData = telemetryData.ToJson();

                    // Send data with automatic reconnection
                    bool sent = await _tcpClient!.SendAsync(jsonData);
                    
                    if (sent)
                    {
                        Console.WriteLine($"Sent: {telemetryData}");
                    }
                    else
                    {
                        Console.WriteLine($"Failed to send: {telemetryData}");
                    }

                    // Wait for a short period before sending the next telemetry data
                    await Task.Delay(2000, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error in telemetry loop: {ex.Message}");
                    await Task.Delay(1000, cancellationToken); // Wait before retrying
                }
            }
        }

        // Generate mock telemetry data
        static TelemetryData GenerateTelemetryData()
        {
            // Replace this with your logic to generate actual telemetry data
            // For demonstration purposes, generate random values
            Random random = new Random();
            double latitude = random.NextDouble() * 90;
            double longitude = random.NextDouble() * 180;
            int speed = random.Next(0, 100);

            return new TelemetryData
            {
                Latitude = latitude,
                Longitude = longitude,
                Speed = speed,
                VehicleId = "SIMULATOR-001"
            };
        }

        private static void OnConnectionLost(object? sender, ConnectionLostEventArgs e)
        {
            Console.WriteLine($"⚠️  Connection lost: {e.Reason}");
        }

        private static void OnConnectionRestored(object? sender, ConnectionRestoredEventArgs e)
        {
            Console.WriteLine($"✅ Connection restored after {e.RetryAttempts} attempts");
        }
    }
}
