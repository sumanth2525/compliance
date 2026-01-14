namespace ComplianceApi.Models;

public class CustomerProfile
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
    public string Status { get; set; } = "Active";
    public int? RiskScore { get; set; }
    public DateTime? LastAdverseMediaAt { get; set; }
    public DateTime ModifiedAt { get; set; }
}

