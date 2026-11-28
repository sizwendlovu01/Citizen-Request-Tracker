using System.ComponentModel.DataAnnotations;

namespace CitizenTracker.Web.Models;

public class ServiceRequest
{
    public int Id { get; set; }

    // e.g. SR-2026-00042. Built from Id after the first insert (see RequestService.CreateAsync).
    [MaxLength(20)]
    public string ReferenceNumber { get; set; } = "";

    [MaxLength(100)]
    public string CitizenName { get; set; } = "";

    [MaxLength(10)]
    public string CitizenPhone { get; set; } = "";

    [MaxLength(254)]
    public string? CitizenEmail { get; set; }

    // The account that reported it. Null for seeded demo requests from fictional citizens without accounts.
    public string? CitizenUserId { get; set; }
    public AppUser? CitizenUser { get; set; }

    public RequestCategory Category { get; set; }

    [MaxLength(1000)]
    public string Description { get; set; } = "";

    [MaxLength(200)]
    public string Location { get; set; } = "";

    public int? Ward { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Submitted;

    [MaxLength(100)]
    public string? AssignedTo { get; set; }

    // Always stored in UTC. Pages convert to South African time with SaTime.
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<StatusHistory> History { get; set; } = new();
}
