using VL.TextInterpolation.Goals;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Spine tests for the navigation engine (docs/DESIGN.md §6): a navigator walking the real
/// English vocabulary from a start toward a target, by spelling.
/// </summary>
public class NavigatorTests
{
    // One letter per step keeps these tests of the navigator's mechanics exact.
    private static Navigator Spelling(NavigatorOptions? options = null) => new(RealData.Orthographic("en", maxEditDistance: 1), options);

    private static void AssertRealWordsInSingleLetterSteps(IReadOnlyList<string> path)
    {
        var vocabulary = RealData.Vocabulary("en");
        foreach (var word in path)
            Assert.Contains(word, vocabulary);
        for (int i = 1; i < path.Count; i++)
            Assert.True(RealData.LetterEdits(path[i - 1], path[i]) == 1,
                $"not a single-letter step: {path[i - 1]} → {path[i]} in {string.Join(" → ", path)}");
    }

    [Fact]
    public void Travels_from_source_to_target_through_real_words()
    {
        var path = Spelling().Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 3, $"expected intermediate steps, got: {string.Join(" → ", path)}");
        AssertRealWordsInSingleLetterSteps(path);
    }

    [Fact]
    public void Wider_beam_still_travels_through_real_small_steps()
    {
        // A wider beam keeps more paths alive (better bridges) but must preserve the invariants.
        var path = Spelling(new NavigatorOptions(BeamWidth: 8)).Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 3, $"expected intermediate steps, got: {string.Join(" → ", path)}");
        AssertRealWordsInSingleLetterSteps(path);
    }

    [Fact]
    public void A_fixed_goals_epsilon_widens_what_counts_as_arrived()
    {
        var nav = Spelling();

        var exact = nav.TravelLeg("cat", new Fixed("dog"));
        var loose = nav.TravelLeg("cat", new Fixed("dog", epsilon: 0.7f)); // a word one letter off "dog" already counts

        // A loose goal is reached from a near-miss word, so the leg ends sooner (the target is
        // still appended for graceful arrival).
        Assert.True(loose.Count < exact.Count,
            $"epsilon should shorten the leg: {string.Join(" → ", loose)} vs {string.Join(" → ", exact)}");
        Assert.Equal("dog", loose[^1]);
    }

    [Fact]
    public void An_open_goal_wanders_without_a_target()
    {
        var path = Spelling(new NavigatorOptions(MaxSteps: 6)).TravelLeg("cat", new Open());

        Assert.Equal("cat", path[0]);
        Assert.True(path.Count > 1);
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count()); // no revisits
        AssertRealWordsInSingleLetterSteps(path);
    }

    [Fact]
    public void Waypoint_forces_the_path_through_an_anchor()
    {
        var path = Spelling().Travel(Route.Via("cat", new[] { "big" }, "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.Contains("big", path);
    }
}
