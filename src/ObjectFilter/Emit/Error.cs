using CodeCompletion;
using ObjectFilter.Syntax;

namespace ObjectFilter.Emit;

public enum ErrorCode
{
    None,
    UnknownSyntaxError,
    PropertyNotFound,
    InvalidIntrinsic,
    InvalidOperator,
    InvalidOperand,
    UnsupportedType,
    InvalidRegex,
}

/// <summary>
/// <see cref="Result{TValue, TError}"/> 都合で値型そのままを使えないので…
/// </summary>
internal record BoxedErrorCode(ErrorCode Code)
{
    public static readonly BoxedErrorCode PropertyNotFound = new(ErrorCode.PropertyNotFound);
    public static readonly BoxedErrorCode InvalidIntrinsic = new(ErrorCode.InvalidIntrinsic);
    public static readonly BoxedErrorCode InvalidOperator = new(ErrorCode.InvalidOperator);
    public static readonly BoxedErrorCode InvalidOperand = new(ErrorCode.InvalidOperand);
    public static readonly BoxedErrorCode UnsupportedType = new(ErrorCode.UnsupportedType);
    public static readonly BoxedErrorCode InvalidRegex = new(ErrorCode.InvalidRegex);
}

internal static class ErrorExtensions
{
    public static readonly Error UnknownSyntaxError = new(default, (int)ErrorCode.UnknownSyntaxError);

    /// <summary>
    /// <see cref="Node"/> から、ソース中のどの区間で、どういうトークンの時にエラーになったかの情報を足す。
    /// </summary>
    public static Result<TValue, Error> With<TValue>(this Result<TValue, BoxedErrorCode> result, Node node)
        where TValue : class
    {
        if (result.Value is { } v) return v;
        return result.Error!.With(node);
    }

    /// <summary>
    /// <see cref="Node"/> から、ソース中のどの区間で、どういうトークンの時にエラーになったかの情報を足す。
    /// </summary>
    public static Error With(this BoxedErrorCode e, Node node)
        => new(node.Range, (int)e.Code);
}
