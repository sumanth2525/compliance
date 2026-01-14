using Microsoft.EntityFrameworkCore;
using ComplianceApi.Data;
using ComplianceApi.Models;
using System.Text.Json;

namespace ComplianceApi.Services;

public interface IAdverseMediaIngestionService
{
    Task<IngestionResult> ProcessWebhookEventAsync(AdverseMediaEventDto eventDto);
    Task<IngestionResult> PollExternalApiAsync();
}

public class IngestionResult
{
    public bool Success { get; set; }
    public int EventsInserted { get; set; }
    public int CustomersUpserted { get; set; }
    public string? ErrorMessage { get; set; }
}

public class AdverseMediaIngestionService : IAdverseMediaIngestionService
{
    private readonly AlphaDbContext _context;
    private readonly ILogger<AdverseMediaIngestionService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public AdverseMediaIngestionService(
        AlphaDbContext context,
        ILogger<AdverseMediaIngestionService> logger,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<IngestionResult> ProcessWebhookEventAsync(AdverseMediaEventDto eventDto)
    {
        var log = new IngestionLog
        {
            StartedAt = DateTime.UtcNow,
            Mode = "WEBHOOK",
            Status = "RUNNING",
            EventsReceived = 1
        };

        try
        {
            _context.IngestionLogs.Add(log);
            await _context.SaveChangesAsync();

            var result = await ProcessEventAsync(eventDto);

            log.EndedAt = DateTime.UtcNow;
            log.Status = result.Success ? "SUCCESS" : "FAILED";
            log.EventsInserted = result.EventsInserted;
            log.CustomersUpserted = result.CustomersUpserted;
            log.ErrorMessage = result.ErrorMessage;

            await _context.SaveChangesAsync();

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing webhook event");
            log.EndedAt = DateTime.UtcNow;
            log.Status = "FAILED";
            log.ErrorMessage = ex.Message;
            await _context.SaveChangesAsync();

            return new IngestionResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<IngestionResult> PollExternalApiAsync()
    {
        var log = new IngestionLog
        {
            StartedAt = DateTime.UtcNow,
            Mode = "POLL",
            Status = "RUNNING"
        };

        try
        {
            _context.IngestionLogs.Add(log);
            await _context.SaveChangesAsync();

            var apiUrl = _configuration["ExternalApi:AdverseMediaApiUrl"];
            var apiKey = _configuration["ExternalApi:ApiKey"];

            if (string.IsNullOrEmpty(apiUrl))
            {
                throw new InvalidOperationException("ExternalApi:AdverseMediaApiUrl not configured");
            }

            // Get last poll time (simplified - in production, store in config table)
            var lastPoll = await _context.IngestionLogs
                .Where(l => l.Mode == "POLL" && l.Status == "SUCCESS")
                .OrderByDescending(l => l.StartedAt)
                .FirstOrDefaultAsync();

            var since = lastPoll?.StartedAt ?? DateTime.UtcNow.AddDays(-30);

            var httpClient = _httpClientFactory.CreateClient();
            if (!string.IsNullOrEmpty(apiKey))
            {
                httpClient.DefaultRequestHeaders.Add("X-API-Key", apiKey);
            }

            var response = await httpClient.GetAsync($"{apiUrl}?since={since:yyyy-MM-ddTHH:mm:ssZ}");

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"External API returned {response.StatusCode}");
            }

            var content = await response.Content.ReadAsStringAsync();
            var events = JsonSerializer.Deserialize<List<AdverseMediaEventDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<AdverseMediaEventDto>();

            log.EventsReceived = events.Count;

            int eventsInserted = 0;
            int customersUpserted = 0;

            foreach (var eventDto in events)
            {
                var result = await ProcessEventAsync(eventDto);
                eventsInserted += result.EventsInserted;
                customersUpserted += result.CustomersUpserted;
            }

            log.EndedAt = DateTime.UtcNow;
            log.Status = "SUCCESS";
            log.EventsInserted = eventsInserted;
            log.CustomersUpserted = customersUpserted;

            await _context.SaveChangesAsync();

            return new IngestionResult
            {
                Success = true,
                EventsInserted = eventsInserted,
                CustomersUpserted = customersUpserted
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error polling external API");
            log.EndedAt = DateTime.UtcNow;
            log.Status = "FAILED";
            log.ErrorMessage = ex.Message;
            await _context.SaveChangesAsync();

            return new IngestionResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private async Task<IngestionResult> ProcessEventAsync(AdverseMediaEventDto eventDto)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            // Check if event already exists (idempotency)
            var existingEvent = await _context.AdverseMediaEvents
                .FirstOrDefaultAsync(e => e.ExternalEventId == eventDto.ExternalEventId);

            int eventsInserted = 0;
            int customersUpserted = 0;

            if (existingEvent == null)
            {
                // Insert new event
                var adverseEvent = new AdverseMediaEvent
                {
                    ExternalEventId = eventDto.ExternalEventId,
                    CustomerNumber = eventDto.CustomerNumber,
                    EventType = eventDto.EventType,
                    Severity = eventDto.Severity,
                    Headline = eventDto.Headline,
                    Source = eventDto.Source,
                    EventDate = eventDto.EventDate,
                    RawPayload = eventDto.Payload != null ? JsonSerializer.Serialize(eventDto.Payload) : null,
                    ReceivedAt = DateTime.UtcNow
                };

                _context.AdverseMediaEvents.Add(adverseEvent);
                eventsInserted = 1;
            }

            // Upsert customer profile
            var customer = await _context.CustomerProfiles
                .FirstOrDefaultAsync(c => c.CustomerNumber == eventDto.CustomerNumber);

            if (customer == null)
            {
                // Create new customer profile
                customer = new CustomerProfile
                {
                    CustomerNumber = eventDto.CustomerNumber,
                    FirstName = ExtractFirstName(eventDto),
                    LastName = ExtractLastName(eventDto),
                    Email = ExtractEmail(eventDto),
                    Status = "Review", // Set to Review when adverse media is detected
                    LastAdverseMediaAt = eventDto.EventDate ?? DateTime.UtcNow,
                    ModifiedAt = DateTime.UtcNow
                };
                _context.CustomerProfiles.Add(customer);
                customersUpserted = 1;
            }
            else
            {
                // Update existing customer
                customer.Status = "Review";
                customer.LastAdverseMediaAt = eventDto.EventDate ?? DateTime.UtcNow;
                customer.ModifiedAt = DateTime.UtcNow;
                
                // Update risk score based on severity
                if (eventDto.Severity == "High")
                    customer.RiskScore = Math.Max(customer.RiskScore ?? 0, 90);
                else if (eventDto.Severity == "Medium")
                    customer.RiskScore = Math.Max(customer.RiskScore ?? 0, 70);
                else if (eventDto.Severity == "Low")
                    customer.RiskScore = Math.Max(customer.RiskScore ?? 0, 50);

                if (customersUpserted == 0)
                    customersUpserted = 1;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new IngestionResult
            {
                Success = true,
                EventsInserted = eventsInserted,
                CustomersUpserted = customersUpserted
            };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error processing event {ExternalEventId}", eventDto.ExternalEventId);
            throw;
        }
    }

    private string ExtractFirstName(AdverseMediaEventDto eventDto)
    {
        // In production, extract from payload or use default
        return eventDto.Payload?.TryGetValue("FirstName", out var fn) == true 
            ? fn?.ToString() ?? "Unknown" 
            : "Unknown";
    }

    private string ExtractLastName(AdverseMediaEventDto eventDto)
    {
        return eventDto.Payload?.TryGetValue("LastName", out var ln) == true 
            ? ln?.ToString() ?? "Unknown" 
            : "Unknown";
    }

    private string? ExtractEmail(AdverseMediaEventDto eventDto)
    {
        return eventDto.Payload?.TryGetValue("Email", out var email) == true 
            ? email?.ToString() 
            : null;
    }
}

