using ObjectFilter.Reflection;
using System.Diagnostics;

namespace ObjectFilter.Completion;

/// <summary>
/// プロパティ情報。
/// </summary>
/// <remarks>
/// <see cref="PropertyInfo"/> そのまま使う案もあったけど、
/// intrinsics の時に偽 PropertyInfo 作るのが面倒だし、使う情報は型、名前、nullability だけなので。
/// </remarks>
[DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
internal readonly struct Property(TypeInfo propertyType, string name, bool isNullable) //todo: 配列の要素、型引数等
{
    public TypeInfo PropertyType { get; } = propertyType;
    public string Name { get; init; } = name;
    public bool IsNullable { get; } = isNullable;

    public Property(PropertyInfo p) : this(p.PropertyType, p.Name, p.IsNullable()) { }

    public ITypeProvider TypeProvider => PropertyType.TypeProvider;

    internal string GetDebuggerDisplay() => $"{Name}:{PropertyType.Name}{(IsNullable ? "?" : "")}";
}

/// <summary>
/// 補完候補を出すのに必要なプロパティ情報。
/// </summary>
/// <param name="parent">一番近い ( 直前のプロパティ。) の復帰先。</param>
/// <param name="nearest">直近のプロパティ。</param>
[DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
internal readonly struct PropertyHierarchy(Property parent, Property nearest)
{
    public Property Parent { get; } = parent;
    public Property Nearest { get; } = nearest;

    public ITypeProvider TypeProvider => Parent.TypeProvider;

    private string GetDebuggerDisplay() => $"{Parent.GetDebuggerDisplay()}({Nearest.GetDebuggerDisplay()})";
}
