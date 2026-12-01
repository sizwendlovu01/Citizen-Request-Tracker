using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CitizenTracker.Web.Pages.Report;

public class ConfirmationModel : PageModel
{
    private readonly IRequestService _requests;
    private readonly UserManager<AppUser> _userManager;

    public ConfirmationModel(IRequestService requests, UserManager<AppUser> userManager)
    {
        _requests = requests;
        _userManager = userManager;
    }

    // Read from the URL: /Report/Confirmation?ref=SR-2026-00042
    [BindProperty(SupportsGet = true, Name = "ref")]
    public string? Ref { get; set; }

    public string ReferenceNumber { get; private set; } = "";

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrWhiteSpace(Ref))
        {
            return RedirectToPage("/MyRequests/Index");
        }

        // Only confirm a request that exists and belongs to the logged-in citizen.
        var request = await _requests.GetByReferenceAsync(Ref);
        if (request == null || request.CitizenUserId != _userManager.GetUserId(User))
        {
            return NotFound();
        }

        ReferenceNumber = request.ReferenceNumber;
        return Page();
    }
}
