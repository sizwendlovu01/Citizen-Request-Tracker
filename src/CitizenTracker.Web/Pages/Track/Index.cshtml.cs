using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CitizenTracker.Web.Pages.Track;

// Public page: anyone with a reference number can track a request, no login needed.
// NoStore tells the browser (and any proxy) never to keep a cached copy of this page,
// so a refresh always asks the server, which always reads the database (AsNoTracking).
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class IndexModel : PageModel
{
    private readonly IRequestService _requests;

    public IndexModel(IRequestService requests)
    {
        _requests = requests;
    }

    // Read from the URL: /Track?ref=SR-2026-00042
    [BindProperty(SupportsGet = true, Name = "ref")]
    public string? Ref { get; set; }

    public PublicRequestView? Found { get; private set; }

    public bool Searched => !string.IsNullOrWhiteSpace(Ref);

    public async Task OnGetAsync()
    {
        if (!Searched)
        {
            return;
        }

        var request = await _requests.GetByReferenceAsync(Ref!);
        if (request == null)
        {
            return;
        }

        // Privacy (POPIA): copy ONLY the fields that are safe for the public into a separate object.
        // The citizen's name, phone number, email and the staff names never reach this page's HTML.
        Found = new PublicRequestView(
            request.ReferenceNumber,
            request.Category,
            request.Location,
            request.Status,
            request.CreatedAt,
            request.UpdatedAt,
            request.History.Select(h => new PublicHistoryItem(h.ToStatus, h.ChangedAt, h.Note)).ToList());
    }

    public record PublicRequestView(
        string ReferenceNumber,
        RequestCategory Category,
        string Location,
        RequestStatus Status,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        List<PublicHistoryItem> History);

    public record PublicHistoryItem(RequestStatus Status, DateTime ChangedAt, string? Note);
}
