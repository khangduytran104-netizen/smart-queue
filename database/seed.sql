USE SmartQueueDB;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT dbo.Users(Id,FullName,Email,RoleName)
SELECT Id,FullName,Id+'@example.invalid',RoleName FROM (VALUES
    ('KH01',N'An','CUSTOMER'), ('KH02',N'Bình','CUSTOMER'),
    ('NV01',N'Nhân viên 1','STAFF'), ('NV02',N'Nhân viên 2','STAFF'),
    ('AD01',N'Quản trị','ADMIN')) v(Id,FullName,RoleName)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Id=v.Id);
INSERT dbo.Desks(Id,DeskName)
SELECT Id,DeskName FROM (VALUES ('Q01',N'Quầy 1'),('Q02',N'Quầy 2')) v(Id,DeskName)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Desks d WHERE d.Id=v.Id);
INSERT dbo.Services(Id,ServiceName,Price,DurationMinutes)
SELECT * FROM (VALUES ('DV01',N'Dịch vụ ngắn',50000,15),('DV02',N'Dịch vụ dài',90000,30)) v(Id,Title,Price,Minutes)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Services s WHERE s.Id=v.Id);
INSERT dbo.StaffServices(StaffId,ServiceId)
SELECT u.Id,s.Id FROM dbo.Users u CROSS JOIN dbo.Services s
WHERE u.Id IN ('NV01','NV02') AND s.Id IN ('DV01','DV02')
AND NOT EXISTS (SELECT 1 FROM dbo.StaffServices x WHERE x.StaffId=u.Id AND x.ServiceId=s.Id);
DECLARE @today date=DATEADD(hour,7,SYSUTCDATETIME());
INSERT dbo.Shifts(Id,StaffId,DeskId,WorkDate,Starts,Ends,BreakStart,BreakEnd)
SELECT StaffId+CONVERT(char(8),@today,112),StaffId,DeskId,@today,'08:00','17:00','12:00','13:00'
FROM (VALUES ('NV01','Q01'),('NV02','Q02')) v(StaffId,DeskId)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Shifts s WHERE s.WorkDate=@today AND (s.StaffId=v.StaffId OR s.DeskId=v.DeskId));
COMMIT;
