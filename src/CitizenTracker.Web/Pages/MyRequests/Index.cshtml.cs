using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CitizenTracker.Web.Pages.MyRequests;

// Only citizens can open this page (see AuthorizeFolder("/MyRequests") in Program.cs).
public class IndexModel : PageModel
{
    private readonly IRequestService _requests;
    private readonly UserManager<AppUser> _userManager;

    public IndexModel(IRequestService requests, UserManager<AppUser> userManager)
    {
        _requests = requests;
        _userManager = userManager;
    }

    public List<ServiceRequest> Requests { get; private set; } = new();

    public async Task OnGetAsync()
    {
        // GetUserId reads the id from the login cookie. A citizen only ever sees their own requests.
        var userId = _userManager.GetUserId(User);
        if (userId != null)
        {
            Requests = await _requests.GetForCitizenAsync(userId);
        }
    }
}
