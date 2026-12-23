using System.Diagnostics.CodeAnalysis;

namespace Tenuki.Commons;

public abstract record Id<TId>(Guid Value) : IParsable<TId>, IComparable<TId>
    where TId : Id<TId>
{
    public static TId Parse(string s, IFormatProvider? provider) =>
        CreateInstance(Guid.Parse(s, provider));

    public static TId NewId(IIdGenerator? idGenerator = null) =>
        CreateInstance(idGenerator?.Generate() ?? IIdGenerator.Default.Generate());

    public static bool TryParse(
        string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out TId result
    )
    {
        if (Guid.TryParse(s, provider, out var guid))
        {
            result = CreateInstance(guid);
            return true;
        }

        result = default;
        return false;
    }

    private static TId CreateInstance(Guid value) =>
        Activator.CreateInstance(typeof(TId), value) as TId
        ?? throw new InvalidOperationException($"Failed to create instance of {typeof(TId).Name}");

    public int CompareTo(TId? other) => Value.CompareTo(other?.Value);

    public sealed override string ToString() => Value.ToString();

    public static bool operator <(Id<TId>? left, Id<TId>? right) => Compare(left, right) < 0;

    public static bool operator <=(Id<TId>? left, Id<TId>? right) => Compare(left, right) <= 0;

    public static bool operator >(Id<TId>? left, Id<TId>? right) => Compare(left, right) > 0;

    public static bool operator >=(Id<TId>? left, Id<TId>? right) => Compare(left, right) >= 0;

    private static int Compare(Id<TId>? left, Id<TId>? right) =>
        (left, right) switch
        {
            (null, null) => 0,
            (null, _) => -1,
            (_, null) => 1,
            _ => left.Value.CompareTo(right.Value),
        };
}
