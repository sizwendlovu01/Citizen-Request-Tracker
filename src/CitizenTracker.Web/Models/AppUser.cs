using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CitizenTracker.Web.Models;

// IdentityUser already has Email, PhoneNumber and a hashed password.
// We only add the person's full name.
public class AppUser : IdentityUser
{
    [MaxLength(100)]
    public string FullName { get; set; } = "";
}
