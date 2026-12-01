using System.ComponentModel.DataAnnotations;
using CitizenTracker.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CitizenTracker.Web.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<AppUser> _signInManager;
    private readonly UserManager<AppUser> _userManager;

    public LoginModel(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [BindProperty]
    public LoginInput Input { get; set; } = new();

    // When someone opens a protected page while logged out, Identity sends them here
    // with ?ReturnUrl=/the/page, so we can send them back after they log in.
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public class LoginInput
    {
        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Please enter your password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = "";
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim();
        var result = await _signInManager.PasswordSignInAsync(email, Input.Password, isPersistent: false, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Please wait a few minutes and try again.");
            return Page();
        }

        if (!result.Succeeded)
        {
            // The same message whether the email or the password is wrong,
            // so the page doesn't reveal which emails have accounts.
            ModelState.AddModelError(string.Empty, "The email or password is incorrect.");
            return Page();
        }

        // Only follow a return URL on this site, so a crafted link can't send people elsewhere after login.
        if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
        {
            return LocalRedirect(ReturnUrl);
        }

        // The login cookie only takes effect on the next request, so look up the role directly.
        var user = await _userManager.FindByEmailAsync(email);
        if (user != null && await _userManager.IsInRoleAsync(user, Roles.Staff))
        {
            return RedirectToPage("/Staff/Index");
        }

        return RedirectToPage("/MyRequests/Index");
    }
}
