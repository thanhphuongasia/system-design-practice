# Muscar Auto - Telemetry System Architecture

## 📋 Tổng quan

Hệ thống Muscar Auto là một kiến trúc xử lý dữ liệu telemetry từ xe hơi, được thiết kế theo mô hình client-server với khả năng mở rộng để tích hợp với các pipeline xử lý dữ liệu lớn.

## 🏗️ Kiến trúc hệ thống

```
┌─────────────────────────────┐    TCP     ┌─────────────────────────────┐
│   Car Simulator             │ ──────────► │  Telemetry Gateway          │
│   (Publisher/Producer)      │   Port 12345 │  (Consumer/Receiver)        │
│                             │             │                             │
│ - Tạo dữ liệu GPS giả lập   │             │ - Nhận dữ liệu từ cars      │
│ - Gửi mỗi 2 giây            │             │ - Xử lý và đẩy vào pipeline │
│ - Namespace: CarSimulator   │             │ - Namespace: TelemetryGateway│
└─────────────────────────────┘             └─────────────────────────────┘
```

## 🚗 Car Simulator (muscar.auto.car-simulator)

### Chức năng

- **Mô phỏng xe hơi** gửi dữ liệu telemetry
- **Tạo dữ liệu giả lập** về vị trí GPS và tốc độ
- **Kết nối TCP** đến Telemetry Gateway
- **Gửi dữ liệu định kỳ** mỗi 2 giây

### Dữ liệu Telemetry

```json
{
  "latitude": 45.123456,
  "longitude": 123.789012,
  "speed": 65
}
```

### Cấu hình

- **IP Address**: 127.0.0.1 (localhost)
- **Port**: 12345
- **Protocol**: TCP
- **Encoding**: ASCII

### Luồng hoạt động

1. Kết nối đến Telemetry Gateway
2. Tạo dữ liệu telemetry giả lập
3. Gửi dữ liệu qua TCP
4. Lặp lại mỗi 2 giây

## 🌐 Telemetry Gateway (muscar.auto.telemetry-gateway)

### Chức năng

- **Nhận dữ liệu** từ Car Simulator
- **Xử lý kết nối** TCP đồng thời
- **Chuyển tiếp dữ liệu** đến pipeline xử lý
- **Logging** dữ liệu nhận được

### Cấu hình

- **Port**: 12345
- **Protocol**: TCP
- **Max Connections**: Không giới hạn
- **Buffer Size**: 4096 bytes

### Luồng hoạt động

1. Khởi động TCP Listener
2. Chấp nhận kết nối từ clients
3. Xử lý dữ liệu từ mỗi client
4. Đẩy dữ liệu vào pipeline (TODO)

## 🔄 Luồng dữ liệu (Data Flow)

### 1. Data Generation

```
Car Simulator → GenerateTelemetryData() → GPS + Speed Data
```

### 2. Data Transmission

```
Car Simulator → TCP Socket → Telemetry Gateway
```

### 3. Data Processing

```
Telemetry Gateway → HandleClientAsync() → PushToPipeline()
```

### 4. Future Pipeline Integration

```
Telemetry Gateway → Message Queue → Telemetry Processor → Database
```

## 🛠️ Công nghệ sử dụng

- **.NET 6.0**: Framework chính
- **TCP Sockets**: Giao thức truyền dữ liệu
- **Async/Await**: Xử lý bất đồng bộ
- **C#**: Ngôn ngữ lập trình

## 📁 Cấu trúc Project

```
muscar.auto/
├── Muscar.Auto.Shared/               # Shared Library
│   ├── ITcpClient.cs                 # Interface cho resilient TCP client
│   ├── ResilientTcpClient.cs         # TCP client với retry logic
│   ├── TelemetryData.cs              # Data model cho telemetry
│   └── Muscar.Auto.Shared.csproj     # Shared library project
├── muscar.auto.car-simulator/        # Car Simulator (Publisher)
│   ├── Program.cs                    # Entry point với resilience
│   └── muscar.auto.car-simulator.csproj
├── muscar.auto.telemetry-gateway/    # Telemetry Gateway (Consumer)
│   ├── Program.cs                    # Entry point cho Gateway
│   ├── TcpServer.cs                  # TCP Server implementation
│   └── muscar.auto.telemetry-gateway.csproj
├── Muscar.Auto.sln                   # Solution file
├── architecture.md                   # Tài liệu kiến trúc này
└── README.md                        # Hướng dẫn sử dụng
```

## 🚀 Cách chạy hệ thống

### 1. Chạy Telemetry Gateway

```bash
cd muscar.auto.telemetry-gateway
dotnet run
```

### 2. Chạy Car Simulator

```bash
cd muscar.auto.car-simulator
dotnet run
```

### 3. Kết quả mong đợi

- Telemetry Gateway: "Telemetry Gateway started on port 12345..."
- Car Simulator: "Car Simulator connected to Telemetry Gateway..."
- Dữ liệu telemetry được gửi và nhận liên tục

## 🛡️ Resilience & Fault Tolerance

### Vấn đề đã giải quyết:

- **Tight Coupling**: Car Simulator không còn phụ thuộc hoàn toàn vào Telemetry Gateway
- **Connection Resilience**: Tự động kết nối lại khi mất kết nối
- **Graceful Degradation**: Car Simulator tiếp tục hoạt động ngay cả khi Gateway ngừng

### Tính năng Resilience:

#### 1. **Automatic Reconnection**

```csharp
// Car Simulator sẽ tự động kết nối lại
bool connected = await _tcpClient.ConnectAsync(ipAddress, port, maxRetries: 5, retryDelayMs: 2000);
```

#### 2. **Retry Logic**

- Tối đa 5 lần thử kết nối
- Delay 2 giây giữa các lần thử
- Exponential backoff (có thể mở rộng)

#### 3. **Event-Driven Architecture**

```csharp
_tcpClient.ConnectionLost += OnConnectionLost;
_tcpClient.ConnectionRestored += OnConnectionRestored;
```

#### 4. **Graceful Shutdown**

- Ctrl+C để dừng an toàn
- Cleanup resources
- Cancellation token support

### Kiến trúc mới:

```
┌─────────────────────────────┐    Resilient TCP    ┌─────────────────────────────┐
│   Car Simulator             │ ◄─────────────────► │  Telemetry Gateway          │
│   (Resilient Publisher)     │   Auto Reconnect    │  (Consumer)                 │
│                             │                     │                             │
│ ✅ Auto-reconnection        │                     │ ✅ JSON Data Processing     │
│ ✅ Retry Logic              │                     │ ✅ Legacy Format Support    │
│ ✅ Event Notifications      │                     │ ✅ Error Handling           │
│ ✅ Graceful Shutdown        │                     │                             │
└─────────────────────────────┘                     └─────────────────────────────┘
```

## 🔮 Roadmap - Tích hợp Pipeline

### Phase 1: Message Queue Integration

- [ ] Tích hợp Azure Service Bus
- [ ] Hoặc RabbitMQ/Apache Kafka
- [ ] Implement message serialization (JSON/Protobuf)

### Phase 2: Telemetry Processor

- [ ] Tạo service xử lý dữ liệu
- [ ] Validation và transformation
- [ ] Error handling và retry logic

### Phase 3: Data Storage

- [ ] Tích hợp database (SQL Server/Cosmos DB)
- [ ] Time-series data optimization
- [ ] Data retention policies

### Phase 4: Monitoring & Analytics

- [ ] Real-time dashboard
- [ ] Alerting system
- [ ] Performance metrics

## 🔧 Development Notes

### TODO Items

- [ ] Implement actual pipeline integration in `PushToPipeline()`
- [ ] Add configuration management (appsettings.json)
- [ ] Add logging framework (Serilog)
- [ ] Add unit tests
- [ ] Add Docker containerization
- [ ] Add health checks

### Known Issues

- Car Simulator có unreachable code (đã comment out)
- Telemetry Gateway có null reference warning (cần fix)

## 📊 Performance Considerations

- **Concurrent Connections**: TcpServer hỗ trợ nhiều client đồng thời
- **Memory Usage**: Buffer size 4KB cho mỗi connection
- **Network**: TCP protocol đảm bảo reliability
- **Scalability**: Có thể scale horizontal bằng load balancer

## 🔒 Security Considerations

- **Network Security**: Hiện tại chạy trên localhost
- **Data Validation**: Cần implement validation cho telemetry data
- **Authentication**: Có thể thêm API key hoặc certificate
- **Encryption**: Có thể upgrade lên TLS/SSL

---

_Tài liệu này được tạo tự động và cần được cập nhật khi có thay đổi kiến trúc._
