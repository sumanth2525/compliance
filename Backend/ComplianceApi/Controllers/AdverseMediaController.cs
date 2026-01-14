using Microsoft.AspNetCore.Mvc;
using ComplianceApi.Models;
using ComplianceApi.Services;

namespace ComplianceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdverseMediaController : ControllerBase
{
    private readonly IAdverseMediaIngestionService _ingestionService;
    private readonly ILogger<AdverseMediaController> _logger;

    public AdverseMediaController(
        IAdverseMediaIngestionService ingestionService,
        ILogger<AdverseMediaController> logger)
    {
        _ingestionService = ingestionService;
        _logger = logger;
    }

    /// <summary>
    /// Webhook endpoint to receive adverse media events from external API
    /// </summary>
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook([FromBody] AdverseMediaEventDto eventDto)
    {
        try
        {
            if (eventDto == null || string.IsNullOrEmpty(eventDto.ExternalEventId))
            {
                return BadRequest(new { error = "Invalid event payload" });
            }

            var result = await _ingestionService.ProcessWebhookEventAsync(eventDto);

            return Ok(new
            {
                inserted = result.EventsInserted > 0,
                eventsInserted = result.EventsInserted,
                customersUpserted = result.CustomersUpserted
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing webhook");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Poll external API for new adverse media events
    /// </summary>
    [HttpPost("poll")]
    public async Task<IActionResult> Poll()
    {
        try
        {
            var result = await _ingestionService.PollExternalApiAsync();

            if (!result.Success)
            {
                return StatusCode(500, new { error = result.ErrorMessage });
            }

            return Ok(new
            {
                eventsReceived = result.EventsInserted,
                eventsInserted = result.EventsInserted,
                customersUpserted = result.CustomersUpserted
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error polling external API");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

