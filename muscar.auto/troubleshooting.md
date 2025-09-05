# Troubleshooting Guide - Muscar Auto

## 🚨 Lỗi "Address already in use" (Port 12345)

### **Triệu chứng:**

```
Exception: System.Net.Sockets.SocketException (48): Address already in use
   at System.Net.Sockets.Socket.UpdateStatusAfterSocketErrorAndThrowException(SocketError error, String callerName)
   at System.Net.Sockets.Socket.DoBind(EndPoint endPointSnapshot, SocketAddress socketAddress)
   at System.Net.Sockets.Socket.Bind(EndPoint localEP)
   at System.Net.Sockets.TcpListener.Start(Int32 backlog)
   at System.Net.Sockets.TcpListener.Start()
   at TelemetryGateway.TcpServer.StartAsync()
```

### **Nguyên nhân:**

- Port 12345 đã được sử dụng bởi process khác
- Process cũ chưa được dừng hoàn toàn
- Nhiều instance của Telemetry Gateway đang chạy cùng lúc

### **Giải pháp:**

#### 1. **Kiểm tra process đang sử dụng port:**

```bash
lsof -i :12345
```

#### 2. **Kill process đang sử dụng port:**

```bash
# Tìm PID từ lsof command, sau đó kill
kill -9 <PID>

# Hoặc kill tất cả process sử dụng port 12345
lsof -ti:12345 | xargs kill -9
```

#### 3. **Kiểm tra port đã được giải phóng:**

```bash
lsof -i :12345
# Không có output = port đã free
```

#### 4. **Chạy lại Telemetry Gateway:**

```bash
dotnet run --project muscar.auto.telemetry-gateway
```

### **Giải pháp phòng ngừa:**

#### 1. **Thêm port checking trong code:**

```csharp
// Trong TcpServer.cs
private bool IsPortAvailable(int port)
{
    try
    {
        using (var listener = new TcpListener(IPAddress.Any, port))
        {
            listener.Start();
            listener.Stop();
            return true;
        }
    }
    catch
    {
        return false;
    }
}
```

#### 2. **Sử dụng port khác nếu port 12345 bận:**

```csharp
private int FindAvailablePort(int preferredPort = 12345)
{
    for (int port = preferredPort; port < preferredPort + 100; port++)
    {
        if (IsPortAvailable(port))
            return port;
    }
    throw new Exception("No available ports found");
}
```

#### 3. **Graceful shutdown:**

```csharp
// Trong Program.cs
Console.CancelKeyPress += (sender, e) =>
{
    e.Cancel = true;
    Console.WriteLine("\nShutting down gracefully...");
    // Cleanup code here
    Environment.Exit(0);
};
```

## 🔧 Các lỗi khác thường gặp:

### **1. "Connection refused"**

**Triệu chứng:** Car Simulator không thể kết nối đến Telemetry Gateway

**Giải pháp:**

- Đảm bảo Telemetry Gateway đã chạy trước
- Kiểm tra IP address và port
- Kiểm tra firewall settings

### **2. "Broken pipe"**

**Triệu chứng:** Lỗi khi gửi dữ liệu qua TCP

**Giải pháp:**

- Đã được fix bằng ResilientTcpClient
- Tự động reconnection và retry logic

### **3. Build errors**

**Triệu chứng:** Lỗi khi build project

**Giải pháp:**

```bash
# Clean và restore
dotnet clean
dotnet restore
dotnet build

# Hoặc rebuild toàn bộ solution
dotnet build --no-restore
```

### **4. NuGet package warnings**

**Triệu chứng:** Warning về security vulnerabilities

**Giải pháp:**

```bash
# Update package version
dotnet add package System.Text.Json --version 8.0.0
```

## 🛠️ Scripts hữu ích:

### **Kill all Muscar processes:**

```bash
#!/bin/bash
# kill-muscar.sh
echo "Killing all Muscar Auto processes..."
pkill -f "muscar.auto"
lsof -ti:12345 | xargs kill -9 2>/dev/null
echo "Done!"
```

### **Check system status:**

```bash
#!/bin/bash
# check-status.sh
echo "=== Muscar Auto Status ==="
echo "Port 12345 usage:"
lsof -i :12345
echo ""
echo "Running processes:"
ps aux | grep muscar
```

### **Start services:**

```bash
#!/bin/bash
# start-services.sh
echo "Starting Telemetry Gateway..."
cd muscar.auto.telemetry-gateway
dotnet run &
GATEWAY_PID=$!

sleep 3

echo "Starting Car Simulator..."
cd ../muscar.auto.car-simulator
dotnet run &
SIMULATOR_PID=$!

echo "Services started!"
echo "Gateway PID: $GATEWAY_PID"
echo "Simulator PID: $SIMULATOR_PID"
echo "Press Ctrl+C to stop all services"

# Wait for Ctrl+C
trap "kill $GATEWAY_PID $SIMULATOR_PID; exit" INT
wait
```

## 📋 Checklist khi gặp lỗi:

- [ ] Kiểm tra port có bị chiếm dụng không
- [ ] Kill các process cũ
- [ ] Clean và rebuild project
- [ ] Kiểm tra log files
- [ ] Restart services theo đúng thứ tự (Gateway trước, Simulator sau)
- [ ] Kiểm tra network connectivity
- [ ] Verify configuration settings

## 🔍 Debug Commands:

```bash
# Kiểm tra port usage
netstat -an | grep 12345

# Kiểm tra process details
ps aux | grep muscar

# Kiểm tra network connections
lsof -i

# Kiểm tra system resources
top -p $(pgrep muscar)

# Kiểm tra log files (nếu có)
tail -f *.log
```

---

**Lưu ý:** Luôn dừng services một cách graceful bằng Ctrl+C thay vì kill process để tránh lỗi "Address already in use".
