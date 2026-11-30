namespace VetApp.Services;

public record ServiceResult(bool Succeeded, string? ErrorMessage = null)
{
    public static ServiceResult Ok() => new(true);
    public static ServiceResult Fail(string errorMessage) => new(false, errorMessage);
}

public record ServiceResult<T>(bool Succeeded, T? Data = default, string? ErrorMessage = null)
{
    public static ServiceResult<T> Ok(T data) => new(true, data);
    public static ServiceResult<T> Fail(string errorMessage) => new(false, default, errorMessage);
}
