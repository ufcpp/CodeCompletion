using CodeCompletion.Completion;
using CodeCompletion.Text;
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
internal readonly struct PropertyHierarchyNode(Property parent, Property nearest)
{
    public Property Parent { get; } = parent;
    public Property Nearest { get; } = nearest;

    public ITypeProvider TypeProvider => Parent.TypeProvider;

    private string GetDebuggerDisplay() => $"{Parent.GetDebuggerDisplay()}({Nearest.GetDebuggerDisplay()})";
}

internal class PropertyHierarchy
{
    private readonly List<PropertyHierarchyNode> _propertyInfo = [];

    public PropertyHierarchyNode this[int tokenIndex] => _propertyInfo[tokenIndex];

    public void Refresh(TextBuffer texts, TypeInfo root)
    {
        _propertyInfo.Clear();

        Property property = new(root, "", false);
        var parent = new Stack<Property>();
        parent.Push(property);
        _propertyInfo.Add(new(property, property));

        var tokens = texts.Tokens;

        for (int i = 0; i < tokens.Length; i++)
        {
            var text = tokens[i].Span;

            if (text is "(")
            {
                parent.Push(property);
            }
            else if (text is ")" && parent.Count > 1)
            {
                property = parent.Pop();
            }
            else if (text is "," or "|" or "&")
            {
                property = parent.Peek();
            }
            else if (GetProperty(text, _propertyInfo[^1]) is { } p)
            {
                property = p;
            }
            _propertyInfo.Add(new(parent.Peek(), property));
        }
    }

    private static Property? GetProperty(ReadOnlySpan<char> text, PropertyHierarchyNode property)
    {
        var cat = Tokenizer.Categorize(text);
        if (cat == TokenCategory.Identifier)
        {
            var t = property.Nearest.PropertyType;
            if (t.GetElementType() is { } et) t = et;
            return t.GetProperty(text.ToString()) is { } p ? new(p) : null;
        }

        if (cat == TokenCategory.DotIntrinsics)
        {
            if (text is IntrinsicNames.Any) return property.Nearest with { Name = IntrinsicNames.Any };
            if (text is IntrinsicNames.All) return property.Nearest with { Name = IntrinsicNames.All };
            if (text is IntrinsicNames.Type)
            {
                var source = property.Nearest.PropertyType;
                source = source.GetElementType() ?? source;
                if (GetCandidatesFromSubTypes(source) is not { } candidates) return null;
                return new(new TypeInfo(candidates, source.TypeProvider), IntrinsicNames.Type, false);
            }

            var t = text switch
            {
                IntrinsicNames.Length => typeof(int),
                IntrinsicNames.Ceiling => typeof(long),
                IntrinsicNames.Floor => typeof(long),
                IntrinsicNames.Round => typeof(long),
                _ => null,
            };

            if (t is null) return null;
            return new(new(t, property.TypeProvider), text.ToString(), false);
        }

        return null;
    }

    private static CandidateList? GetCandidatesFromSubTypes(TypeInfo t)
    {
        if (t.GetSubTypes().Count == 0) return null;
        var candidates = t.GetSubTypes().Select(type => new Candidate(type.Name, type.Description));
        return new CandidateList(t.Description, candidates);
    }
}
