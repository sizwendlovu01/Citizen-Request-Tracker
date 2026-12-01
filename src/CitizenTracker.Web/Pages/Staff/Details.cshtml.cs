using System.ComponentModel.DataAnnotations;
using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CitizenTracker.Web.Pages.Staff;

// Only staff can open this page (see AuthorizeFolder("/Staff") in Program.cs).
public class DetailsModel : PageModel
{
    private readonly IRequestService _requests;
    private readonly UserManager<AppUser> _userManager;

    public DetailsModel(IRequestService requests, UserManager<AppUser> userManager)
    {
        _requests = requests;
        _userManager = userManager;
    }

    public ServiceRequest Item { get; private set; } = null!;

    // The only status this request may move to next, or null if it is Resolved.
    public RequestStatus? NextStatus { get; private set; }

    [BindProperty]
    public UpdateInput Input { get; set; } = new();

    // TempData survives one redirect, so the message shows on the page we redirect back to.
    [TempData]
    public string? SuccessMessage { get; set; }

    public string? ErrorMessage { get; private set; }

    public class UpdateInput
    {
        [Required(ErrorMessage = "Choose the new status.")]
        [Display(Name = "New status")]
        public RequestStatus? NewStatus { get; set; }

        [Display(Name = "Assign to (team or person)")]
        public string? AssignedTo { get; set; }

        [Display(Name = "Note")]
        public string? Note { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadAsync(id))
        {
            return NotFound();
        }

        Input.NewStatus = NextStatus;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await LoadAsync(id))
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        // The audit trail records the logged-in staff member's name from their account,
        // so nobody can type someone else's name into the history.
        var staff = await _userManager.GetUserAsync(User);
        var changedBy = staff?.FullName ?? User.Identity?.Name ?? "";

        // The page does not decide whether the move is allowed. The service checks every rule.
        var result = await _requests.UpdateStatusAsync(id, Input.NewStatus!.Value, changedBy, Input.AssignedTo, Input.Note);
        if (!result.Success)
        {
            // Show the rule that failed. Input keeps what the staff member typed.
            ErrorMessage = result.ErrorMessage;
            return Page();
        }

        SuccessMessage = $"Status changed to {Input.NewStatus.Value.GetDisplayName()}.";

        // Post/Redirect/Get again: refreshing after an update won't submit it a second time.
        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(int id)
    {
        var item = await _requests.GetByIdAsync(id);
        if (item == null)
        {
            return false;
        }

        Item = item;
        NextStatus = StatusRules.GetNextStatus(item.Status);
        return true;
    }
}
