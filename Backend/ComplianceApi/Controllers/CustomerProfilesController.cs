using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ComplianceApi.Data;
using ComplianceApi.Models;

namespace ComplianceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomerProfilesController : ControllerBase
{
    private readonly AlphaDbContext _context;
    private readonly ILogger<CustomerProfilesController> _logger;

    public CustomerProfilesController(AlphaDbContext context, ILogger<CustomerProfilesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Search customer profiles by CustomerNumber, Name, or Email
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CustomerProfile>>> Search([FromQuery] string? search)
    {
        try
        {
            var query = _context.CustomerProfiles.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(c =>
                    c.CustomerNumber.ToLower().Contains(searchLower) ||
                    c.FirstName.ToLower().Contains(searchLower) ||
                    c.LastName.ToLower().Contains(searchLower) ||
                    (c.Email != null && c.Email.ToLower().Contains(searchLower)));
            }

            var profiles = await query
                .OrderBy(c => c.CustomerNumber)
                .Take(100)
                .ToListAsync();

            return Ok(profiles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching customer profiles");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get customer profile details by CustomerNumber
    /// </summary>
    [HttpGet("{customerNumber}")]
    public async Task<ActionResult<CustomerProfile>> GetByCustomerNumber(string customerNumber)
    {
        try
        {
            var profile = await _context.CustomerProfiles
                .FirstOrDefaultAsync(c => c.CustomerNumber == customerNumber);

            if (profile == null)
            {
                return NotFound(new { error = $"Customer profile not found: {customerNumber}" });
            }

            return Ok(profile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting customer profile");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get adverse media events for a customer
    /// </summary>
    [HttpGet("{customerNumber}/adverse-media")]
    public async Task<ActionResult<IEnumerable<AdverseMediaEvent>>> GetAdverseMediaEvents(string customerNumber)
    {
        try
        {
            var events = await _context.AdverseMediaEvents
                .Where(e => e.CustomerNumber == customerNumber)
                .OrderByDescending(e => e.EventDate ?? e.ReceivedAt)
                .ToListAsync();

            return Ok(events);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting adverse media events");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Update customer profile (manual correction)
    /// </summary>
    [HttpPut("{customerNumber}")]
    public async Task<IActionResult> Update(string customerNumber, [FromBody] CustomerProfileUpdateDto updateDto)
    {
        try
        {
            var profile = await _context.CustomerProfiles
                .FirstOrDefaultAsync(c => c.CustomerNumber == customerNumber);

            if (profile == null)
            {
                return NotFound(new { error = $"Customer profile not found: {customerNumber}" });
            }

            // Update allowed fields
            if (updateDto.FirstName != null) profile.FirstName = updateDto.FirstName;
            if (updateDto.LastName != null) profile.LastName = updateDto.LastName;
            if (updateDto.Email != null) profile.Email = updateDto.Email;
            if (updateDto.Phone != null) profile.Phone = updateDto.Phone;
            if (updateDto.Address1 != null) profile.Address1 = updateDto.Address1;
            if (updateDto.City != null) profile.City = updateDto.City;
            if (updateDto.State != null) profile.State = updateDto.State;
            if (updateDto.ZipCode != null) profile.ZipCode = updateDto.ZipCode;
            if (updateDto.Status != null) profile.Status = updateDto.Status;
            if (updateDto.RiskScore.HasValue) profile.RiskScore = updateDto.RiskScore;

            profile.ModifiedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(profile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating customer profile");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

public class CustomerProfileUpdateDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ZipCode { get; set; }
    public string? Status { get; set; }
    public int? RiskScore { get; set; }
}

