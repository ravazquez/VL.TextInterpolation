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
        var space = RealData.Orthographic("en"); // up to two letters per step, the default
        var neighbors = space.Propose("cat", 500).ToList();

        Assert.Contains("cot", neighbors);       // one edit
        Assert.Contains("cap", neighbors);       // one edit
        Assert.Contains("cost", neighbors);      // two edits
        Assert.DoesNotContain("dog", neighbors); // three edits away
        var vocabulary = RealData.Vocabulary("en");
        Assert.All(neighbors, w => Assert.Contains(w, vocabulary));
        Assert.All(neighbors, w => Assert.InRange(RealData.LetterEdits("cat", w), 1, 2));
    }

    [Fact]
    public void A_spelling_walk_morphs_where_one_letter_at_a_time_gets_stuck()
    {
        // No chain of real words leads from light to dark one letter at a time; a step may change
        // two letters, so the walk morphs (light → flight → … → dirt → dirk → dark) instead of
        // ending in a jump that swaps five letters at once.
        var path = new Navigator(RealData.Orthographic("en")).Travel(Route.Between("light", "dark"));
        Assert.True(path.Zip(path.Skip(1), RealData.LetterEdits).Max() <= 2, $"expected small steps: {string.Join(" → ", path)}");
    }

    [Fact]
    public void Stride_sets_the_pace_of_a_spelling_walk()
    {
        // The dial that matters in spelling: a short stride walks in many small steps, a long one
        // in fewer, bigger ones (day → davy → navy → nave → naive → native → negative → night at
        // 0.3; day → dag → dig → nig → nigh → night at 1.0). Pair by pair it varies — some walks
        // come out the same — so the pace shows over many (and not below ~0.3: docs/DESIGN.md, open).
        var spelling = RealData.Orthographic("en");
        var pairs = new[]
        {
            ("day", "night"), ("black", "white"), ("rain", "snow"), ("heart", "mind"), ("cold", "warm"), ("love", "hate"),
            ("king", "queen"), ("sun", "moon"), ("fire", "water"), ("bread", "wine"), ("light", "dark"), ("cat", "dog"),
            ("hope", "fear"), ("war", "peace"), ("tree", "flower"), ("summer", "winter"),
        };
        int WordsBetween(float stride) => pairs
            .Sum(p => new Navigator(new[] { new SpaceOptions(spelling, Stride: stride) }).Travel(Route.Between(p.Item1, p.Item2)).Count - 2);

        int slow = WordsBetween(0.3f), brisk = WordsBetween(1.0f);
        Assert.True(slow > brisk, $"stride 0.3: {slow} words between, stride 1.0: {brisk}");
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
