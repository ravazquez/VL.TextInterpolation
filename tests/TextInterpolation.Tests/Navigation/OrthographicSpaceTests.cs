using VL.TextInterpolation;
using VL.TextInterpolation.Dictionaries;
using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// OrthographicSpace backed by the dictionary system (docs/DESIGN.md §11): proposals come
/// from the dictionary's indexed GetNeighbors; the word-list constructor builds the index.
/// </summary>
public class OrthographicSpaceTests
{
    private static readonly string[] Ladder =
    {
        "cat", "cot", "cog", "dog", "cob", "bog", "dot",
        "cap", "car", "can", "cab", "bat", "bad", "bag", "big", "dig",
    };

    [Fact]
    public void Proposes_dictionary_neighbours_within_edit_distance()
    {
        var space = new OrthographicSpace(new HashSetDictionary(Ladder, "ladder"));
        var neighbours = space.Propose("cat", 20).ToList();

        Assert.Contains("cot", neighbours);       // one edit
        Assert.Contains("cap", neighbours);       // one edit
        Assert.DoesNotContain("dog", neighbours); // three edits away
    }

    [Fact]
    public void MaxEditDistance_widens_the_neighbourhood()
    {
        var vocab = new[] { "cat", "cost" }; // cat → cost is two edits

        var tight = new OrthographicSpace(vocab, maxEditDistance: 1);
        var wide = new OrthographicSpace(vocab, maxEditDistance: 2);

        Assert.DoesNotContain("cost", tight.Propose("cat", 5));
        Assert.Contains("cost", wide.Propose("cat", 5));
    }

    [Fact]
    public void Lerps_through_a_dictionary_backed_space()
    {
        var space = new OrthographicSpace(new HashSetDictionary(Ladder, "ladder"));
        var lerp = new TextLerp("cat", "dog", new Navigator(space));

        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("dog", lerp.Sample(1f).Text);
        Assert.Equal(3, lerp.Sample(0.5f).Text.Length);
    }

    [Fact]
    public void Word_list_constructor_builds_an_index()
    {
        // The IEnumerable<string> overload should wrap the words in an indexed dictionary.
        var space = new OrthographicSpace(Ladder);
        Assert.Contains("cot", space.Propose("cat", 20));
    }
}
