using System.ComponentModel.DataAnnotations;
using CitizenTracker.Web.Data;
using CitizenTracker.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace CitizenTracker.Web.Services;

// All business rules live here, not in the Razor Pages.
// Pages only collect input, call this service and display the result.
public class RequestService : IRequestService
{
    private readonly AppDbContext _db;

    // Dependency injection passes in the AppDbContext for the current web request.
    public RequestService(AppDbContext db)
    {
        _db = db;
    }

    // SR-{year}-{Id padded to 5 digits}, e.g. SR-2026-00042.
    // Ids are unique, so references are unique. Past 99999 it simply gets a 6th digit.
    public static string FormatReference(int year, int id) => $"SR-{year}-{id:D5}";

    public async Task<ServiceResult<ServiceRequest>> CreateAsync(NewRequestInput input, string? citizenUserId)
    {
        // The page already checked this, but the service never trusts its caller.
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, validateAllProperties: true))
        {
            return ServiceResult<ServiceRequest>.Fail(errors[0].ErrorMessage ?? "The request is not valid.");
        }

        var now = DateTime.UtcNow;
        var request = new ServiceRequest
        {
            // A temporary, unique placeholder. The real reference needs the Id, which only exists after the insert.
            ReferenceNumber = "TMP-" + Guid.NewGuid().ToString("N")[..16],
            CitizenName = input.CitizenName.Trim(),
            CitizenPhone = input.CitizenPhone.Trim(),
            CitizenEmail = string.IsNullOrWhiteSpace(input.CitizenEmail) ? null : input.CitizenEmail.Trim(),
            CitizenUserId = citizenUserId,
            Category = input.Category!.Value,
            Description = input.Description.Trim(),
            Location = input.Location.Trim(),
            Ward = input.Ward,
            Status = RequestStatus.Submitted,
            CreatedAt = now,
            UpdatedAt = now,
        };

        // The first audit row: from nothing to Submitted.
        request.History.Add(new StatusHistory
        {
            FromStatus = null,
            ToStatus = RequestStatus.Submitted,
            ChangedBy = "Citizen",
            ChangedAt = now,
            Note = "Request submitted.",
        });

        // Two saves are needed (insert to get the Id, then set the reference),
        // so wrap them in one transaction: if the second save fails, the first is rolled back too.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        _db.ServiceRequests.Add(request);
        await _db.SaveChangesAsync();

        request.ReferenceNumber = FormatReference(SaTime.FromUtc(request.CreatedAt).Year, request.Id);
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();

        return ServiceResult<ServiceRequest>.Ok(request);
    }

    public async Task<ServiceRequest?> GetByReferenceAsync(string referenceNumber)
    {
        // " sr-2026-00042 " should still find SR-2026-00042.
        var cleaned = referenceNumber.Trim().ToUpperInvariant();

        // AsNoTracking: a fresh read from the database every time, nothing reused from memory.
        // This page only displays data, so EF doesn't need to watch the objects for changes.
        return await _db.ServiceRequests
            .AsNoTracking()
            .Include(r => r.History.OrderBy(h => h.ChangedAt).ThenBy(h => h.Id))
            .FirstOrDefaultAsync(r => r.ReferenceNumber == cleaned);
    }

    public async Task<ServiceRequest?> GetByIdAsync(int id)
    {
        return await _db.ServiceRequests
            .AsNoTracking()
            .Include(r => r.History.OrderBy(h => h.ChangedAt).ThenBy(h => h.Id))
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<ServiceRequest>> SearchAsync(RequestStatus? status, RequestCategory? category, string? reference)
    {
        // Start with every request and add a Where clause only for the filters that were filled in.
        // Nothing runs on the database until ToListAsync.
        var query = _db.ServiceRequests.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (category.HasValue)
        {
            query = query.Where(r => r.Category == category.Value);
        }

        if (!string.IsNullOrWhiteSpace(reference))
        {
            var cleaned = reference.Trim().ToUpperInvariant();
            query = query.Where(r => r.ReferenceNumber.Contains(cleaned));
        }

        return await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public async Task<List<ServiceRequest>> GetForCitizenAsync(string citizenUserId)
    {
        return await _db.ServiceRequests
            .AsNoTracking()
            .Where(r => r.CitizenUserId == citizenUserId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<Dictionary<RequestStatus, int>> CountByStatusAsync()
    {
        // One query: SELECT Status, COUNT(*) ... GROUP BY Status
        var counts = await _db.ServiceRequests
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        // Start every status at 0, so a status with no requests still shows on the dashboard.
        var result = Enum.GetValues<RequestStatus>().ToDictionary(s => s, s => 0);
        foreach (var c in counts)
        {
            result[c.Status] = c.Count;
        }

        return result;
    }

    public async Task<ServiceResult> UpdateStatusAsync(int id, RequestStatus newStatus, string changedBy, string? assignedTo, string? note)
    {
        var request = await _db.ServiceRequests.FirstOrDefaultAsync(r => r.Id == id);
        if (request == null)
        {
            return ServiceResult.Fail("That request does not exist.");
        }

        // Check every rule BEFORE changing anything, so a failed update leaves the request untouched.
        if (string.IsNullOrWhiteSpace(changedBy))
        {
            return ServiceResult.Fail("We need to know who is making this change.");
        }

        if (!StatusRules.CanMove(request.Status, newStatus))
        {
            if (request.Status == RequestStatus.Resolved)
            {
                return ServiceResult.Fail("This request is already resolved and can't be changed.");
            }

            var allowed = StatusRules.GetNextStatus(request.Status)!.Value;
            return ServiceResult.Fail(
                $"A request that is {request.Status.GetDisplayName()} can only move to {allowed.GetDisplayName()}, " +
                $"not to {newStatus.GetDisplayName()}. Steps can't be skipped or reversed.");
        }

        if (newStatus == RequestStatus.Assigned && string.IsNullOrWhiteSpace(assignedTo))
        {
            return ServiceResult.Fail("Enter the team or person this request is assigned to.");
        }

        if (newStatus == RequestStatus.Resolved && string.IsNullOrWhiteSpace(note))
        {
            return ServiceResult.Fail("Add a note explaining how the problem was fixed.");
        }

        if (assignedTo != null && assignedTo.Trim().Length > 100)
        {
            return ServiceResult.Fail("\"Assign to\" can be at most 100 characters.");
        }

        if (note != null && note.Trim().Length > 500)
        {
            return ServiceResult.Fail("The note can be at most 500 characters.");
        }

        var now = DateTime.UtcNow;
        var oldStatus = request.Status;

        request.Status = newStatus;
        request.UpdatedAt = now;
        if (newStatus == RequestStatus.Assigned)
        {
            request.AssignedTo = assignedTo!.Trim();
        }

        _db.StatusHistory.Add(new StatusHistory
        {
            ServiceRequestId = request.Id,
            FromStatus = oldStatus,
            ToStatus = newStatus,
            ChangedBy = changedBy.Trim(),
            ChangedAt = now,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
        });

        // ONE SaveChangesAsync for both changes. EF Core wraps it in a single database transaction:
        // the status update and the history row are saved together, or (if anything fails) neither is.
        // So the audit trail can never disagree with the current status.
        await _db.SaveChangesAsync();

        return ServiceResult.Ok();
    }
}
