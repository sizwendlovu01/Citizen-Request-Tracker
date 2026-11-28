using System.ComponentModel.DataAnnotations;

namespace CitizenTracker.Web.Models;

// One row per status change: the audit trail.
// Rows are only ever added. Nothing in the app edits or deletes them.
public class StatusHistory
{
    public int Id { get; set; }

    public int ServiceRequestId { get; set; }
    public ServiceRequest? ServiceRequest { get; set; }

    // Null on the first row, when the request is created.
    public RequestStatus? FromStatus { get; set; }

    public RequestStatus ToStatus { get; set; }

    [MaxLength(100)]
    public string ChangedBy { get; set; } = "";

    public DateTime ChangedAt { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }
}
