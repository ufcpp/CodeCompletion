namespace CodeCompletion;

/// <summary>
/// エラー発生個所の情報 + エラー内容。コードの意味はフィルターの実装に依存する。
/// </summary>
/// <param name="Span">エラー発生箇所。位置不明の場合は空の区間。</param>
/// <param name="Code">フィルターの実装に固有のエラーコード。</param>
public record Error(Range Span, int Code);
