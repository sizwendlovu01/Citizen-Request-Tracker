using System.ComponentModel.DataAnnotations;

namespace CitizenTracker.Web.Models;

// The order of these values matters: a request moves through them one step at a time,
// and the progress bar on the tracking page uses this order.
public enum RequestStatus
{
    Submitted,
    Assigned,

    [Display(Name = "In progress")]
    InProgress,

    Resolved
}
