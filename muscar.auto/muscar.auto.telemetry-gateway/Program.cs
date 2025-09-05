using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TelemetryGateway;

namespace TelemetryGateway
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // 🔧 CONFIGURATION: Switch between implementations
            // Set to true for improved handler, false for original handler
            bool useImprovedHandler = GetUseImprovedHandler(args);
            
            var server = new TcpServer(12345, useImprovedHandler);
            await server.StartAsync();
        }
        
        private static bool GetUseImprovedHandler(string[] args)
        {
            // Check command line arguments
            if (args.Length > 0)
            {
                if (args[0].Equals("--improved", StringComparison.OrdinalIgnoreCase) || 
                    args[0].Equals("-i", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (args[0].Equals("--original", StringComparison.OrdinalIgnoreCase) || 
                    args[0].Equals("-o", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            
            // Check environment variable
            var envValue = Environment.GetEnvironmentVariable("USE_IMPROVED_HANDLER");
            if (!string.IsNullOrEmpty(envValue))
            {
                return bool.TryParse(envValue, out var result) && result;
            }
            
            // Default to original for backward compatibility
            return false;
        }
    }
}
