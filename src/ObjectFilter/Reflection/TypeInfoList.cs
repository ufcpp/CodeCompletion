namespace ObjectFilter.Reflection;

/// <summary>
/// <see cref="Type"/> が必要なところには必ず <see cref="ITypeProvider"/> を伝搬させたいのでペアに。
/// </summary>
public readonly struct TypeInfoList(IReadOnlyList<Type> types, ITypeProvider typeProvider) : IReadOnlyList<TypeInfo>
{
    public IReadOnlyList<Type> Types => types;
    public ITypeProvider TypeProvider => typeProvider;

    public TypeInfo this[int index] => new(types[index], typeProvider);

    public int Count => types.Count;

    public IEnumerator<TypeInfo> GetEnumerator()
    {
        foreach (var x in types) yield return new(x, typeProvider);
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
