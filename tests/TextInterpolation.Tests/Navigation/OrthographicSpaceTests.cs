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
    public void Morphs_through_a_dictionary_backed_space()
    {
        var space = new OrthographicSpace(new HashSetDictionary(Ladder, "ladder"));
        var morph = new TextLerp("cat", "dog", new Navigator(space));

        Assert.Equal("cat", morph.Sample(0f).Text);
        Assert.Equal("dog", morph.Sample(1f).Text);
        Assert.Equal(3, morph.Sample(0.5f).Text.Length);
    }

    [Fact]
    public void Word_list_constructor_builds_an_index()
    {
        // The IEnumerable<string> overload should wrap the words in an indexed dictionary.
        var space = new OrthographicSpace(Ladder);
        Assert.Contains("cot", space.Propose("cat", 20));
    }
}
