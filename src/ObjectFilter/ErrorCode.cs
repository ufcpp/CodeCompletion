namespace ObjectFilter;

public enum ErrorCode
{
    None,
    PropertyNotFound,
    InvalidIntrinsic,
    InvalidOperator,
    InvalidOperand,
    UnsupportedType,
    InvalidRegex,
    SyntaxMissingExpression,
    SyntaxMissingOperator,
    SyntaxMissingOperand,
    SyntaxMissingClosingParenthesis,
    SyntaxUnexpectedToken,
    SyntaxUnterminatedString,
}
