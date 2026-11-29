using CitizenTracker.Web.Models;

namespace CitizenTracker.Web.Services;

// Pages depend on this interface, not on RequestService directly.
// Program.cs tells dependency injection which class to hand out for it.
public interface IRequestService
{
    Task<ServiceResult<ServiceRequest>> CreateAsync(NewRequestInput input, string? citizenUserId);

    // Includes history, oldest first.
    Task<ServiceRequest?> GetByReferenceAsync(string referenceNumber);

    // Includes history, oldest first.
    Task<ServiceRequest?> GetByIdAsync(int id);

    // Newest first. Any filter left null is ignored.
    Task<List<ServiceRequest>> SearchAsync(RequestStatus? status, RequestCategory? category, string? reference);

    // Newest first: the requests one citizen has reported.
    Task<List<ServiceRequest>> GetForCitizenAsync(string citizenUserId);

    // Every status appears in the result, with 0 if no requests have it.
    Task<Dictionary<RequestStatus, int>> CountByStatusAsync();

    Task<ServiceResult> UpdateStatusAsync(int id, RequestStatus newStatus, string changedBy, string? assignedTo, string? note);
}
