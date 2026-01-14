-- Alpha Database Schema Creation
-- Operational database for customer profiles and adverse media ingestion

USE master;
GO

-- Create Alpha database if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'ComplianceAlpha')
BEGIN
    CREATE DATABASE ComplianceAlpha;
END
GO

USE ComplianceAlpha;
GO

-- Create schemas
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'app')
BEGIN
    EXEC('CREATE SCHEMA app');
END
GO

IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'etl')
BEGIN
    EXEC('CREATE SCHEMA etl');
END
GO

IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'ingest')
BEGIN
    EXEC('CREATE SCHEMA ingest');
END
GO

