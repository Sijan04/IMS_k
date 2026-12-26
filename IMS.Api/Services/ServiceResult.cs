namespace IMS.Api.Services;

public enum ResultKind { Ok, NotFound, Invalid, Forbidden }

public class ServiceResult<T>
{
    public ResultKind Kind { get; private init; }
    public T? Value { get; private init; }
    public string? Error { get; private init; }

    public static ServiceResult<T> Ok(T value) => new() { Kind = ResultKind.Ok, Value = value };
    public static ServiceResult<T> NotFound() => new() { Kind = ResultKind.NotFound };
    public static ServiceResult<T> Invalid(string error) => new() { Kind = ResultKind.Invalid, Error = error };
    public static ServiceResult<T> Forbidden(string error) => new() { Kind = ResultKind.Forbidden, Error = error };
}
