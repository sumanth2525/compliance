-- Beta Database Schema Creation
-- Flat database for downstream consumption/reporting

USE master;
GO

-- Create Beta database if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'ComplianceBeta')
BEGIN
    CREATE DATABASE ComplianceBeta;
END
GO

USE ComplianceBeta;
GO

-- Create schemas
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'flat')
BEGIN
    EXEC('CREATE SCHEMA flat');
END
GO

IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'etl')
BEGIN
    EXEC('CREATE SCHEMA etl');
END
GO

