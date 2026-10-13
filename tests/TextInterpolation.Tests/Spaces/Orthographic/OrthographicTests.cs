using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Orthographic over a vocabulary (docs/DESIGN.md §2): proposals are the vocabulary's words a
/// few letter edits away, found through an index the constructor builds once.
/// </summary>
public class OrthographicTests
{
    private static readonly string[] Ladder =
    {
        "cat", "cot", "cog", "dog", "cob", "bog", "dot",
        "cap", "car", "can", "cab", "bat", "bad", "bag", "big", "dig",
    };

    [Fact]
    public void Proposes_vocabulary_neighbors_within_edit_distance()
    {
        var space = new Orthographic(Ladder);
        var neighbors = space.Propose("cat", 20).ToList();

        Assert.Contains("cot", neighbors);       // one edit
        Assert.Contains("cap", neighbors);       // one edit
        Assert.DoesNotContain("dog", neighbors); // three edits away
    }

    [Fact]
    public void MaxEditDistance_widens_the_neighborhood()
    {
        var vocab = new[] { "cat", "cost" }; // cat → cost is two edits

        var tight = new Orthographic(vocab, maxEditDistance: 1);
        var wide = new Orthographic(vocab, maxEditDistance: 2);

        Assert.DoesNotContain("cost", tight.Propose("cat", 5));
        Assert.Contains("cost", wide.Propose("cat", 5));
    }

    [Fact]
    public void Lerps_through_a_vocabulary()
    {
        var space = new Orthographic(Ladder);
        var lerp = new TextLerp("cat", "dog", new Navigator(space));

        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("dog", lerp.Sample(1f).Text);
        Assert.Equal(3, lerp.Sample(0.5f).Text.Length);
    }

    [Fact]
    public void The_constructor_indexes_the_vocabulary()
    {
        var space = new Orthographic(Ladder);
        Assert.Contains("cot", space.Propose("cat", 20));
    }
}
