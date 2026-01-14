using System.Data;
using Microsoft.Data.SqlClient;
using ComplianceApi.Models;
using Microsoft.Extensions.Configuration;

namespace ComplianceApi.Services;

public interface IDatagenService
{
    Task<EtlRunResult> RunCustomerProfilesSyncAsync();
    Task<List<EtlRunLog>> GetRunHistoryAsync();
}

public class EtlRunResult
{
    public bool Success { get; set; }
    public int RowsRead { get; set; }
    public int RowsStaged { get; set; }
    public int RowsMerged { get; set; }
    public string? ErrorMessage { get; set; }
    public long RunId { get; set; }
}

public class DatagenService : IDatagenService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatagenService> _logger;

    public DatagenService(IConfiguration configuration, ILogger<DatagenService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<EtlRunResult> RunCustomerProfilesSyncAsync()
    {
        var alphaConnectionString = _configuration.GetConnectionString("AlphaDb");
        var betaConnectionString = _configuration.GetConnectionString("BetaDb");

        if (string.IsNullOrEmpty(alphaConnectionString) || string.IsNullOrEmpty(betaConnectionString))
        {
            throw new InvalidOperationException("Database connection strings not configured");
        }

        long runId = 0;
        var startedAt = DateTime.UtcNow;

        try
        {
            // 1. Create run log entry in Beta
            using (var betaConn = new SqlConnection(betaConnectionString))
            {
                await betaConn.OpenAsync();
                var insertRunLogCmd = new SqlCommand(@"
                    INSERT INTO etl.RunLog (ProcessName, StartedAt, Status, RowsRead, RowsStaged, RowsMerged)
                    VALUES ('CustomerProfiles', @StartedAt, 'RUNNING', 0, 0, 0);
                    SELECT CAST(SCOPE_IDENTITY() AS BIGINT);", betaConn);
                insertRunLogCmd.Parameters.AddWithValue("@StartedAt", startedAt);
                runId = (long)(await insertRunLogCmd.ExecuteScalarAsync() ?? 0);
            }

            // 2. Get watermark from Beta
            DateTime lastModifiedAt;
            using (var betaConn = new SqlConnection(betaConnectionString))
            {
                await betaConn.OpenAsync();
                var getWatermarkCmd = new SqlCommand(
                    "SELECT LastModifiedAt FROM etl.Watermark WHERE ProcessName = 'CustomerProfiles'", betaConn);
                var result = await getWatermarkCmd.ExecuteScalarAsync();
                lastModifiedAt = result != null && result != DBNull.Value 
                    ? (DateTime)result 
                    : new DateTime(1900, 1, 1);
            }

            // 3. Get changed records from Alpha using SP
            var changedRecords = new List<CustomerProfileExport>();
            using (var alphaConn = new SqlConnection(alphaConnectionString))
            {
                await alphaConn.OpenAsync();
                var getChangesCmd = new SqlCommand("etl.usp_GetCustomerProfiles_Changes", alphaConn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                getChangesCmd.Parameters.AddWithValue("@LastModifiedAt", lastModifiedAt);

                using var reader = await getChangesCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    changedRecords.Add(new CustomerProfileExport
                    {
                        CustomerId = reader.GetInt32("CustomerId"),
                        CustomerNumber = reader.GetString("CustomerNumber"),
                        FirstName = reader.GetString("FirstName"),
                        LastName = reader.GetString("LastName"),
                        Email = reader.IsDBNull("Email") ? null : reader.GetString("Email"),
                        Phone = reader.IsDBNull("Phone") ? null : reader.GetString("Phone"),
                        Address1 = reader.IsDBNull("Address1") ? null : reader.GetString("Address1"),
                        City = reader.IsDBNull("City") ? null : reader.GetString("City"),
                        State = reader.IsDBNull("State") ? null : reader.GetString("State"),
                        ZipCode = reader.IsDBNull("ZipCode") ? null : reader.GetString("ZipCode"),
                        Status = reader.GetString("Status"),
                        RiskScore = reader.IsDBNull("RiskScore") ? null : reader.GetInt32("RiskScore"),
                        LastAdverseMediaAt = reader.IsDBNull("LastAdverseMediaAt") ? null : reader.GetDateTime("LastAdverseMediaAt"),
                        ModifiedAt = reader.GetDateTime("ModifiedAt")
                    });
                }
            }

            var rowsRead = changedRecords.Count;
            _logger.LogInformation("Read {Count} changed records from Alpha", rowsRead);

            if (rowsRead == 0)
            {
                // Update run log as success with 0 rows
                await UpdateRunLogAsync(betaConnectionString, runId, "SUCCESS", rowsRead, 0, 0, null, DateTime.UtcNow);
                return new EtlRunResult
                {
                    Success = true,
                    RowsRead = 0,
                    RowsStaged = 0,
                    RowsMerged = 0,
                    RunId = runId
                };
            }

            // 4. Bulk copy to Beta stage table
            var rowsStaged = 0;
            using (var betaConn = new SqlConnection(betaConnectionString))
            {
                await betaConn.OpenAsync();
                
                // Truncate stage first
                var truncateCmd = new SqlCommand("TRUNCATE TABLE etl.CustomerProfile_Stage", betaConn);
                await truncateCmd.ExecuteNonQueryAsync();

                using var bulkCopy = new SqlBulkCopy(betaConn)
                {
                    DestinationTableName = "etl.CustomerProfile_Stage",
                    BatchSize = 1000
                };

                // Map columns
                bulkCopy.ColumnMappings.Add("CustomerId", "CustomerId");
                bulkCopy.ColumnMappings.Add("CustomerNumber", "CustomerNumber");
                bulkCopy.ColumnMappings.Add("FirstName", "FirstName");
                bulkCopy.ColumnMappings.Add("LastName", "LastName");
                bulkCopy.ColumnMappings.Add("Email", "Email");
                bulkCopy.ColumnMappings.Add("Phone", "Phone");
                bulkCopy.ColumnMappings.Add("Address1", "Address1");
                bulkCopy.ColumnMappings.Add("City", "City");
                bulkCopy.ColumnMappings.Add("State", "State");
                bulkCopy.ColumnMappings.Add("ZipCode", "ZipCode");
                bulkCopy.ColumnMappings.Add("Status", "Status");
                bulkCopy.ColumnMappings.Add("RiskScore", "RiskScore");
                bulkCopy.ColumnMappings.Add("LastAdverseMediaAt", "LastAdverseMediaAt");
                bulkCopy.ColumnMappings.Add("ModifiedAt", "ModifiedAt");

                var dataTable = CreateDataTable(changedRecords);
                await bulkCopy.WriteToServerAsync(dataTable);
                rowsStaged = changedRecords.Count;
            }

            _logger.LogInformation("Staged {Count} records to Beta", rowsStaged);

            // 5. Merge stage to flat table
            int rowsMerged = 0;
            DateTime? maxModifiedAt = null;
            using (var betaConn = new SqlConnection(betaConnectionString))
            {
                await betaConn.OpenAsync();
                var mergeCmd = new SqlCommand("etl.usp_MergeCustomerProfileFlat", betaConn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                var rowsMergedParam = new SqlParameter("@RowsMerged", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                mergeCmd.Parameters.Add(rowsMergedParam);
                await mergeCmd.ExecuteNonQueryAsync();
                rowsMerged = (int)(rowsMergedParam.Value ?? 0);

                // Get max ModifiedAt from changed records for watermark update
                maxModifiedAt = changedRecords.Max(r => r.ModifiedAt);
            }

            _logger.LogInformation("Merged {Count} records to Beta flat table", rowsMerged);

            // 6. Update watermark
            if (maxModifiedAt.HasValue)
            {
                using (var betaConn = new SqlConnection(betaConnectionString))
                {
                    await betaConn.OpenAsync();
                    var updateWatermarkCmd = new SqlCommand(@"
                        UPDATE etl.Watermark 
                        SET LastModifiedAt = @LastModifiedAt, LastRunAt = @LastRunAt
                        WHERE ProcessName = 'CustomerProfiles'", betaConn);
                    updateWatermarkCmd.Parameters.AddWithValue("@LastModifiedAt", maxModifiedAt.Value);
                    updateWatermarkCmd.Parameters.AddWithValue("@LastRunAt", DateTime.UtcNow);
                    await updateWatermarkCmd.ExecuteNonQueryAsync();
                }
            }

            // 7. Update run log
            await UpdateRunLogAsync(betaConnectionString, runId, "SUCCESS", rowsRead, rowsStaged, rowsMerged, null, DateTime.UtcNow);

            return new EtlRunResult
            {
                Success = true,
                RowsRead = rowsRead,
                RowsStaged = rowsStaged,
                RowsMerged = rowsMerged,
                RunId = runId
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running ETL sync");
            
            if (runId > 0)
            {
                await UpdateRunLogAsync(betaConnectionString, runId, "FAILED", 0, 0, 0, ex.Message, DateTime.UtcNow);
            }

            return new EtlRunResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                RunId = runId
            };
        }
    }

    public async Task<List<EtlRunLog>> GetRunHistoryAsync()
    {
        var betaConnectionString = _configuration.GetConnectionString("BetaDb");
        var runs = new List<EtlRunLog>();

        using var conn = new SqlConnection(betaConnectionString);
        await conn.OpenAsync();
        var cmd = new SqlCommand(@"
            SELECT RunId, ProcessName, StartedAt, EndedAt, Status, 
                   RowsRead, RowsStaged, RowsMerged, ErrorMessage
            FROM etl.RunLog
            WHERE ProcessName = 'CustomerProfiles'
            ORDER BY StartedAt DESC", conn);

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            runs.Add(new EtlRunLog
            {
                RunId = reader.GetInt64("RunId"),
                ProcessName = reader.GetString("ProcessName"),
                StartedAt = reader.GetDateTime("StartedAt"),
                EndedAt = reader.IsDBNull("EndedAt") ? null : reader.GetDateTime("EndedAt"),
                Status = reader.GetString("Status"),
                RowsRead = reader.GetInt32("RowsRead"),
                RowsStaged = reader.GetInt32("RowsStaged"),
                RowsMerged = reader.GetInt32("RowsMerged"),
                ErrorMessage = reader.IsDBNull("ErrorMessage") ? null : reader.GetString("ErrorMessage")
            });
        }

        return runs;
    }

    private async Task UpdateRunLogAsync(string connectionString, long runId, string status, 
        int rowsRead, int rowsStaged, int rowsMerged, string? errorMessage, DateTime endedAt)
    {
        using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        var cmd = new SqlCommand(@"
            UPDATE etl.RunLog 
            SET EndedAt = @EndedAt, Status = @Status, 
                RowsRead = @RowsRead, RowsStaged = @RowsStaged, RowsMerged = @RowsMerged,
                ErrorMessage = @ErrorMessage
            WHERE RunId = @RunId", conn);
        cmd.Parameters.AddWithValue("@RunId", runId);
        cmd.Parameters.AddWithValue("@EndedAt", endedAt);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@RowsRead", rowsRead);
        cmd.Parameters.AddWithValue("@RowsStaged", rowsStaged);
        cmd.Parameters.AddWithValue("@RowsMerged", rowsMerged);
        cmd.Parameters.AddWithValue("@ErrorMessage", (object?)errorMessage ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private DataTable CreateDataTable(List<CustomerProfileExport> records)
    {
        var table = new DataTable();
        table.Columns.Add("CustomerId", typeof(int));
        table.Columns.Add("CustomerNumber", typeof(string));
        table.Columns.Add("FirstName", typeof(string));
        table.Columns.Add("LastName", typeof(string));
        table.Columns.Add("Email", typeof(string));
        table.Columns.Add("Phone", typeof(string));
        table.Columns.Add("Address1", typeof(string));
        table.Columns.Add("City", typeof(string));
        table.Columns.Add("State", typeof(string));
        table.Columns.Add("ZipCode", typeof(string));
        table.Columns.Add("Status", typeof(string));
        table.Columns.Add("RiskScore", typeof(int));
        table.Columns.Add("LastAdverseMediaAt", typeof(DateTime));
        table.Columns.Add("ModifiedAt", typeof(DateTime));

        foreach (var record in records)
        {
            var row = table.NewRow();
            row["CustomerId"] = record.CustomerId;
            row["CustomerNumber"] = record.CustomerNumber;
            row["FirstName"] = record.FirstName;
            row["LastName"] = record.LastName;
            row["Email"] = (object?)record.Email ?? DBNull.Value;
            row["Phone"] = (object?)record.Phone ?? DBNull.Value;
            row["Address1"] = (object?)record.Address1 ?? DBNull.Value;
            row["City"] = (object?)record.City ?? DBNull.Value;
            row["State"] = (object?)record.State ?? DBNull.Value;
            row["ZipCode"] = (object?)record.ZipCode ?? DBNull.Value;
            row["Status"] = record.Status;
            row["RiskScore"] = (object?)record.RiskScore ?? DBNull.Value;
            row["LastAdverseMediaAt"] = (object?)record.LastAdverseMediaAt ?? DBNull.Value;
            row["ModifiedAt"] = record.ModifiedAt;
            table.Rows.Add(row);
        }

        return table;
    }

    private class CustomerProfileExport
    {
        public int CustomerId { get; set; }
        public string CustomerNumber { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address1 { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? ZipCode { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? RiskScore { get; set; }
        public DateTime? LastAdverseMediaAt { get; set; }
        public DateTime ModifiedAt { get; set; }
    }
}

