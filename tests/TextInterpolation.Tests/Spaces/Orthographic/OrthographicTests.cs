using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Orthographic over a vocabulary (docs/DESIGN.md §2): proposals are the vocabulary's words a
/// few letter edits away, found through an index the constructor builds once. Real data: the
/// English vocabulary.
/// </summary>
public class OrthographicTests
{
    [Fact]
    public void Proposes_vocabulary_neighbors_within_edit_distance()
    {
        var space = RealData.Orthographic("en");
        var neighbors = space.Propose("cat", 200).ToList();

        Assert.Contains("cot", neighbors);       // one edit
        Assert.Contains("cap", neighbors);       // one edit
        Assert.DoesNotContain("dog", neighbors); // three edits away
        var vocabulary = RealData.Vocabulary("en");
        Assert.All(neighbors, w => Assert.Contains(w, vocabulary));
        Assert.All(neighbors, w => Assert.Equal(1, RealData.LetterEdits("cat", w)));
    }

    [Fact]
    public void MaxEditDistance_widens_the_neighborhood()
    {
        // cat → cost is two edits.
        var tight = RealData.Orthographic("en", maxEditDistance: 1);
        var wide = RealData.Orthographic("en", maxEditDistance: 2);

        Assert.DoesNotContain("cost", tight.Propose("cat", 1000));
        Assert.Contains("cost", wide.Propose("cat", 1000));
    }

    [Fact]
    public void Lerps_through_a_vocabulary()
    {
        var lerp = new TextLerp("cat", "dog", new Navigator(RealData.Orthographic("en")));

        Assert.Equal("cat", lerp.Sample(0f).Text);
        Assert.Equal("dog", lerp.Sample(1f).Text);
        var middle = lerp.Sample(0.5f).Text;
        Assert.NotEqual("cat", middle);
        Assert.NotEqual("dog", middle);
        Assert.Contains(middle, RealData.Vocabulary("en"));
    }
}
