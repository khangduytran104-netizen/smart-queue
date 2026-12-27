IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Id=1)
BEGIN
CREATE TABLE dbo.Users (
    Id varchar(36) PRIMARY KEY,
    FullName nvarchar(120) NOT NULL,
    Email nvarchar(254) COLLATE Latin1_General_100_CI_AS NOT NULL UNIQUE,
    PasswordHash varchar(512) NULL,
    Enabled bit NOT NULL DEFAULT 0,
    RoleName varchar(10) NOT NULL CHECK (RoleName IN ('CUSTOMER','STAFF','ADMIN')),
    CHECK (Enabled=0 OR LEN(PasswordHash)>0 AND PasswordHash IS NOT NULL)
);
CREATE TABLE dbo.Sessions (
    TokenHash binary(32) PRIMARY KEY,
    UserId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
    ExpiresUtc datetime2 NOT NULL,
    RevokedUtc datetime2 NULL
);
CREATE TABLE dbo.Services (
    Id varchar(36) PRIMARY KEY,
    ServiceName nvarchar(120) NOT NULL,
    Price decimal(18,2) NOT NULL CHECK (Price>=0),
    DurationMinutes int NOT NULL CHECK (DurationMinutes BETWEEN 1 AND 1440),
    Accepting bit NOT NULL DEFAULT 1,
    VersionStamp rowversion
);
CREATE TABLE dbo.StaffServices (
    StaffId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
    ServiceId varchar(36) NOT NULL REFERENCES dbo.Services(Id),
    PRIMARY KEY (StaffId,ServiceId)
);
CREATE TABLE dbo.Desks (
    Id varchar(36) PRIMARY KEY,
    DeskName nvarchar(80) NOT NULL,
    DeskStatus varchar(12) NOT NULL DEFAULT 'OPEN' CHECK (DeskStatus IN ('OPEN','PAUSED','CLOSED')),
    VersionStamp rowversion
);
CREATE TABLE dbo.Shifts (
    Id varchar(36) PRIMARY KEY,
    StaffId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
    DeskId varchar(36) NOT NULL REFERENCES dbo.Desks(Id),
    WorkDate date NOT NULL,
    Starts time(0) NOT NULL,
    Ends time(0) NOT NULL,
    BreakStart time(0) NULL,
    BreakEnd time(0) NULL,
    ShiftStatus varchar(12) NOT NULL DEFAULT 'OPEN' CHECK (ShiftStatus IN ('OPEN','PAUSED','CLOSED')),
    CHECK (Starts<Ends),
    CHECK ((BreakStart IS NULL AND BreakEnd IS NULL) OR
        (BreakStart IS NOT NULL AND BreakEnd IS NOT NULL AND Starts<=BreakStart AND BreakStart<BreakEnd AND BreakEnd<=Ends)),
    UNIQUE (Id,StaffId,DeskId,WorkDate)
);
CREATE TABLE dbo.Appointments (
    Id varchar(36) PRIMARY KEY,
    CustomerId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
    StaffId varchar(36) NOT NULL,
    DeskId varchar(36) NOT NULL,
    ShiftId varchar(36) NOT NULL,
    WorkDate date NOT NULL,
    ServiceId varchar(36) NOT NULL,
    Price decimal(18,2) NOT NULL CHECK (Price>=0),
    DurationMinutes int NOT NULL CHECK (DurationMinutes BETWEEN 1 AND 1440),
    Starts time(0) NOT NULL,
    Ends time(0) NOT NULL,
    Notes nvarchar(1000) NULL,
    Status varchar(16) NOT NULL DEFAULT 'CONFIRMED'
        CHECK (Status IN ('CONFIRMED','CHECKED_IN','SERVING','COMPLETED','CANCELLED','NO_SHOW','EXPIRED')),
    VersionStamp rowversion,
    CHECK (DATEPART(minute,Starts)%15=0 AND DATEPART(second,Starts)=0
        AND DATEDIFF(second,Starts,Ends)=DurationMinutes*60),
    FOREIGN KEY (StaffId,ServiceId) REFERENCES dbo.StaffServices(StaffId,ServiceId),
    FOREIGN KEY (ShiftId,StaffId,DeskId,WorkDate) REFERENCES dbo.Shifts(Id,StaffId,DeskId,WorkDate),
    UNIQUE (Id,CustomerId,StaffId,DeskId,WorkDate,ServiceId)
);
CREATE UNIQUE INDEX UX_CustomerBooking ON dbo.Appointments(CustomerId,WorkDate)
    WHERE Status IN ('CONFIRMED','CHECKED_IN','SERVING');
CREATE INDEX IX_Schedule ON dbo.Appointments(StaffId,WorkDate,Starts) INCLUDE (Ends,Status);

CREATE TABLE dbo.QueueCounters (
    StaffId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
    WorkDate date NOT NULL,
    LastNumber int NOT NULL CHECK (LastNumber>=0),
    PRIMARY KEY (StaffId,WorkDate)
);
CREATE TABLE dbo.Tickets (
    Id varchar(36) PRIMARY KEY,
    AppointmentId varchar(36) NULL,
    CustomerId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
    StaffId varchar(36) NOT NULL,
    DeskId varchar(36) NOT NULL REFERENCES dbo.Desks(Id),
    WorkDate date NOT NULL,
    ServiceId varchar(36) NOT NULL,
    TicketNumber int NOT NULL CHECK (TicketNumber>0),
    DurationMinutes int NOT NULL CHECK (DurationMinutes BETWEEN 1 AND 1440),
    Price decimal(18,2) NOT NULL CHECK (Price>=0),
    Status varchar(16) NOT NULL DEFAULT 'WAITING'
        CHECK (Status IN ('WAITING','CALLED','SERVING','COMPLETED','CANCELLED','NO_SHOW','EXPIRED')),
    IssuedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CalledUtc datetime2 NULL,
    StartedUtc datetime2 NULL,
    FinishedUtc datetime2 NULL,
    OnWayUtc datetime2 NULL,
    PresentUtc datetime2 NULL,
    FirstTurnUtc datetime2 NULL,
    VersionStamp rowversion,
    UNIQUE (StaffId,WorkDate,TicketNumber),
    FOREIGN KEY (StaffId,ServiceId) REFERENCES dbo.StaffServices(StaffId,ServiceId),
    FOREIGN KEY (AppointmentId,CustomerId,StaffId,DeskId,WorkDate,ServiceId)
        REFERENCES dbo.Appointments(Id,CustomerId,StaffId,DeskId,WorkDate,ServiceId)
);
CREATE UNIQUE INDEX UX_CheckIn ON dbo.Tickets(AppointmentId) WHERE AppointmentId IS NOT NULL;
CREATE UNIQUE INDEX UX_ActiveDesk ON dbo.Tickets(DeskId) WHERE Status IN ('CALLED','SERVING');
CREATE UNIQUE INDEX UX_CustomerTicket ON dbo.Tickets(CustomerId,WorkDate) WHERE Status IN ('WAITING','CALLED','SERVING');

CREATE TABLE dbo.RequestReceipts (
    UserId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
    RequestId varchar(100) COLLATE Latin1_General_100_BIN2 NOT NULL,
    RequestHash binary(32) NOT NULL,
    HttpStatus smallint NOT NULL CHECK (HttpStatus BETWEEN 100 AND 599),
    ResponseBody nvarchar(max) NOT NULL,
    ExpiresUtc datetime2 NOT NULL,
    PRIMARY KEY (UserId,RequestId)
);
CREATE TABLE dbo.ChannelRevisions (
    ChannelName varchar(200) PRIMARY KEY,
    Revision bigint NOT NULL DEFAULT 0 CHECK (Revision>=0)
);
CREATE TABLE dbo.AuditLogs (
    Id bigint IDENTITY PRIMARY KEY,
    ActorId varchar(36) NULL REFERENCES dbo.Users(Id),
    RequestId varchar(100) NULL,
    ActionName varchar(100) NOT NULL,
    ResourceId varchar(36) NULL,
    Outcome varchar(60) NOT NULL,
    CreatedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE TABLE dbo.Notifications (
    Id bigint IDENTITY PRIMARY KEY,
    UserId varchar(36) NOT NULL REFERENCES dbo.Users(Id),
    AppointmentId varchar(36) NULL REFERENCES dbo.Appointments(Id),
    TicketId varchar(36) NULL REFERENCES dbo.Tickets(Id),
    ScheduledUtc datetime2 NULL,
    EventName varchar(60) NOT NULL,
    CreatedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ReadUtc datetime2 NULL,
    CHECK (AppointmentId IS NOT NULL OR TicketId IS NOT NULL)
);
CREATE UNIQUE INDEX UX_Reminder ON dbo.Notifications(AppointmentId,ScheduledUtc,EventName) WHERE AppointmentId IS NOT NULL;
CREATE TABLE dbo.DisruptionOffers (
    Id bigint IDENTITY PRIMARY KEY,
    AppointmentId varchar(36) NULL REFERENCES dbo.Appointments(Id),
    TicketId varchar(36) NULL REFERENCES dbo.Tickets(Id),
    Proposal nvarchar(max) NOT NULL CHECK (ISJSON(Proposal)=1),
    ExpiresUtc datetime2 NOT NULL,
    Status varchar(16) NOT NULL DEFAULT 'PENDING' CHECK (Status IN ('PENDING','ACCEPTED','DECLINED','EXPIRED')),
    CHECK (AppointmentId IS NOT NULL OR TicketId IS NOT NULL)
);

EXEC(N'CREATE TRIGGER dbo.CheckShift ON dbo.Shifts AFTER INSERT, UPDATE AS
BEGIN
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Shifts s WITH (UPDLOCK,HOLDLOCK)
        ON s.WorkDate=i.WorkDate AND s.Id<>i.Id AND (s.StaffId=i.StaffId OR s.DeskId=i.DeskId)
        AND i.Starts<s.Ends AND s.Starts<i.Ends)
        THROW 51001, ''Shift overlap'', 1;
END');

EXEC(N'CREATE TRIGGER dbo.CheckBooking ON dbo.Appointments AFTER INSERT, UPDATE AS
BEGIN
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Appointments a WITH (UPDLOCK,HOLDLOCK)
        ON a.WorkDate=i.WorkDate AND a.StaffId=i.StaffId AND a.Id<>i.Id
        AND i.Starts<a.Ends AND a.Starts<i.Ends
        WHERE i.Status IN (''CONFIRMED'',''CHECKED_IN'',''SERVING'')
          AND a.Status IN (''CONFIRMED'',''CHECKED_IN'',''SERVING''))
        THROW 51002, ''Appointment overlap'', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Shifts s WITH (HOLDLOCK) ON s.Id=i.ShiftId
        WHERE i.Status=''CONFIRMED'' AND (i.Starts<s.Starts OR i.Ends>s.Ends
        OR (i.Starts<s.BreakEnd AND s.BreakStart<i.Ends)))
        THROW 51003, ''Outside shift'', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Tickets t WITH (UPDLOCK,HOLDLOCK)
        ON t.CustomerId=i.CustomerId AND t.WorkDate=i.WorkDate
        WHERE i.Status IN (''CONFIRMED'',''CHECKED_IN'',''SERVING'')
          AND t.Status IN (''WAITING'',''CALLED'',''SERVING'')
          AND (t.AppointmentId IS NULL OR t.AppointmentId<>i.Id))
        THROW 51004, ''Active ticket'', 1;
END');

EXEC(N'CREATE TRIGGER dbo.CheckTicket ON dbo.Tickets AFTER INSERT, UPDATE AS
BEGIN
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Appointments a WITH (UPDLOCK,HOLDLOCK)
        ON a.CustomerId=i.CustomerId AND a.WorkDate=i.WorkDate
        WHERE i.Status IN (''WAITING'',''CALLED'',''SERVING'')
          AND a.Status IN (''CONFIRMED'',''CHECKED_IN'',''SERVING'')
          AND (i.AppointmentId IS NULL OR i.AppointmentId<>a.Id))
        THROW 51005, ''Active appointment'', 1;
END');
INSERT dbo.SchemaVersions(Id) VALUES (1);
END;
