using Microsoft.AspNetCore.Mvc;
using ComplianceApi.Services;

namespace ComplianceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DatagenController : ControllerBase
{
    private readonly IDatagenService _datagenService;
    private readonly ILogger<DatagenController> _logger;

    public DatagenController(IDatagenService datagenService, ILogger<DatagenController> logger)
    {
        _datagenService = datagenService;
        _logger = logger;
    }

    /// <summary>
    /// Run ETL sync from Alpha to Beta for Customer Profiles
    /// </summary>
    [HttpPost("run-customerprofiles")]
    public async Task<IActionResult> RunCustomerProfilesSync()
    {
        try
        {
            var result = await _datagenService.RunCustomerProfilesSyncAsync();

            if (!result.Success)
            {
                return StatusCode(500, new
                {
                    success = false,
                    error = result.ErrorMessage,
                    runId = result.RunId
                });
            }

            return Ok(new
            {
                success = true,
                runId = result.RunId,
                rowsRead = result.RowsRead,
                rowsStaged = result.RowsStaged,
                rowsMerged = result.RowsMerged
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running ETL sync");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get ETL run history
    /// </summary>
    [HttpGet("runs")]
    public async Task<ActionResult> GetRunHistory()
    {
        try
        {
            var runs = await _datagenService.GetRunHistoryAsync();
            return Ok(runs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting run history");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

