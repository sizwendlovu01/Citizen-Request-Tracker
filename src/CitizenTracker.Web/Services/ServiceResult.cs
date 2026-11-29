namespace CitizenTracker.Web.Services;

// Expected rule failures (e.g. "you can't skip a step") are normal outcomes, not crashes,
// so the service returns them in this object instead of throwing exceptions.
// The page checks Success and shows ErrorMessage to the user.
public class ServiceResult
{
    public bool Success { get; protected init; }
    public string? ErrorMessage { get; protected init; }

    public static ServiceResult Ok() => new() { Success = true };

    public static ServiceResult Fail(string message) => new() { Success = false, ErrorMessage = message };
}

// Same idea, but a successful result also carries a value (e.g. the newly created request).
public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; private init; }

    public static ServiceResult<T> Ok(T value) => new() { Success = true, Value = value };

    public static new ServiceResult<T> Fail(string message) => new() { Success = false, ErrorMessage = message };
}
