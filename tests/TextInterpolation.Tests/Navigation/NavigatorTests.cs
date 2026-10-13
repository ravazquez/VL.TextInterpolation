using VL.TextInterpolation.Goals;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Spine tests for the navigation engine (docs/DESIGN.md §6): a navigator walking a
/// graph of real words from a start toward a target, using a simple edit-distance space.
/// </summary>
public class NavigatorTests
{
    // A small word-ladder vocabulary connecting "cat" to "dog" via single-letter edits.
    private static readonly string[] Ladder =
    {
        "cat", "cot", "cog", "dog", "cob", "bog", "dot", "cor",
        "cap", "car", "can", "cab", "bat", "bad", "bag", "big", "dig", "dim",
        "log", "lot", "lit", "fit", "fig", "fog", "hog", "hot", "hat",
    };

    private static Navigator LadderNavigator(NavigatorOptions? options = null)
        => new(new OrthographicSpace(Ladder), options);

    [Fact]
    public void Travels_from_source_to_target_through_real_words()
    {
        var nav = LadderNavigator();
        var path = nav.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 3, $"expected intermediate steps, got: {string.Join(" -> ", path)}");

        // Every word is real (in the vocabulary)...
        foreach (var w in path)
            Assert.Contains(w, Ladder);

        // ...and every step is small (a single-letter edit on these short words).
        var space = new OrthographicSpace(Ladder);
        for (int i = 0; i < path.Count - 1; i++)
            Assert.True(space.Distance(path[i], path[i + 1]) <= 0.4f,
                $"unexpected big jump: {path[i]} -> {path[i + 1]}");
    }

    [Fact]
    public void Wider_beam_still_travels_through_real_small_steps()
    {
        // A wider beam keeps more paths alive (better bridges) but must preserve the invariants.
        var nav = LadderNavigator(new NavigatorOptions(BeamWidth: 8));
        var path = nav.Travel(Route.Between("cat", "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.True(path.Count >= 3, $"expected intermediate steps, got: {string.Join(" -> ", path)}");

        var space = new OrthographicSpace(Ladder);
        for (int i = 0; i < path.Count - 1; i++)
            Assert.True(space.Distance(path[i], path[i + 1]) <= 0.4f,
                $"unexpected big jump: {path[i]} -> {path[i + 1]}");
    }

    [Fact]
    public void WordGoal_epsilon_widens_what_counts_as_arrived()
    {
        var nav = LadderNavigator();

        var exact = nav.Leg("cat", new WordGoal("dog"));
        var loose = nav.Leg("cat", new WordGoal("dog", epsilon: 0.7f)); // "cot" already counts as arrived

        // A loose goal is reached from a near-miss word, so the leg ends sooner (the anchor is
        // still appended for graceful arrival).
        Assert.True(loose.Count < exact.Count,
            $"epsilon should shorten the leg: {string.Join(" → ", loose)} vs {string.Join(" → ", exact)}");
        Assert.Equal("dog", loose[^1]);
    }

    [Fact]
    public void Wanderer_walks_without_a_target()
    {
        var nav = LadderNavigator(new NavigatorOptions(StepBudget: 6));
        var path = nav.Leg("cat", new WandererGoal());

        Assert.Equal("cat", path[0]);
        Assert.True(path.Count > 1);
        // No revisits.
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var w in path)
            Assert.Contains(w, Ladder);
    }

    [Fact]
    public void Waypoint_forces_the_path_through_an_anchor()
    {
        var nav = LadderNavigator();
        var path = nav.Travel(Route.Via("cat", new[] { "big" }, "dog"));

        Assert.Equal("cat", path[0]);
        Assert.Equal("dog", path[^1]);
        Assert.Contains("big", path);
    }
}
