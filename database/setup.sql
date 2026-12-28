IF DB_ID(N'SmartQueueDB') IS NULL CREATE DATABASE SmartQueueDB;
GO
USE SmartQueueDB;
GO
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRANSACTION;
DECLARE @result int;
EXEC @result = sys.sp_getapplock @Resource='SmartQueue.Migrations', @LockMode='Exclusive';
IF @result < 0 THROW 51000, 'Migration lock failed', 1;
IF OBJECT_ID('dbo.SchemaVersions','U') IS NULL
    CREATE TABLE dbo.SchemaVersions (Id int PRIMARY KEY, AppliedUtc datetime2 DEFAULT SYSUTCDATETIME());
GO
:r database/migrations/001.sql
GO
:r database/migrations/002.sql
GO
COMMIT;
GO
