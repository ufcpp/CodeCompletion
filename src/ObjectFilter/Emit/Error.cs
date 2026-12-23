using CodeCompletion;
using ObjectFilter.Syntax;

namespace ObjectFilter.Emit;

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
    {
        var start = node.Range.Start.Value;
        var end = node.Range.End.Value;
        var range = e.Code switch
        {
            ErrorCode.PropertyNotFound or ErrorCode.InvalidIntrinsic or ErrorCode.InvalidOperator => start..(start + 1),
            ErrorCode.InvalidOperand or ErrorCode.InvalidRegex when end - start >= 2 => (end - 1)..end,
            _ => node.Range,
        };
        return new(range, (int)e.Code);
    }
}
