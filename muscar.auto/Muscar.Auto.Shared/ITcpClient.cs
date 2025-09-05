using System;
using System.Threading.Tasks;

namespace Muscar.Auto.Shared
{
    /// <summary>
    /// Interface for resilient TCP client communication
    /// </summary>
    public interface ITcpClient : IDisposable
    {
        /// <summary>
        /// Connects to the server with retry logic
        /// </summary>
        Task<bool> ConnectAsync(string host, int port, int maxRetries = 5, int retryDelayMs = 2000);
        
        /// <summary>
        /// Sends data with automatic reconnection if needed
        /// </summary>
        Task<bool> SendAsync(string data);
        
        /// <summary>
        /// Checks if the connection is still alive
        /// </summary>
        bool IsConnected { get; }
        
        /// <summary>
        /// Event fired when connection is lost
        /// </summary>
        event EventHandler<ConnectionLostEventArgs> ConnectionLost;
        
        /// <summary>
        /// Event fired when connection is restored
        /// </summary>
        event EventHandler<ConnectionRestoredEventArgs> ConnectionRestored;
    }
    
    public class ConnectionLostEventArgs : EventArgs
    {
        public string Reason { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
    
    public class ConnectionRestoredEventArgs : EventArgs
    {
        public int RetryAttempts { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
