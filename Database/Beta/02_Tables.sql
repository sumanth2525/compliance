-- Beta Database Tables
USE ComplianceBeta;
GO

-- 1. Flat Customer Profile Table
-- Using CustomerNumber as primary key (business key) since it's unique and stable
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CustomerProfile_Flat' AND schema_id = SCHEMA_ID('flat'))
BEGIN
    CREATE TABLE flat.CustomerProfile_Flat (
        CustomerId INT NOT NULL,
        CustomerNumber VARCHAR(50) NOT NULL PRIMARY KEY, -- Business key, stable identifier
        FirstName NVARCHAR(100) NOT NULL,
        LastName NVARCHAR(100) NOT NULL,
        Email NVARCHAR(255) NULL,
        Phone VARCHAR(20) NULL,
        Address1 NVARCHAR(200) NULL,
        City NVARCHAR(100) NULL,
        State VARCHAR(50) NULL,
        ZipCode VARCHAR(20) NULL,
        Status VARCHAR(20) NOT NULL,
        RiskScore INT NULL,
        LastAdverseMediaAt DATETIME2 NULL,
        ModifiedAt DATETIME2 NOT NULL,
        
        INDEX IX_CustomerProfile_Flat_ModifiedAt (ModifiedAt),
        INDEX IX_CustomerProfile_Flat_Status (Status)
    );
END
GO

-- 2. ETL Stage Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CustomerProfile_Stage' AND schema_id = SCHEMA_ID('etl'))
BEGIN
    CREATE TABLE etl.CustomerProfile_Stage (
        CustomerId INT NOT NULL,
        CustomerNumber VARCHAR(50) NOT NULL,
        FirstName NVARCHAR(100) NOT NULL,
        LastName NVARCHAR(100) NOT NULL,
        Email NVARCHAR(255) NULL,
        Phone VARCHAR(20) NULL,
        Address1 NVARCHAR(200) NULL,
        City NVARCHAR(100) NULL,
        State VARCHAR(50) NULL,
        ZipCode VARCHAR(20) NULL,
        Status VARCHAR(20) NOT NULL,
        RiskScore INT NULL,
        LastAdverseMediaAt DATETIME2 NULL,
        ModifiedAt DATETIME2 NOT NULL
    );
END
GO

-- 3. Watermark Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Watermark' AND schema_id = SCHEMA_ID('etl'))
BEGIN
    CREATE TABLE etl.Watermark (
        ProcessName VARCHAR(100) NOT NULL PRIMARY KEY,
        LastModifiedAt DATETIME2 NOT NULL,
        LastRunAt DATETIME2 NULL
    );
    
    -- Initialize CustomerProfiles watermark
    INSERT INTO etl.Watermark (ProcessName, LastModifiedAt, LastRunAt)
    VALUES ('CustomerProfiles', '1900-01-01', NULL);
END
GO

-- 4. Run Log Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'RunLog' AND schema_id = SCHEMA_ID('etl'))
BEGIN
    CREATE TABLE etl.RunLog (
        RunId BIGINT IDENTITY(1,1) PRIMARY KEY,
        ProcessName VARCHAR(100) NOT NULL,
        StartedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        EndedAt DATETIME2 NULL,
        Status VARCHAR(20) NOT NULL, -- RUNNING/SUCCESS/FAILED
        RowsRead INT NOT NULL DEFAULT 0,
        RowsStaged INT NOT NULL DEFAULT 0,
        RowsMerged INT NOT NULL DEFAULT 0,
        ErrorMessage NVARCHAR(MAX) NULL,
        
        INDEX IX_RunLog_StartedAt (StartedAt),
        INDEX IX_RunLog_Status (Status),
        INDEX IX_RunLog_ProcessName (ProcessName)
    );
END
GO

