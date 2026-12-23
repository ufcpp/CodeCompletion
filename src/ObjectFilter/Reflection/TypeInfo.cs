using CodeCompletion.Completion;

namespace ObjectFilter.Reflection;

/// <summary>
/// <see cref="System.Type"/> が必要なところには必ず <see cref="ITypeProvider"/> を伝搬させたいのでペアに。
///
/// 普通の型だけじゃなくて、「指定した値のどれかしか選べない」みたいな anonimous union 作れるように、type or CandidateList を持つ。
/// </summary>
public readonly struct TypeInfo
{
    private readonly object _typeOrCandidates;
    public ITypeProvider TypeProvider { get; }

    public TypeInfo(Type type, ITypeProvider typeProvider)
    {
        _typeOrCandidates = type;
        TypeProvider = typeProvider;
    }

    public TypeInfo(CandidateList candidates, ITypeProvider typeProvider)
    {
        _typeOrCandidates = candidates;
        TypeProvider = typeProvider;
    }

    public Type Type => _typeOrCandidates is Type t ? t : typeof(string);
    public CandidateList? Candidates => _typeOrCandidates as CandidateList?;

    public PropertyInfoList GetProperties() => new(TypeProvider.GetProperties(Type), TypeProvider);
    public PropertyInfo? GetProperty(string name) => TypeProvider.GetProperty(Type, name) is { } p ? new (p, TypeProvider) : null;
    public TypeInfo? GetElementType() => TypeProvider.GetElementType(Type) is { } et ? new (et, TypeProvider) : null;
    public TypeInfoList GetSubTypes() => new(TypeProvider.GetSubTypes(Type), TypeProvider);
    public string Name => Type!.Name;
    public string? Description => Candidates?.Description ?? TypeProvider.GetDerscription(Type);
    public TypeInfoList GenericArguments => new(Type.GetGenericArguments(), TypeProvider);

    /// <summary>
    /// <see cref="KeyValuePair{TKey, TValue}"/> のとき、TValue の型を返す。
    /// そうでないとき null。
    /// </summary>
    public TypeInfo? GetKeyValuePairValueType()
    {
        var t = Type.GetKeyValuePairValueType();
        return t is null ? null : new(t, TypeProvider);
    }
}
