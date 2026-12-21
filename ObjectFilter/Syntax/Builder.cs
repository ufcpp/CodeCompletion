using System.Buffers;

namespace ObjectFilter.Syntax;

internal struct Builder
{
    private Bucket[]? _buckets;
    private int _count;

    public int New(Bucket x)
    {
        if (_buckets is null || _count == _buckets.Length) Grow();
        _buckets![_count] = x;
        return _count++;
    }

    public int New(Span span, NodeType type, int firstIndex, int secondIndex)
        => New(new Bucket(span, type, firstIndex, secondIndex));

    private void Grow()
    {
        var pool = ArrayPool<Bucket>.Shared;
        var next = pool.Rent(_buckets is null ? 16 : _buckets.Length * 2);
        if (_buckets is not null)
        {
            Array.Copy(_buckets, next, _count);
            pool.Return(_buckets);
        }
        _buckets = next;
    }

    public Bucket[] GetBuckets()
    {
        if (_buckets is null) return [];

        var result = _buckets[.._count];

        ArrayPool<Bucket>.Shared.Return(_buckets);
        _buckets = null;
        _count = 0;

        return result;
    }
}
