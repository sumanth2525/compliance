namespace ComplianceApi.Models;

public class AdverseMediaEvent
{
    public long EventId { get; set; }
    public string ExternalEventId { get; set; } = string.Empty;
    public string CustomerNumber { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string? Headline { get; set; }
    public string? Source { get; set; }
    public DateTime? EventDate { get; set; }
    public string? RawPayload { get; set; }
    public DateTime ReceivedAt { get; set; }
}

public class AdverseMediaEventDto
{
    public string ExternalEventId { get; set; } = string.Empty;
    public string CustomerNumber { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string? Headline { get; set; }
    public string? Source { get; set; }
    public DateTime? EventDate { get; set; }
    public Dictionary<string, object>? Payload { get; set; }
}

