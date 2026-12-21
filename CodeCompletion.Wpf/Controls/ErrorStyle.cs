using System.Windows;
using System.Windows.Media;

namespace CodeCompletion.Controls;

/// <summary>
/// エラー箇所の見た目(背景色と下線)。
/// </summary>
internal static class ErrorStyle
{
    public static Brush Background { get; } = Frozen(new SolidColorBrush(Color.FromRgb(0xFF, 0xE0, 0xE0)));

    public static TextDecorationCollection Decorations { get; } = CreateDecorations();

    private static TextDecorationCollection CreateDecorations()
    {
        var pen = Frozen(new Pen(Brushes.Red, 1.5));
        var decoration = new TextDecoration(TextDecorationLocation.Underline, pen, 0, TextDecorationUnit.FontRecommended, TextDecorationUnit.FontRecommended);
        return Frozen(new TextDecorationCollection { decoration });
    }

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
