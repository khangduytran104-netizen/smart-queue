# Kiến trúc

- SmartQueue.Server là tiến trình duy nhất. Program.cs đăng ký DI và các nhóm route. Infrastructure/Database có AppDbContext cùng 15 entity. Khóa ngoại và trigger do SQL quản lý. Thêm cấu hình EF qua IEntityTypeConfiguration trong Database/Configurations.
- SmartQueue.Client là Razor Class Library. Thêm Razor Page và PageModel C# dưới Pages. Tài nguyên ở wwwroot được phục vụ theo /_content/SmartQueue.Client/.
- SmartQueue.Contracts chứa request, response, enum và sự kiện dùng chung. Không tham chiếu Server từ Client.
- Mẫu đọc dữ liệu chạy được nằm ở Modules/Services/ServicesEndpoints.cs. Đăng ký dịch vụ nghiệp vụ qua DI. Chốt DTO và quyền truy cập trước khi thêm lệnh ghi.

## Các đường dẫn hiện chạy được

| Đường dẫn | Kết quả |
| --- | --- |
| GET /health | Kiểm tra tiến trình, không cần DB |
| GET /api/v1/health | READY khi đọc được bảng Services, 503 NOT_READY khi mất kết nối |
| GET /api/v1/services | Dịch vụ đang nhận khách, cần DB |
| GET /ws với WebSocket Upgrade | Gửi một bản tin JSON gồm type bằng ready và serverTime. Hỗ trợ SUBSCRIBE và UNSUBSCRIBE, kiểm tra quyền kênh và phiên. |

[GR1](gr1.md) đã bổ sung tài khoản và cấu hình hệ thống. GR2, GR3 và GR4 còn cần triển khai đặt lịch, gọi số và phát sự kiện nghiệp vụ.

Khi triển khai check-in, GR2 và GR3 dùng cùng DbContext và transaction cho lịch, phiếu, bộ đếm và biên nhận. GR4 chỉ phát sự kiện sau commit. Kiểm tra đồng thời theo hướng dẫn database/README.md.
