using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace CitizenTracker.Web.Models;

public static class EnumDisplay
{
    // Reads the [Display(Name = "...")] attribute, so the page shows "Water leak" instead of "WaterLeak".
    // Values without the attribute just use their own name.
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        var display = member?.GetCustomAttribute<DisplayAttribute>();
        return display?.GetName() ?? value.ToString();
    }
}
