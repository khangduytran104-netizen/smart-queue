# Kiểm thử

Chạy dotnet test SmartQueue.sln từ gốc repo. Có thể giới hạn bằng dotnet test tests/SmartQueue.NetworkTests.

- UnitTests kiểm tra model EF Core và rowversion.
- IntegrationTests kiểm tra trang Razor và CSS.
- NetworkTests kiểm tra bản tin đầu và đóng WebSocket.
- LoadTests gửi 30 yêu cầu health bằng TestServer. Cần bài đo LAN riêng cho tải thực.
- CI chạy database/test.sh --api trên Linux sau khi build Release. Script tạo SQL Server tạm, áp dụng migration và seed hai lần, kiểm tra ràng buộc rồi gọi API đọc DV01.

Khi triển khai nghiệp vụ, ghi mã TC, môi trường, kết quả và bằng chứng đã loại thông tin nhạy cảm trong reports/test-results. Lưu báo cáo tải ở reports/performance. Các bài trên chưa thay thế bộ nghiệm thu TC-01 đến TC-33.
