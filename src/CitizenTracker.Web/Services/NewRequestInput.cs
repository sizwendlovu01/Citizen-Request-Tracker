using System.ComponentModel.DataAnnotations;
using CitizenTracker.Web.Models;

namespace CitizenTracker.Web.Services;

// What a citizen types into the "Report a problem" form.
// The attributes are checked on the server by ModelState.IsValid in the page,
// and checked again inside RequestService.CreateAsync.
public class NewRequestInput
{
    [Required(ErrorMessage = "Please enter your name.")]
    [StringLength(100, ErrorMessage = "Your name can be at most 100 characters.")]
    [Display(Name = "Your name")]
    public string CitizenName { get; set; } = "";

    // South African mobile number: 10 digits starting with 0.
    [Required(ErrorMessage = "Please enter your cellphone number.")]
    [RegularExpression(@"^0\d{9}$", ErrorMessage = "Enter 10 digits starting with 0, for example 0820000001.")]
    [Display(Name = "Cellphone number")]
    public string CitizenPhone { get; set; } = "";

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(254)]
    [Display(Name = "Email (optional)")]
    public string? CitizenEmail { get; set; }

    // Nullable so that "no choice made" can be detected and rejected by [Required].
    [Required(ErrorMessage = "Please choose a category.")]
    [Display(Name = "Category")]
    public RequestCategory? Category { get; set; }

    [Required(ErrorMessage = "Please enter where the problem is.")]
    [StringLength(200, ErrorMessage = "The location can be at most 200 characters.")]
    [Display(Name = "Location (street address or landmark)")]
    public string Location { get; set; } = "";

    [Range(1, 200, ErrorMessage = "The ward number must be between 1 and 200.")]
    [Display(Name = "Ward number (optional)")]
    public int? Ward { get; set; }

    [Required(ErrorMessage = "Please describe the problem.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "The description must be between 10 and 1000 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = "";
}
