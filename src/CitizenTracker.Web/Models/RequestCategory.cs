using System.ComponentModel.DataAnnotations;

namespace CitizenTracker.Web.Models;

// A small, fixed list, so it is an enum column on ServiceRequest rather than its own table.
// If admins ever needed to add or rename categories without a code change,
// this would become a Category table with a foreign key from ServiceRequest.
public enum RequestCategory
{
    Pothole,

    [Display(Name = "Water leak")]
    WaterLeak,

    [Display(Name = "Broken streetlight")]
    BrokenStreetlight,

    [Display(Name = "Power outage")]
    PowerOutage,

    [Display(Name = "Refuse not collected")]
    RefuseNotCollected,

    Other
}
