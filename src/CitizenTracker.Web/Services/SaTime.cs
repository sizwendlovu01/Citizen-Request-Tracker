namespace CitizenTracker.Web.Services;

// The database stores UTC. People in South Africa read SAST, which is always UTC+2
// (no daylight saving), so a fixed 2-hour offset is correct and simple.
public static class SaTime
{
    public static DateTime FromUtc(DateTime utc)
    {
        // SQLite hands dates back without a "kind", so state that this value is UTC first.
        return DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(2);
    }

    public static string Format(DateTime utc)
    {
        return FromUtc(utc).ToString("d MMM yyyy, HH:mm");
    }

    public static string FormatDate(DateTime utc)
    {
        return FromUtc(utc).ToString("d MMM yyyy");
    }
}
