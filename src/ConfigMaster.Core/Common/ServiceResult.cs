namespace ConfigMaster.Core.Common;

/// <summary>
/// Machine-readable reason for a service failure. Controllers translate these
/// into the appropriate HTTP response or ModelState error.
/// </summary>
public enum ServiceError
{
    None = 0,
    NotFound,
    Validation,
    Conflict,
    Forbidden
}

/// <summary>
/// Shared shape of success/failure results so controllers can handle both
/// <see cref="ServiceResult"/> and <see cref="ServiceResult{T}"/> uniformly.
/// </summary>
public abstract record ServiceResultBase(bool Succeeded, string? Error, ServiceError ErrorType);

public sealed record ServiceResult(bool Succeeded, string? Error, ServiceError ErrorType)
    : ServiceResultBase(Succeeded, Error, ErrorType)
{
    public static ServiceResult Success() => new(true, null, ServiceError.None);

    public static ServiceResult Failure(ServiceError errorType, string error) =>
        new(false, error, errorType);
}

public sealed record ServiceResult<T>(bool Succeeded, T? Value, string? Error, ServiceError ErrorType)
    : ServiceResultBase(Succeeded, Error, ErrorType)
{
    public static ServiceResult<T> Success(T value) =>
        new(true, value, null, ServiceError.None);

    public static ServiceResult<T> Failure(ServiceError errorType, string error) =>
        new(false, default, error, errorType);
}
