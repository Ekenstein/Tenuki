using System.Collections.Immutable;

namespace Tenuki.Utils;

public static class Lists
{
    public static ImmutableList<T> ListOf<T>(params T[] items) => [.. items];

    public static ImmutableList<T> NonEmptyListOf<T>(T head, params T[] tail) => [head, .. tail];

    public static ImmutableList<T>.Builder MutableListOf<T>(params T[] items) =>
        ListOf(items).ToBuilder();

    public static ImmutableDictionary<TKey, TValue> MapOf<TKey, TValue>(
        params KeyValuePair<TKey, TValue>[] pairs
    )
        where TKey : notnull => [.. pairs];

    public static ImmutableDictionary<TKey, TValue>.Builder MutableMapOf<TKey, TValue>(
        params KeyValuePair<TKey, TValue>[] pairs
    )
        where TKey : notnull => MapOf(pairs).ToBuilder();

    public static KeyValuePair<TKey, TValue> PairOf<TKey, TValue>(TKey key, TValue value)
        where TKey : notnull => new(key, value);

    public static ImmutableList<T>? InitOrNull<T>(this ImmutableList<T> list) =>
        list.IsEmpty ? null : list.RemoveAt(list.Count - 1);

    public static ImmutableList<T> RemoveLastUntil<T>(
        this ImmutableList<T> list,
        Predicate<T> predicate
    )
    {
        var index = list.FindLastIndex(predicate);
        if (index < 0)
        {
            return [];
        }

        return list.RemoveRange(index + 1, list.Count - 1);
    }

    public static IEnumerable<U> SelectNotNull<T, U>(
        this IEnumerable<T> ts,
        Func<T, U?> selector
    ) => ts.Select(selector).Where(x => !Equals(x, default(U))).Select(x => x!);

    public static IEnumerable<ImmutableList<T>> GroupAdjacentBy<T>(
        this IEnumerable<T> source,
        Func<T, T, bool> predicate
    )
    {
        using var enumerator = source.GetEnumerator();

        if (!enumerator.MoveNext())
        {
            yield break;
        }

        var previous = enumerator.Current;
        var batch = MutableListOf(previous);

        while (enumerator.MoveNext())
        {
            var current = enumerator.Current;

            if (!predicate(previous, current))
            {
                yield return batch.ToImmutable();
                batch.Clear();
            }

            previous = current;
            batch.Add(current);
        }

        yield return batch.ToImmutable();
    }

    public static IEnumerable<T> Interleave<T>(this IEnumerable<T> first, IEnumerable<T> second)
    {
        using var a = first.GetEnumerator();
        using var b = second.GetEnumerator();

        while (true)
        {
            var hasA = a.MoveNext();
            var hasB = b.MoveNext();

            if (!hasA && !hasB)
                yield break;

            if (hasA)
            {
                yield return a.Current;
            }

            if (hasB)
            {
                yield return b.Current;
            }
        }
    }
}
