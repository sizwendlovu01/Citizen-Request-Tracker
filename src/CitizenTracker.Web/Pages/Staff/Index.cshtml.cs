using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CitizenTracker.Web.Pages.Staff;

// Only staff can open this page (see AuthorizeFolder("/Staff") in Program.cs).
public class IndexModel : PageModel
{
    private readonly IRequestService _requests;

    public IndexModel(IRequestService requests)
    {
        _requests = requests;
    }

    // The filters come from the URL (a GET form), e.g. /Staff?Status=Assigned&Category=Pothole,
    // so a filtered view can be bookmarked or shared with a colleague.
    [BindProperty(SupportsGet = true)]
    public RequestStatus? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public RequestCategory? Category { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Reference { get; set; }

    public Dictionary<RequestStatus, int> Counts { get; private set; } = new();

    public List<ServiceRequest> Requests { get; private set; } = new();

    public bool IsFiltered => Status.HasValue || Category.HasValue || !string.IsNullOrWhiteSpace(Reference);

    public async Task OnGetAsync()
    {
        Counts = await _requests.CountByStatusAsync();
        Requests = await _requests.SearchAsync(Status, Category, Reference);
    }
}
