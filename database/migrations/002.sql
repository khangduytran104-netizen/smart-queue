IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Id=2)
BEGIN
    ALTER TABLE dbo.Users ADD Accepting bit NOT NULL DEFAULT 1;
    ALTER TABLE dbo.StaffServices ADD Active bit NOT NULL DEFAULT 1;
    CREATE TABLE dbo.DaysOff (
        StaffId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
        WorkDate date NOT NULL,
        PRIMARY KEY (StaffId,WorkDate)
    );
    ALTER TABLE dbo.Appointments ADD ServiceName nvarchar(120) NULL;
    ALTER TABLE dbo.Tickets ADD ServiceName nvarchar(120) NULL;
    -- Old rows did not store the original name. Backfill the best known value.
    EXEC(N'UPDATE a SET ServiceName=s.ServiceName FROM dbo.Appointments a JOIN dbo.Services s ON a.ServiceId=s.Id;
           UPDATE t SET ServiceName=s.ServiceName FROM dbo.Tickets t JOIN dbo.Services s ON t.ServiceId=s.Id;');
    EXEC(N'CREATE TRIGGER dbo.SnapshotAppointment ON dbo.Appointments AFTER INSERT AS
        UPDATE a SET ServiceName=s.ServiceName FROM dbo.Appointments a
        JOIN inserted i ON i.Id=a.Id JOIN dbo.Services s ON s.Id=i.ServiceId
        WHERE i.ServiceName IS NULL;');
    EXEC(N'CREATE TRIGGER dbo.SnapshotTicket ON dbo.Tickets AFTER INSERT AS
        UPDATE t SET ServiceName=COALESCE(a.ServiceName,s.ServiceName)
        FROM dbo.Tickets t JOIN inserted i ON i.Id=t.Id
        JOIN dbo.Services s ON s.Id=i.ServiceId LEFT JOIN dbo.Appointments a ON a.Id=i.AppointmentId
        WHERE i.ServiceName IS NULL;');
    INSERT dbo.SchemaVersions(Id) VALUES (2);
END;
