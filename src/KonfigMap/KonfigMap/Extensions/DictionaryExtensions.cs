namespace KonfigMap.Extensions;

internal static class DictionaryExtensions
{
    public static void AddRange<T, K>(this IDictionary<T, K> source, IDictionary<T, K> target)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        foreach (var item in target)
        {
            source.Add(item.Key, item.Value);
        }
    }

    public static void TryAddRange<T, K>(this IDictionary<T, K> source, IDictionary<T, K> target)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        foreach (var item in target)
        {
            source.TryAdd(item.Key, item.Value);
        }
    }
}