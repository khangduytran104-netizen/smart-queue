-- Only run on a disposable database with seed.sql applied.
USE SmartQueueDB;
SET XACT_ABORT ON;
DECLARE @d date=DATEADD(hour,7,SYSUTCDATETIME());
DECLARE @shift varchar(36)='NV01'+CONVERT(char(8),@d,112);
IF (SELECT COUNT(*) FROM dbo.Users)<>5 THROW 52000, 'Seed mismatch', 1;
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT dbo.Appointments(Id,CustomerId,StaffId,DeskId,ShiftId,WorkDate,ServiceId,Price,DurationMinutes,Starts,Ends)
    VALUES ('A','KH01','NV01','Q01',@shift,@d,'DV02',90000,30,'09:00','09:30'),
           ('B','KH02','NV01','Q01',@shift,@d,'DV01',50000,15,'09:15','09:30');
    THROW 52001, 'Overlap accepted', 1;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    IF ERROR_NUMBER()<>51002 THROW;
END CATCH;
BEGIN TRANSACTION;
INSERT dbo.Appointments(Id,CustomerId,StaffId,DeskId,ShiftId,WorkDate,ServiceId,Price,DurationMinutes,Starts,Ends)
VALUES ('A','KH01','NV01','Q01',@shift,@d,'DV02',90000,30,'09:00','09:30'),
       ('B','KH02','NV01','Q01',@shift,@d,'DV01',50000,15,'09:30','09:45');
UPDATE dbo.Appointments SET Status='CHECKED_IN' WHERE Id='A';
INSERT dbo.Tickets(Id,AppointmentId,CustomerId,StaffId,DeskId,WorkDate,ServiceId,TicketNumber,DurationMinutes,Price)
VALUES ('T1','A','KH01','NV01','Q01',@d,'DV02',1,30,90000);
BEGIN TRY
    INSERT dbo.Tickets(Id,AppointmentId,CustomerId,StaffId,DeskId,WorkDate,ServiceId,TicketNumber,DurationMinutes,Price,Status)
    VALUES ('T2','A','KH01','NV01','Q01',@d,'DV02',2,30,90000,'CANCELLED');
    THROW 52002, 'Duplicate check-in accepted', 1;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK;
    IF ERROR_NUMBER()<>2601 THROW;
END CATCH;
PRINT 'SmartQueue smoke tests passed';
