# SmartQueueDB cho môi trường phát triển

Mỗi người dùng SQL Server 2022 Developer hoặc Express trên máy riêng và cài sqlcmd.
Chạy từ thư mục gốc repo trong PowerShell với tài khoản Windows có quyền tạo database.
Dùng instance riêng cho đồ án. Thay .\SQLEXPRESS bằng localhost nếu dùng instance mặc định.

```powershell
git fetch origin
git merge origin/develop
sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -i database/setup.sql
if ($LASTEXITCODE -ne 0) { throw "Migration failed" }
sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -i database/seed.sql
sqlcmd -S ".\SQLEXPRESS" -E -C -I -b -d SmartQueueDB -Q "SELECT * FROM dbo.SchemaVersions; SELECT * FROM dbo.Shifts"
```

Chỉ dùng -C cho instance local tự ký. Lệnh merge chạy trên nhánh của nhóm sau khi lưu thay đổi.
Git đồng bộ định nghĩa bảng và dữ liệu mẫu. Dữ liệu phát sinh trên mỗi máy vẫn độc lập.
Khi demo LAN, chỉ backend truy cập SmartQueueDB trên máy chủ.

## Quy ước tích hợp

- setup.sql tạo database nếu thiếu và áp dụng migration chưa chạy. Giữ nguyên migration đã chia sẻ. Thêm file 003.sql có kiểm tra và ghi phiên bản tương tự 001, thêm dòng :r và GO trước COMMIT trong setup.sql. SQL là nguồn schema chung, chưa dùng EF migrations.
- seed.sql tùy chọn cho DB dev mới. Tạo An, Bình, NV01, NV02, AD01, Q01/Q02, DV01/DV02 với giá minh họa và ca hôm nay theo giờ Việt Nam. Chạy lại để thêm ca ngày mới. Tài khoản mẫu bị khóa đến khi GR1 đặt hash mật khẩu và bật Enabled. Không commit mật khẩu, chuỗi kết nối thật hay bản sao DB.
- GR1 quản lý Users, Sessions, Services, StaffServices, Desks, Shifts. Kiểm tra quyền và ảnh hưởng tới lịch hiện có khi sửa ca.
- GR2 dùng Appointments. GR3 dùng Tickets, QueueCounters. WorkDate và giờ ca/lịch theo giờ Việt Nam, các cột Utc theo UTC. VersionStamp là rowversion. Khi dùng EF Core với bảng có trigger, cấu hình UseSqlOutputClause(false) trên Shifts, Appointments, Tickets (EF Core 8+).
- GR4 dùng RequestReceipts, ChannelRevisions, AuditLogs. RequestHash bao gồm phương thức, đường dẫn và nội dung chuẩn hóa. Không ghi token vào log. Notifications và DisruptionOffers dành cho P1/P2.
- Backend cần khóa theo nhân viên/ngày và khách/ngày trước khi kiểm tra sức chứa BR-07 và ghi. Cập nhật bộ đếm, phiếu, lịch liên quan, biên nhận, phiên bản kênh và nhật ký trong cùng giao dịch. Chỉ phát WebSocket sau commit. Thử lại toàn bộ giao dịch khi deadlock. DB có ràng buộc trùng lịch và phiếu, ứng dụng vẫn phải kiểm tra chuyển trạng thái và trả lại kết quả khi gửi lại yêu cầu.

## Kiểm thử

Chạy `bash database/test.sh` từ gốc repo trên Linux có Docker và OpenSSL nếu chấp nhận EULA SQL Server Developer.
Script dùng container tạm không mở cổng, chạy setup và seed hai lần, kiểm tra lịch giao nhau, lịch nối tiếp và phiếu trùng rồi xóa container. Không chạy test.sql trên database dùng chung.
