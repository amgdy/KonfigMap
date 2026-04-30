using KonfigMap.Extensions;

namespace KonfigMap.Tests;

public class DictionaryExtensionsTests
{
    [Fact]
    public void AddRange_AddsAllItemsFromTarget()
    {
        var source = new Dictionary<string, string> { { "a", "1" } };
        var target = new Dictionary<string, string> { { "b", "2" }, { "c", "3" } };

        source.AddRange(target);

        Assert.Equal(3, source.Count);
        Assert.Equal("2", source["b"]);
        Assert.Equal("3", source["c"]);
    }

    [Fact]
    public void AddRange_ThrowsOnDuplicateKey()
    {
        var source = new Dictionary<string, string> { { "a", "1" } };
        var target = new Dictionary<string, string> { { "a", "2" } };

        Assert.Throws<ArgumentException>(() => source.AddRange(target));
    }

    [Fact]
    public void AddRange_ThrowsOnNullSource()
    {
        IDictionary<string, string>? source = null;
        var target = new Dictionary<string, string>();

        Assert.Throws<ArgumentNullException>(() => source!.AddRange(target));
    }

    [Fact]
    public void AddRange_ThrowsOnNullTarget()
    {
        var source = new Dictionary<string, string>();

        Assert.Throws<ArgumentNullException>(() => source.AddRange(null!));
    }

    [Fact]
    public void TryAddRange_AddsNonDuplicateItems()
    {
        var source = new Dictionary<string, string> { { "a", "1" } };
        var target = new Dictionary<string, string> { { "a", "99" }, { "b", "2" } };

        source.TryAddRange(target);

        Assert.Equal(2, source.Count);
        Assert.Equal("1", source["a"]); // original preserved
        Assert.Equal("2", source["b"]);
    }

    [Fact]
    public void TryAddRange_ThrowsOnNullSource()
    {
        IDictionary<string, string>? source = null;
        var target = new Dictionary<string, string>();

        Assert.Throws<ArgumentNullException>(() => source!.TryAddRange(target));
    }

    [Fact]
    public void TryAddRange_ThrowsOnNullTarget()
    {
        var source = new Dictionary<string, string>();

        Assert.Throws<ArgumentNullException>(() => source.TryAddRange(null!));
    }
}
