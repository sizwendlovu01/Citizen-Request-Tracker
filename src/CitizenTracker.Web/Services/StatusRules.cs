using CitizenTracker.Web.Models;

namespace CitizenTracker.Web.Services;

// The single place that defines the workflow: Submitted -> Assigned -> InProgress -> Resolved.
// Each status has exactly one allowed next status. Resolved has none, so it is final.
public static class StatusRules
{
    private static readonly Dictionary<RequestStatus, RequestStatus> NextStep = new()
    {
        { RequestStatus.Submitted, RequestStatus.Assigned },
        { RequestStatus.Assigned, RequestStatus.InProgress },
        { RequestStatus.InProgress, RequestStatus.Resolved },
    };

    // True only when "to" is the very next step after "from".
    // Skipping a step, going backwards, staying the same or changing a resolved request all return false.
    public static bool CanMove(RequestStatus from, RequestStatus to)
    {
        return NextStep.TryGetValue(from, out var next) && next == to;
    }

    // The status a request can move to next, or null if it is Resolved.
    public static RequestStatus? GetNextStatus(RequestStatus current)
    {
        return NextStep.TryGetValue(current, out var next) ? next : null;
    }
}
