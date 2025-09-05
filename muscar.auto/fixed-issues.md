# Fixed Issues - Muscar Auto

## ✅ **Issue #1: "Address already in use" Error**

### **Problem:**

```
Exception: System.Net.Sockets.SocketException (48): Address already in use
   at System.Net.Sockets.TcpListener.Start()
   at TelemetryGateway.TcpServer.StartAsync()
```

### **Root Cause:**

- Port 12345 đã được sử dụng bởi process cũ
- Không có cơ chế kiểm tra port availability
- Không có graceful shutdown mechanism

### **Solution Implemented:**

#### 1. **Port Availability Check:**

```csharp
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
```

#### 2. **Automatic Port Finding:**

```csharp
private int FindAvailablePort(int preferredPort = 12345)
{
    for (int port = preferredPort; port < preferredPort + 100; port++)
    {
        if (IsPortAvailable(port))
            return port;
    }
    throw new Exception($"No available ports found in range {preferredPort}-{preferredPort + 99}");
}
```

#### 3. **Graceful Port Handling:**

```csharp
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
```

#### 4. **Kill Script:**

```bash
#!/bin/bash
# kill-muscar.sh
pkill -f "muscar.auto"
lsof -ti:12345 | xargs kill -9 2>/dev/null
```

### **Result:**

- ✅ Telemetry Gateway tự động tìm port khả dụng nếu port 12345 bận
- ✅ Thông báo rõ ràng khi thay đổi port
- ✅ Script tiện ích để kill processes
- ✅ Không còn crash khi port bận

---

## ✅ **Issue #2: Tight Coupling & No Resilience**

### **Problem:**

- Car Simulator crash khi Telemetry Gateway ngừng
- Không có retry logic
- Không có automatic reconnection
- Blocking I/O operations

### **Solution Implemented:**

#### 1. **Shared Library Architecture:**

```
Muscar.Auto.Shared/
├── ITcpClient.cs                 # Interface cho resilient TCP client
├── ResilientTcpClient.cs         # TCP client với retry logic
└── TelemetryData.cs              # Data model cho telemetry
```

#### 2. **Resilient TCP Client:**

```csharp
public interface ITcpClient : IDisposable
{
    Task<bool> ConnectAsync(string host, int port, int maxRetries = 5, int retryDelayMs = 2000);
    Task<bool> SendAsync(string data);
    bool IsConnected { get; }
    event EventHandler<ConnectionLostEventArgs> ConnectionLost;
    event EventHandler<ConnectionRestoredEventArgs> ConnectionRestored;
}
```

#### 3. **Automatic Reconnection:**

```csharp
public async Task<bool> SendAsync(string data)
{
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
```

#### 4. **Event-Driven Notifications:**

```csharp
_tcpClient.ConnectionLost += OnConnectionLost;
_tcpClient.ConnectionRestored += OnConnectionRestored;

private static void OnConnectionLost(object? sender, ConnectionLostEventArgs e)
{
    Console.WriteLine($"⚠️  Connection lost: {e.Reason}");
}

private static void OnConnectionRestored(object? sender, ConnectionRestoredEventArgs e)
{
    Console.WriteLine($"✅ Connection restored after {e.RetryAttempts} attempts");
}
```

#### 5. **Graceful Shutdown:**

```csharp
Console.CancelKeyPress += (sender, e) =>
{
    e.Cancel = true;
    Console.WriteLine("\nShutting down Car Simulator...");
    _cancellationTokenSource.Cancel();
};
```

### **Result:**

- ✅ Car Simulator tiếp tục hoạt động khi Gateway ngừng
- ✅ Tự động kết nối lại với retry logic
- ✅ Event notifications cho connection status
- ✅ Graceful shutdown với Ctrl+C
- ✅ Non-blocking async operations

---

## ✅ **Issue #3: Poor Data Format & Processing**

### **Problem:**

- Dữ liệu telemetry format không structured
- Không có validation
- Khó xử lý và mở rộng

### **Solution Implemented:**

#### 1. **Structured Data Model:**

```csharp
public class TelemetryData
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int Speed { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string VehicleId { get; set; } = string.Empty;

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }
}
```

#### 2. **JSON Serialization:**

```csharp
// Car Simulator sends JSON
var telemetryData = GenerateTelemetryData();
string jsonData = telemetryData.ToJson();
bool sent = await _tcpClient!.SendAsync(jsonData);
```

#### 3. **Smart Data Processing:**

```csharp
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
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error processing telemetry data: {ex.Message}");
    }

    return Task.CompletedTask;
}
```

### **Result:**

- ✅ Structured JSON data format
- ✅ Backward compatibility với legacy format
- ✅ Rich telemetry data với timestamp và vehicle ID
- ✅ Error handling cho data processing
- ✅ Easy to extend và integrate với external systems

---

## 📊 **Performance Improvements:**

### **Before:**

- ❌ Blocking I/O operations
- ❌ No connection pooling
- ❌ Single-threaded processing
- ❌ No error recovery

### **After:**

- ✅ Async/await pattern
- ✅ Concurrent client handling
- ✅ Automatic reconnection
- ✅ Event-driven architecture
- ✅ Graceful error handling

---

## 🛠️ **Tools & Scripts Created:**

1. **`kill-muscar.sh`** - Kill all Muscar processes
2. **`troubleshooting.md`** - Comprehensive troubleshooting guide
3. **`fixed-issues.md`** - This documentation
4. **Solution file** - `Muscar.Auto.sln` for easy project management

---

## 🎯 **Testing Results:**

### **Resilience Test:**

1. ✅ Start Telemetry Gateway → Success
2. ✅ Start Car Simulator → Connects successfully
3. ✅ Stop Gateway → Car Simulator shows "Connection lost"
4. ✅ Restart Gateway → Car Simulator auto-reconnects
5. ✅ Graceful shutdown with Ctrl+C → Clean exit

### **Port Conflict Test:**

1. ✅ Start Gateway on port 12345 → Success
2. ✅ Try to start another Gateway → Automatically uses port 12346
3. ✅ Kill script works → All processes terminated
4. ✅ Port becomes available → Can restart on original port

---

**Status: All major issues resolved! 🎉**
