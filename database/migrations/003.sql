IF OBJECT_ID(N'dbo.queue_counter', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.queue_counter (
        staff_id        UNIQUEIDENTIFIER NOT NULL,
        work_date       DATE             NOT NULL,
        last_seq        INT              NOT NULL CONSTRAINT df_queue_counter_last_seq DEFAULT (0),
        version         BIGINT           NOT NULL CONSTRAINT df_queue_counter_version DEFAULT (1),
        updated_at      DATETIMEOFFSET   NOT NULL CONSTRAINT df_queue_counter_updated_at DEFAULT (SYSDATETIMEOFFSET()),
        CONSTRAINT pk_queue_counter PRIMARY KEY (staff_id, work_date),
        CONSTRAINT ck_queue_counter_last_seq CHECK (last_seq >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.ticket', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ticket (
        ticket_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT pk_ticket PRIMARY KEY,
        ticket_code     VARCHAR(32)      NOT NULL,
        staff_id        UNIQUEIDENTIFIER NOT NULL,
        desk_id         UNIQUEIDENTIFIER NULL,
        appointment_id  UNIQUEIDENTIFIER NULL,
        service_id      UNIQUEIDENTIFIER NOT NULL,
        work_date       DATE             NOT NULL,
        seq_number      INT              NOT NULL,
        status          VARCHAR(16)      NOT NULL,
        is_appointment  BIT              NOT NULL CONSTRAINT df_ticket_is_appointment DEFAULT (0),
        scheduled_at    DATETIMEOFFSET   NULL,
        called_at       DATETIMEOFFSET   NULL,
        expires_at      DATETIMEOFFSET   NULL,
        fill_reason     NVARCHAR(256)    NULL,
        request_id      VARCHAR(128)     NULL,
        version         BIGINT           NOT NULL CONSTRAINT df_ticket_version DEFAULT (1),
        created_at      DATETIMEOFFSET   NOT NULL CONSTRAINT df_ticket_created_at DEFAULT (SYSDATETIMEOFFSET()),
        updated_at      DATETIMEOFFSET   NOT NULL CONSTRAINT df_ticket_updated_at DEFAULT (SYSDATETIMEOFFSET()),
        CONSTRAINT ck_ticket_seq_number CHECK (seq_number > 0),
        CONSTRAINT uq_ticket_staff_date_seq UNIQUE (staff_id, work_date, seq_number)
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'uq_ticket_request_id' AND object_id = OBJECT_ID(N'dbo.ticket')
)
BEGIN
    CREATE UNIQUE INDEX uq_ticket_request_id
        ON dbo.ticket (request_id)
        WHERE request_id IS NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'ix_ticket_queue_lookup' AND object_id = OBJECT_ID(N'dbo.ticket')
)
BEGIN
    CREATE INDEX ix_ticket_queue_lookup
        ON dbo.ticket (staff_id, work_date, status, seq_number);
END;
GO