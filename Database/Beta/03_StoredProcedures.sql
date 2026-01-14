-- Beta Database Stored Procedures
USE ComplianceBeta;
GO

-- Merge Stored Procedure: Stage -> Flat
IF EXISTS (SELECT * FROM sys.procedures WHERE name = 'usp_MergeCustomerProfileFlat' AND schema_id = SCHEMA_ID('etl'))
    DROP PROCEDURE etl.usp_MergeCustomerProfileFlat;
GO

CREATE PROCEDURE etl.usp_MergeCustomerProfileFlat
    @RowsMerged INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @MergeCount INT = 0;
    
    -- MERGE stage into flat table
    -- Only update if incoming ModifiedAt is newer (or equal)
    MERGE flat.CustomerProfile_Flat AS target
    USING etl.CustomerProfile_Stage AS source
    ON target.CustomerNumber = source.CustomerNumber
    WHEN MATCHED AND source.ModifiedAt >= target.ModifiedAt THEN
        UPDATE SET
            CustomerId = source.CustomerId,
            FirstName = source.FirstName,
            LastName = source.LastName,
            Email = source.Email,
            Phone = source.Phone,
            Address1 = source.Address1,
            City = source.City,
            State = source.State,
            ZipCode = source.ZipCode,
            Status = source.Status,
            RiskScore = source.RiskScore,
            LastAdverseMediaAt = source.LastAdverseMediaAt,
            ModifiedAt = source.ModifiedAt
    WHEN NOT MATCHED THEN
        INSERT (
            CustomerId, CustomerNumber, FirstName, LastName, Email, Phone,
            Address1, City, State, ZipCode, Status, RiskScore,
            LastAdverseMediaAt, ModifiedAt
        )
        VALUES (
            source.CustomerId, source.CustomerNumber, source.FirstName, source.LastName,
            source.Email, source.Phone, source.Address1, source.City, source.State,
            source.ZipCode, source.Status, source.RiskScore,
            source.LastAdverseMediaAt, source.ModifiedAt
        );
    
    SET @MergeCount = @@ROWCOUNT;
    
    -- Truncate stage table
    TRUNCATE TABLE etl.CustomerProfile_Stage;
    
    SET @RowsMerged = @MergeCount;
END
GO

