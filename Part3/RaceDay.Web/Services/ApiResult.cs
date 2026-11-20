namespace RaceDay.Web.Services;

/// <summary>Outcome of an API call. <see cref="Error"/> is always a message that is safe to show to a user.</summary>
public class ApiResult
{
    public int Status { get; init; }
    public string? Error { get; init; }
    public bool Ok => Error is null;
    public bool Unavailable => Status == 0;
    public bool Conflict => Status == 409;

    public static ApiResult Success(int status = 200) => new() { Status = status };
    public static ApiResult Failure(int status, string error) => new() { Status = status, Error = error };
}

public sealed class ApiResult<T> : ApiResult
{
    public T Value { get; init; } = default!;

    public static ApiResult<T> Success(T value, int status = 200) => new() { Status = status, Value = value };
    public new static ApiResult<T> Failure(int status, string error) => new() { Status = status, Error = error };
    public static ApiResult<T> From(ApiResult failed) => Failure(failed.Status, failed.Error ?? "Something went wrong.");
}

/// <summary>Raised when the API says the session is gone; a global filter returns the user to the login page.</summary>
public sealed class ApiSessionExpiredException : Exception
{
    public ApiSessionExpiredException() : base("The API session has ended.") { }
}
