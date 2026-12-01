using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CitizenTracker.Web.Pages.Report;

// Only citizens can open this page (see AuthorizeFolder("/Report") in Program.cs).
public class CreateModel : PageModel
{
    private readonly IRequestService _requests;
    private readonly UserManager<AppUser> _userManager;

    public CreateModel(IRequestService requests, UserManager<AppUser> userManager)
    {
        _requests = requests;
        _userManager = userManager;
    }

    [BindProperty]
    public NewRequestInput Input { get; set; } = new();

    public async Task OnGetAsync()
    {
        // Fill in what we already know from the citizen's account, so they don't type it again.
        var user = await _userManager.GetUserAsync(User);
        if (user != null)
        {
            Input.CitizenName = user.FullName;
            Input.CitizenPhone = user.PhoneNumber ?? "";
            Input.CitizenEmail = user.Email;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Server-side validation: the data annotations on NewRequestInput.
        // If anything is wrong, show the form again with the errors next to each field.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _requests.CreateAsync(Input, _userManager.GetUserId(User));
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return Page();
        }

        // Post/Redirect/Get: after a successful POST, redirect to a normal GET page.
        // If the citizen presses refresh on the confirmation page, the browser repeats the
        // harmless GET, not the POST, so the same problem is never reported twice.
        return RedirectToPage("/Report/Confirmation", new { @ref = result.Value!.ReferenceNumber });
    }
}
