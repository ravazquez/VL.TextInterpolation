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
    public void MaxSteps_sets_the_pace_of_a_spelling_walk()
    {
        // A spelling walk takes the smallest steps its words allow (light → flight → flighty →
        // flirty → flirt → dirt → dirk → dark); fewer steps make them fewer and bigger (at 2:
        // light → delight → dark). Pair by pair some walks come out the same, so the pace shows
        // over many.
        var spelling = RealData.Orthographic("en");
        var pairs = new[]
        {
            ("day", "night"), ("black", "white"), ("rain", "snow"), ("heart", "mind"), ("cold", "warm"), ("love", "hate"),
            ("king", "queen"), ("sun", "moon"), ("fire", "water"), ("bread", "wine"), ("light", "dark"), ("cat", "dog"),
            ("hope", "fear"), ("war", "peace"), ("tree", "flower"), ("summer", "winter"),
        };
        IReadOnlyList<string>[] Walks(int steps) => pairs
            .Select(p => new Navigator(new[] { new SpaceOptions(spelling, MaxSteps: steps) }).Travel(Route.Between(p.Item1, p.Item2))).ToArray();
        static double LargestStep(IReadOnlyList<string>[] walks) => walks.Average(w => w.Zip(w.Skip(1), RealData.LetterEdits).Max());

        var brisk = Walks(3);
        var slow = Walks(24);
        Assert.True(slow.Sum(w => w.Count) > brisk.Sum(w => w.Count), $"MaxSteps 24: {slow.Sum(w => w.Count - 2)} words between, 3: {brisk.Sum(w => w.Count - 2)}");
        Assert.True(LargestStep(slow) < LargestStep(brisk), $"MaxSteps 24 should step smaller: {LargestStep(slow):F1} vs {LargestStep(brisk):F1} letters");
        Assert.All(brisk, w => Assert.True(w.Count - 1 <= 3, string.Join(" → ", w))); // three steps at most, the arrival included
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
