# GR1 · Tài khoản và cấu hình

## Thiết lập trên Windows

Chạy setup kể cả khi đã có database để áp dụng migration 002. Seed chỉ dành cho môi trường phát triển. Tài khoản mẫu ban đầu bị khóa. Dùng PowerShell 7, SQL Server Express và .NET 10 từ gốc repo.

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -i database/setup.sql
if ($LASTEXITCODE -ne 0) { throw "Migration failed" }
sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -i database/seed.sql
if ($LASTEXITCODE -ne 0) { throw "Seed failed" }
dotnet dev-certs https --trust
$env:Bootstrap__AdminPassword = Read-Host "Mật khẩu mới cho AD01" -MaskInput
try { dotnet run --project src/SmartQueue.Server --launch-profile https }
finally { Remove-Item Env:Bootstrap__AdminPassword }
```

Mở https://localhost:7133/Auth và đăng nhập bằng ad01@example.invalid. Bootstrap chỉ đặt mật khẩu lần đầu cho AD01 chưa có hash, khi chưa có quản trị viên hoạt động. Các lần sau chỉ chạy lệnh dotnet run với profile https. Vào Nhân viên để đặt mật khẩu cho NV01 và NV02, gán dịch vụ rồi vào Ca làm để gán quầy. Khách tự đăng ký.

## API

Dùng tiền tố /api/v1 và HTTPS. Trước mỗi lệnh ghi, GET /auth/csrf, giữ cookie và đặt header X-CSRF-Token bằng trường token. Đổi danh tính cần lấy lại token. Mật khẩu băm Argon2id. Cookie phiên Secure, HttpOnly, SameSite=Strict. Lệnh ghi và POST /auth/activity khi có thao tác thật gia hạn 30 phút. GET và heartbeat không gia hạn.

| Đường dẫn | Dữ liệu |
| --- | --- |
| POST /auth/register | fullName, email, password. Trả 201 và mã khách |
| POST /auth/login | email, password. Trả role và page |
| GET /me, POST /auth/logout | Xem danh tính hoặc thu hồi phiên hiện tại |
| GET /services, GET /staff?serviceId=DV01 | Danh sách đang nhận khách |
| GET, POST /admin/services | name, durationMinutes, price, accepting |
| GET, POST /admin/staff | fullName, email, password, serviceIds[], accepting. Bỏ password khi giữ mật khẩu cũ |
| GET, POST /admin/desks | name |
| GET, POST /admin/shifts | staffId, deskId, workDate (yyyy-MM-dd), starts, ends, breakStart và breakEnd (HH:mm, có thể bỏ cả hai giờ nghỉ) |
| GET /admin/days-off | Danh sách ngày nghỉ. PUT hoặc DELETE /admin/days-off/{staffId}/{yyyy-MM-dd} để đặt hoặc bỏ |
| GET /desks | Các ca hiện tại theo quyền |
| PATCH /desks/{id}/status | status bằng OPEN hoặc PAUSED. Hiệu lực ở ShiftStatus của ca hiện tại |
| GET /appointments/{id}, GET /tickets/{id} | Kiểm tra chủ sở hữu hoặc phân công trước khi đọc |
| POST /appointments/{id}/cancel | Khách gửi expectedVersion bằng versionStamp (base64) của lịch CONFIRMED trước giờ hẹn |

Dùng PUT với /{id} sau đường dẫn quản trị để sửa dịch vụ, nhân viên, quầy, ca. DELETE /admin/shifts/{id} gỡ ca chưa bị tham chiếu. 400 cho dữ liệu sai, 401 khi thiếu phiên, 403 khi trái quyền và 409 khi xung đột.

## Tích hợp

- Tránh làm mất chỗ bằng cách chặn thu hẹp ca có lượt đang hoạt động. Để thêm ngày nghỉ, xử lý ca hiện có trước. Không xóa phân công cũ, dùng StaffServices.Active. Users.Accepting chỉ điều khiển lượt mới.
- GR2 cần kiểm tra WorkRules.Available và Fits trước khi đặt. Migration 002 lưu tên dịch vụ. Dữ liệu cũ chỉ có thể bổ sung tên hiện tại. Lượt mới cần chốt giá và thời lượng ngay khi ghi.
- GR3 đăng ký handler trên cùng nhóm api, dùng IssueTicket cho POST /tickets và POST /desks/{id}/call-next cho gọi số. VisitAccess kiểm tra quyền, tạm dừng và giờ nghỉ trước handler. GR3 vẫn kiểm tra sức chứa, thứ tự, trạng thái và ghi giao dịch. Lệnh check-in, leave và complete được xét quyền độc lập với tạm dừng.
- WSS /ws yêu cầu Origin cùng máy chủ với trình duyệt. Phiên đăng nhập được kiểm tra khi nhận tin và định kỳ khoảng một giây. Ví dụ gửi {"type":"SUBSCRIBE","channel":"me"}. GR4 cần nối luồng phát sự kiện, biên nhận và nhật ký.

## Kiểm thử

Chạy `dotnet test SmartQueue.sln -c Release`. AdministrationTests dùng TestServer và EF InMemory cho TC-01, quyền của TC-02, mốc giờ TC-03, bộ lọc TC-13 và phiên TC-21. Phần kiểm tra bộ lọc gọi trực tiếp với handler thử để tách khỏi GR2/GR3. Chạy `bash database/test.sh --api` sau build Release trên Linux với Docker và SQL Server Developer EULA để kiểm tra migration, snapshot và API mẫu. Không chạy database/test.sql trên dữ liệu thật.
