# SmartQueue

[Hướng dẫn chạy GR1, kích hoạt quản trị viên và kiểm thử](docs/gr1.md)

Khung C# cho hệ thống đặt lịch và xếp hàng. ASP.NET Core phục vụ Razor Pages, HTTP API và WebSocket trên cùng một cổng. EF Core đọc SQL Server 2022.

## Chạy lần đầu

Cài .NET 10 SDK. Dùng VS Code với C# Dev Kit hoặc Visual Studio 2026 có workload ASP.NET. Chạy từ thư mục chứa SmartQueue.sln. Nếu đã có nhánh riêng, lưu thay đổi rồi chạy hai lệnh Git trên nhánh đó.

```powershell
git fetch origin
git merge origin/develop
dotnet build SmartQueue.sln
dotnet test SmartQueue.sln --no-build
dotnet run --project src/SmartQueue.Server --launch-profile http
```

Mở http://localhost:5175 hoặc chọn SmartQueue.Server làm startup project và chạy profile http. Không cần Node.js hoặc SQL Server để mở giao diện khung. Để thử HTTPS cục bộ, chạy `dotnet dev-certs https --trust` trên Windows rồi chọn profile https (cổng 7133). Chứng chỉ localhost không dùng cho máy khác trong LAN.

## Database

Làm theo [hướng dẫn SmartQueueDB](database/README.md) để tạo schema và seed. Profile Development dùng Windows Authentication và instance local .\SQLEXPRESS. Với instance khác, đặt biến môi trường trước khi chạy server, ví dụ cho SQL Server mặc định trên máy cá nhân:

```powershell
$env:ConnectionStrings__SmartQueue = "Server=localhost;Database=SmartQueueDB;Integrated Security=True;TrustServerCertificate=True"
```

Chỉ tin chứng chỉ tự ký khi phát triển cục bộ. Không đưa mật khẩu vào Git. Dùng migration SQL trong database/, không dùng EnsureCreated hay EF migrations. Khi đổi schema, cập nhật cả entity và kiểm thử.

## Phân công

| Nhóm | SmartQueue.Server/Modules | SmartQueue.Client/Pages |
| --- | --- | --- |
| GR1 | Auth, Users, Admin, Services, Shifts | Auth, Admin |
| GR2 | Booking, Appointments | Customer (đặt lịch) |
| GR3 | Queue, Tickets, Display | Staff, Display, Customer (phiếu) |
| GR4 | Infrastructure, Program.cs | Shared, kết nối và trạng thái mạng |

Mỗi nhóm thêm endpoint trong file `*Endpoints.cs` đã đăng ký sẵn. GR2 và GR3 tạo trang riêng trong Customer để tránh cùng sửa Index. Dùng SmartQueue.Contracts cho dữ liệu trao đổi. Không trả trực tiếp entity chứa thông tin riêng tư.

Xem [kiến trúc và API](docs/architecture.md), [quy trình Git](CONTRIBUTING.md) và [kiểm thử](docs/test-plan.md).
