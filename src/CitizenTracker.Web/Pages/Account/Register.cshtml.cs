using System.ComponentModel.DataAnnotations;
using CitizenTracker.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CitizenTracker.Web.Pages.Account;

public class RegisterModel : PageModel
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IConfiguration _configuration;

    public RegisterModel(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, IConfiguration configuration)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
    }

    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    public class RegisterInput
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(254)]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [RegularExpression(@"^0\d{9}$", ErrorMessage = "Enter 10 digits starting with 0, for example 0820000001.")]
        [Display(Name = "Cellphone number (optional)")]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Please choose a password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "The password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Please type the password again.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The two passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = "";

        [Display(Name = "I work for the municipality (staff account)")]
        public bool IsStaff { get; set; }

        [Display(Name = "Staff sign-up code")]
        public string? StaffCode { get; set; }
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Staff can see citizens' phone numbers and change requests, so nobody may make a staff
        // account without the sign-up code the municipality gives its employees.
        if (Input.IsStaff)
        {
            var expectedCode = _configuration["Staff:SignUpCode"];
            if (string.IsNullOrEmpty(expectedCode) || Input.StaffCode?.Trim() != expectedCode)
            {
                ModelState.AddModelError("Input.StaffCode", "That staff sign-up code is not correct.");
            }
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim();
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = Input.FullName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(Input.Phone) ? null : Input.Phone.Trim(),
        };

        // Identity hashes the password. The plain password is never stored.
        var result = await _userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            // e.g. "Email is already taken" or "Passwords must have at least one uppercase letter".
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        await _userManager.AddToRoleAsync(user, Input.IsStaff ? Roles.Staff : Roles.Citizen);
        await _signInManager.SignInAsync(user, isPersistent: false);

        return Input.IsStaff ? RedirectToPage("/Staff/Index") : RedirectToPage("/MyRequests/Index");
    }
}
