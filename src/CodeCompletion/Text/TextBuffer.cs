using System.Runtime.InteropServices;
using System.Text;

namespace CodeCompletion.Text;

/// <summary>
/// テキスト管理用のバッファー。
/// </summary>
/// <remarks>
/// トークン単位で char[] を持つ。
/// </remarks>
public class TextBuffer : ISpanFormattable
{
    private int _cursor;
    private int _tokenIndex;
    private int _tokenPosition;

    private readonly List<Token> _tokens = [new Token()];

    /// <summary>
    /// トークン一覧。
    /// </summary>
    /// <remarks>
    /// Add/Remove は外からされたくないけど、インデックスアクセスでの書き換えは認めててちょっと中途半端な感じあり。
    /// </remarks>
    public ReadOnlySpan<Token> Tokens => CollectionsMarshal.AsSpan(_tokens);

    /// <summary>
    /// テキスト全体の文字数。
    /// </summary>
    /// <remarks>
    /// 「トークンとトークンの間に1スペース挟まってる」換算。
    /// </remarks>
    public int TotalLength => _tokens.Sum(x => x.Written) + _tokens.Count - 1;

    /// <summary>
    /// 現在のカーソル位置。
    /// </summary>
    public int Cursor => _cursor;

    /// <summary>
    /// カーソル移動。
    /// </summary>
    public void Move(CursorMove move)
    {
        switch (move)
        {
            case CursorMove.Back:
                if (_cursor == 0) return;
                _cursor--;
                if (_tokenPosition > 0) _tokenPosition--;
                else _tokenPosition = _tokens[--_tokenIndex].Written;
                break;
            case CursorMove.Forward:
                if (_tokenPosition < _tokens[_tokenIndex].Written)
                {
                    _cursor++;
                    _tokenPosition++;
                }
                else if (_tokenIndex + 1 < _tokens.Count)
                {
                    _cursor++;
                    _tokenIndex++;
                    _tokenPosition = 0;
                }
                break;
            case CursorMove.StartText:
                _cursor = 0;
                _tokenIndex = 0;
                _tokenPosition = 0;
                break;
            case CursorMove.EndText:
                _cursor = TotalLength;
                _tokenIndex = _tokens.Count - 1;
                _tokenPosition = _tokens[_tokenIndex].Written;
                break;
            case CursorMove.StartToken:
                if (_tokenPosition == 0) goto case CursorMove.Back;
                _cursor -= _tokenPosition;
                _tokenPosition = 0;
                break;
            case CursorMove.EndToken:
                var written = _tokens[_tokenIndex].Written;
                if (_tokenPosition == written) goto case CursorMove.Forward;
                _cursor += written - _tokenPosition;
                _tokenPosition = written;
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// <paramref name="tokenIndex"/> 番のトークンを前のトークンと結合する。
    /// </summary>
    private void MergeToken(int tokenIndex)
    {
        var tokens = CollectionsMarshal.AsSpan(_tokens);

        if (tokenIndex >= tokens.Length) return;

        tokens[tokenIndex - 1].Insert(tokens[tokenIndex - 1].Written, tokens[tokenIndex].Span);
        _tokens.RemoveAt(tokenIndex);

    }

    /// <summary>
    /// 文字の削除。
    /// </summary>
    public void Remove(CursorMove move)
    {
        var tokenIndex = _tokenIndex;
        var tokenPosition = _tokenPosition;
        var tokens = CollectionsMarshal.AsSpan(_tokens);
        ref var t = ref tokens[tokenIndex];

        switch (move)
        {
            case CursorMove.Back:
                if (tokenPosition == 0)
                {
                    if (tokenIndex == 0) return;
                    var previousLength = tokens[tokenIndex - 1].Written;
                    MergeToken(tokenIndex);
                    _cursor--;
                    _tokenIndex--;
                    _tokenPosition = previousLength;
                    return;
                }

                t.Remove((tokenPosition - 1)..tokenPosition);
                _cursor--;
                _tokenPosition--;
                break;
            case CursorMove.Forward:
                if (tokenPosition == t.Span.Length)
                {
                    MergeToken(tokenIndex + 1);
                    return;
                }

                t.Remove(tokenPosition..(tokenPosition + 1));
                break;
            case CursorMove.StartToken:
                if (tokenPosition == 0)
                {
                    if (tokenIndex == 0) return;
                    var previousLength = tokens[tokenIndex - 1].Written;
                    MergeToken(tokenIndex);
                    _cursor--;
                    _tokenIndex--;
                    _tokenPosition = previousLength;
                    return;
                }

                t.Remove(..tokenPosition);
                _cursor -= tokenPosition;
                _tokenPosition = 0;
                break;
            case CursorMove.EndToken:
                if (tokenPosition == t.Span.Length)
                {
                    MergeToken(tokenIndex + 1);
                    return;
                }

                t.Remove(tokenPosition..);
                break;
        }
    }

    /// <summary>
    /// <see cref="Cursor"/> の位置に文字列挿入。
    /// </summary>
    public void Insert(ReadOnlySpan<char> s)
    {
        var tokens = CollectionsMarshal.AsSpan(_tokens);
        var tokenIndex = _tokenIndex;
        var tokenPosition = _tokenPosition;
        ref var currentToken = ref tokens[tokenIndex];

        //todo: s.EnumerateRunes でループ回す？
        // IME で長文入力したときだけが関係するんだけど。
        Rune.DecodeFromUtf16(s, out var c, out _);
        var cat = Tokenizer.Categorize(currentToken.Span, c);

        switch (cat)
        {
            case TokenSplit.Split:
                split(ref currentToken);
                break;
            case TokenSplit.Insert:
                insert(ref currentToken, s);
                break;
            case TokenSplit.InsertThenSplit:
                insert(ref currentToken, s);
                tokenPosition += s.Length;
                split(ref currentToken);
                break;
            case TokenSplit.SplitThenInsert:
                split(ref currentToken);
                tokenPosition = 0;
                insert(ref CollectionsMarshal.AsSpan(_tokens)[tokenIndex + 1], s);
                break;
        }

        void split(ref Token currentToken)
        {
            var newToken = currentToken.Split(tokenPosition);
            _tokens.Insert(tokenIndex + 1, newToken);
            _cursor++;
            _tokenIndex = tokenIndex + 1;
            _tokenPosition = 0;
        }

        void insert(ref Token currentToken, ReadOnlySpan<char> s)
        {
            currentToken.Insert(tokenPosition, s);
            _cursor += s.Length;
            _tokenPosition += s.Length;
        }
    }

    public void Replace(ReadOnlySpan<char> s)
    {
        // 今のトークンを丸ごと置き換え。
        var tokens = CollectionsMarshal.AsSpan(_tokens);
        var tokenIndex = _tokenIndex;
        ref var currentToken = ref tokens[tokenIndex];
        currentToken.Replace(s);

        // たぶん、後ろに新規トークン挿入した方がストレスなさげ。
        _tokens.Insert(tokenIndex + 1, new());

        // カーソル位置は末尾(というか、新規挿入したトークンの先頭)に移動。
        _cursor += s.Length - _tokenPosition + 1;
        _tokenIndex = tokenIndex + 1;
        _tokenPosition = 0;
    }

    /// <summary>
    /// <see cref="Cursor"/> の位置のトークン文字列を取得。
    /// </summary>
    public ReadOnlySpan<char> GetCurrentToken()
    {
        var tokens = CollectionsMarshal.AsSpan(_tokens);
        return tokens[_tokenIndex].Span;
    }

    /// <summary>
    /// <see cref="Cursor"/> 位置が何トークン目の何文字目かを取得。
    /// </summary>
    public (int tokenIndex, int tokenPosition) GetPosition() => (_tokenIndex, _tokenPosition);

    public (int tokenIndex, int tokenPosition) GetPosition(int cursor)
        => GetPosition(CollectionsMarshal.AsSpan(_tokens), cursor);

    private static (int tokenIndex, int tokenPosition) GetPosition(Span<Token> tokens, int cursor)
    {
        int tokenPosition = 0;
        var tokenIndex = 0;
        foreach (ref var t in tokens)
        {
            tokenPosition = cursor;
            cursor -= t.Written;
            if (cursor <= 0) break;
            tokenIndex++;
            cursor--;
        }

        return (tokenIndex, tokenPosition);
    }

    public override string ToString() => ToString(null, null);

    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        charsWritten = 0;
        bool part = false;
        var prev = TokenCategory.Unknown;
        foreach (var token in _tokens)
        {
            var cat = Tokenizer.Categorize(token.Span);

            if (!part) part = true;
            else
            {
                if (Tokenizer.NeedsWhitespace(prev, cat))
                {
                    if (destination.Length == 0) return false;
                    destination[0] = ' ';
                    destination = destination[1..];
                    charsWritten++;
                }
            }

            if (token.Written > destination.Length) return false;
            token.Span.CopyTo(destination);
            destination = destination[token.Written..];
            charsWritten += token.Written;

            prev = cat;
        }
        return true;
    }

    public string ToString(string? format, IFormatProvider? formatProvider) => $"{this}";

    /// <summary>
    /// 内容を完全に置き換え。
    /// </summary>
    /// <remarks>
    /// <paramref name="source"/>を parse して、トークンに分割して、それに置き換える。
    /// </remarks>
    public void Reset(ReadOnlySpan<char> source)
    {
        _tokens.Clear();
        _tokens.Add(new());
        _cursor = 0;
        _tokenIndex = 0;
        _tokenPosition = 0;

        while (source.Length > 0)
        {
            // 一文字一文字 Insert。
            //todo: 「Split すべき文字が来たらそこで区切り」みたいな処理にする方が軽いので頑張るかどうか。
            var size = char.IsSurrogate(source[0]) ? 2 : 1;
            Insert(source[..size]);
            source = source[size..];
        }
    }
}
