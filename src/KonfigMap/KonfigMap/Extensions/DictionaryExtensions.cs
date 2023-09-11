namespace KonfigMap.Extensions;
public static class DictionaryExtensions
{
    public static void AddRange<T, K>(this IDictionary<T, K> source, IDictionary<T, K> target)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (target is null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        foreach (var item in target)
        {
            source.Add(item.Key, item.Value);
        }
    }

    public static void TryAddRange<T, K>(this IDictionary<T, K> source, IDictionary<T, K> target)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (target is null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        foreach (var item in target)
        {
            source.TryAdd(item.Key, item.Value);
        }
    }
}