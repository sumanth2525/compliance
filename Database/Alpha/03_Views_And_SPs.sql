-- Alpha Export Contract: Views and Stored Procedures for ETL
USE ComplianceAlpha;
GO

-- 1. Export View for Customer Profiles
IF EXISTS (SELECT * FROM sys.views WHERE name = 'v_CustomerProfile_Export' AND schema_id = SCHEMA_ID('etl'))
    DROP VIEW etl.v_CustomerProfile_Export;
GO

CREATE VIEW etl.v_CustomerProfile_Export
AS
SELECT 
    CustomerId,
    CustomerNumber,
    FirstName,
    LastName,
    Email,
    Phone,
    Address1,
    City,
    State,
    ZipCode,
    Status,
    RiskScore,
    LastAdverseMediaAt,
    ModifiedAt
FROM app.CustomerProfiles;
GO

-- 2. Stored Procedure to Get Changed Customer Profiles
IF EXISTS (SELECT * FROM sys.procedures WHERE name = 'usp_GetCustomerProfiles_Changes' AND schema_id = SCHEMA_ID('etl'))
    DROP PROCEDURE etl.usp_GetCustomerProfiles_Changes;
GO

CREATE PROCEDURE etl.usp_GetCustomerProfiles_Changes
    @LastModifiedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        CustomerId,
        CustomerNumber,
        FirstName,
        LastName,
        Email,
        Phone,
        Address1,
        City,
        State,
        ZipCode,
        Status,
        RiskScore,
        LastAdverseMediaAt,
        ModifiedAt
    FROM etl.v_CustomerProfile_Export
    WHERE ModifiedAt > @LastModifiedAt
    ORDER BY ModifiedAt, CustomerId;
END
GO

