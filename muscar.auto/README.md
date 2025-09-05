# Muscar Auto - Telemetry System

## 🚗 Giới thiệu

Muscar Auto là một hệ thống mô phỏng thu thập dữ liệu telemetry từ xe hơi, được thiết kế để minh họa kiến trúc xử lý dữ liệu real-time trong môi trường Azure Cloud.

## 🏗️ Kiến trúc

Hệ thống gồm 2 thành phần chính:

- **Car Simulator**: Mô phỏng xe hơi gửi dữ liệu telemetry
- **Telemetry Gateway**: Nhận và xử lý dữ liệu từ các xe

```
Cars → TCP → Telemetry Gateway → Pipeline → Database
```

## 🚀 Quick Start

### Yêu cầu hệ thống

- .NET 6.0 SDK
- Visual Studio Code hoặc Visual Studio

### Cài đặt và chạy

1. **Clone repository**

```bash
git clone <repository-url>
cd muscar.auto
```

2. **Chạy Telemetry Gateway** (Terminal 1)

```bash
cd muscar.auto.telemetry-gateway
dotnet run
```

3. **Chạy Car Simulator** (Terminal 2)

```bash
cd muscar.auto.car-simulator
dotnet run
```

### Kết quả mong đợi

**Telemetry Gateway:**

```
Telemetry Gateway started on port 12345...
Telemetry Gateway received: Latitude: 45.123456, Longitude: 123.789012, Speed: 65
Telemetry Gateway received: Latitude: 46.234567, Longitude: 124.890123, Speed: 72
```

**Car Simulator:**

```
Car Simulator connected to Telemetry Gateway...
Sent telemetry data: Latitude: 45.123456, Longitude: 123.789012, Speed: 65
Sent telemetry data: Latitude: 46.234567, Longitude: 124.890123, Speed: 72
```

## 📊 Dữ liệu Telemetry

Hệ thống gửi dữ liệu GPS và tốc độ mỗi 2 giây:

```json
{
  "latitude": 45.123456, // Vĩ độ (0-90)
  "longitude": 123.789012, // Kinh độ (0-180)
  "speed": 65 // Tốc độ (0-100 km/h)
}
```

## 🔧 Cấu hình

### Car Simulator

- **Server IP**: 127.0.0.1 (localhost)
- **Port**: 12345
- **Send Interval**: 2000ms (2 giây)

### Telemetry Gateway

- **Listen Port**: 12345
- **Buffer Size**: 4096 bytes
- **Max Connections**: Unlimited

## 📁 Cấu trúc Project

```
muscar.auto/
├── muscar.auto.car-simulator/          # Car Simulator
│   ├── Program.cs                      # Main entry point
│   └── *.csproj                        # Project file
├── muscar.auto.telemetry-gateway/      # Telemetry Gateway
│   ├── Program.cs                      # Main entry point
│   ├── TcpServer.cs                    # TCP Server logic
│   └── *.csproj                        # Project file
├── architecture.md                     # Chi tiết kiến trúc
└── README.md                          # File này
```

## 🛠️ Development

### Build tất cả projects

```bash
dotnet build
```

### Run tests (khi có)

```bash
dotnet test
```

### Clean build artifacts

```bash
dotnet clean
```

## 🔮 Roadmap

### Phase 1: Message Queue Integration

- [ ] Azure Service Bus
- [ ] RabbitMQ support
- [ ] Message serialization

### Phase 2: Data Processing

- [ ] Telemetry Processor service
- [ ] Data validation
- [ ] Error handling

### Phase 3: Storage & Analytics

- [ ] Database integration
- [ ] Real-time dashboard
- [ ] Monitoring & alerting

## 🐛 Troubleshooting

### Lỗi thường gặp

**"Connection refused"**

- Đảm bảo Telemetry Gateway đã chạy trước
- Kiểm tra port 12345 có bị chiếm dụng không

**"Port already in use"**

```bash
# Tìm process đang dùng port 12345
lsof -i :12345
# Kill process nếu cần
kill -9 <PID>
```

**Build errors**

```bash
# Clean và restore
dotnet clean
dotnet restore
dotnet build
```

## 📚 Tài liệu tham khảo

- [architecture.md](./architecture.md) - Chi tiết kiến trúc hệ thống
- [.NET 6.0 Documentation](https://docs.microsoft.com/en-us/dotnet/)
- [TCP Socket Programming](https://docs.microsoft.com/en-us/dotnet/api/system.net.sockets)

## 🤝 Contributing

1. Fork repository
2. Tạo feature branch
3. Commit changes
4. Push to branch
5. Tạo Pull Request

## 📄 License

MIT License - Xem file LICENSE để biết thêm chi tiết.

---

**Muscar Auto** - Telemetry System for Azure Cloud Architecture Case Study
