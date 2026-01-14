namespace ComplianceApi.Models;

public class IngestionLog
{
    public long IngestId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public string Mode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int EventsReceived { get; set; }
    public int EventsInserted { get; set; }
    public int CustomersUpserted { get; set; }
    public string? ErrorMessage { get; set; }
}

