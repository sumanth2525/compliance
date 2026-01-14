namespace ComplianceApi.Models;

public class EtlRunLog
{
    public long RunId { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public int RowsRead { get; set; }
    public int RowsStaged { get; set; }
    public int RowsMerged { get; set; }
    public string? ErrorMessage { get; set; }
}

