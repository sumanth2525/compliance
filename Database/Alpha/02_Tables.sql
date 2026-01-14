-- Alpha Database Tables
USE ComplianceAlpha;
GO

-- 1. Customer Profiles Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CustomerProfiles' AND schema_id = SCHEMA_ID('app'))
BEGIN
    CREATE TABLE app.CustomerProfiles (
        CustomerId INT IDENTITY(1,1) PRIMARY KEY,
        CustomerNumber VARCHAR(50) NOT NULL UNIQUE,
        FirstName NVARCHAR(100) NOT NULL,
        LastName NVARCHAR(100) NOT NULL,
        Email NVARCHAR(255) NULL,
        Phone VARCHAR(20) NULL,
        Address1 NVARCHAR(200) NULL,
        City NVARCHAR(100) NULL,
        State VARCHAR(50) NULL,
        ZipCode VARCHAR(20) NULL,
        Status VARCHAR(20) NOT NULL DEFAULT 'Active', -- Active/Inactive/Review
        RiskScore INT NULL,
        LastAdverseMediaAt DATETIME2 NULL,
        ModifiedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        
        INDEX IX_CustomerProfiles_ModifiedAt (ModifiedAt),
        INDEX IX_CustomerProfiles_CustomerNumber (CustomerNumber),
        INDEX IX_CustomerProfiles_Status (Status)
    );
END
GO

-- 2. Adverse Media Events Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AdverseMediaEvents' AND schema_id = SCHEMA_ID('ingest'))
BEGIN
    CREATE TABLE ingest.AdverseMediaEvents (
        EventId BIGINT IDENTITY(1,1) PRIMARY KEY,
        ExternalEventId VARCHAR(100) NOT NULL UNIQUE, -- Dedupe key
        CustomerNumber VARCHAR(50) NOT NULL,
        EventType VARCHAR(50) NOT NULL, -- ADVERSE_MEDIA_MATCH, UPDATE, CLEAR
        Severity VARCHAR(20) NOT NULL, -- Low/Medium/High
        Headline NVARCHAR(500) NULL,
        Source NVARCHAR(200) NULL,
        EventDate DATETIME2 NULL,
        RawPayload NVARCHAR(MAX) NULL, -- Store JSON as text
        ReceivedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        
        INDEX IX_AdverseMediaEvents_CustomerNumber (CustomerNumber),
        INDEX IX_AdverseMediaEvents_ExternalEventId (ExternalEventId),
        INDEX IX_AdverseMediaEvents_ReceivedAt (ReceivedAt),
        INDEX IX_AdverseMediaEvents_EventDate (EventDate)
    );
END
GO

-- 3. Ingestion Log Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'IngestionLog' AND schema_id = SCHEMA_ID('ingest'))
BEGIN
    CREATE TABLE ingest.IngestionLog (
        IngestId BIGINT IDENTITY(1,1) PRIMARY KEY,
        StartedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        EndedAt DATETIME2 NULL,
        Mode VARCHAR(20) NOT NULL, -- WEBHOOK or POLL
        Status VARCHAR(20) NOT NULL, -- SUCCESS/FAILED
        EventsReceived INT NOT NULL DEFAULT 0,
        EventsInserted INT NOT NULL DEFAULT 0,
        CustomersUpserted INT NOT NULL DEFAULT 0,
        ErrorMessage NVARCHAR(MAX) NULL,
        
        INDEX IX_IngestionLog_StartedAt (StartedAt),
        INDEX IX_IngestionLog_Status (Status)
    );
END
GO

-- Trigger to update ModifiedAt on CustomerProfiles changes
IF EXISTS (SELECT * FROM sys.triggers WHERE name = 'TR_CustomerProfiles_UpdateModifiedAt')
    DROP TRIGGER app.TR_CustomerProfiles_UpdateModifiedAt;
GO

CREATE TRIGGER app.TR_CustomerProfiles_UpdateModifiedAt
ON app.CustomerProfiles
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE app.CustomerProfiles
    SET ModifiedAt = SYSUTCDATETIME()
    FROM app.CustomerProfiles cp
    INNER JOIN inserted i ON cp.CustomerId = i.CustomerId;
END
GO

