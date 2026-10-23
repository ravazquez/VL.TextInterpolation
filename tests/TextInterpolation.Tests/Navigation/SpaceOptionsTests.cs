using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Each space in a mix carries its own settings (docs/DESIGN.md §3, §6): its pace (Stride), its
/// smallest step (MinStep) and how many steps a journey through it takes (MaxSteps) — left empty,
/// the space's own defaults apply, so every space behaves well without tuning. Real data.
/// </summary>
public class SpaceOptionsTests
{
    [Fact]
    public void Letters_walk_one_at_a_time_through_the_whole_alphabet()
    {
        // The alphabet's own stride makes every step one letter, and its own MaxSteps lets a → z
        // visit all 26 (one shared stride for every space walked a → e → i → m → r → v → x → y → z).
        var path = new Navigator(Ordinal.Alphabet("en")).Travel(Route.Between("a", "z"));
        Assert.Equal("abcdefghijklmnopqrstuvwxyz".Select(c => c.ToString()), path);
    }

    [Fact]
    public void Where_meaning_is_in_the_mix_a_journey_follows_the_gradient_by_default()
    {
        var meaning = RealData.LoadSemantic("en");
        var byDefault = new Navigator(meaning).Travel(Route.Between("light", "dark"));
        var gradient = new Navigator(meaning, new NavigatorOptions(Mode: TravelMode.Gradient)).Travel(Route.Between("light", "dark"));
        var walk = new Navigator(meaning, new NavigatorOptions(Mode: TravelMode.Walk)).Travel(Route.Between("light", "dark"));

        Assert.Equal(gradient, byDefault);
        Assert.True(byDefault.Count > walk.Count,
            $"the gradient should pass more words: {string.Join(" → ", byDefault)} vs {string.Join(" → ", walk)}");
    }

    [Fact]
    public void In_a_mix_no_step_is_smaller_than_meaning_allows()
    {
        // Meaning's own MinStep (0.12) keeps near-duplicates (cat → cats) out of a mix with spelling,
        // whose own MinStep allows any step: every step but the arrival moves at least 0.12 in meaning.
        var meaning = RealData.LoadSemantic("en");
        var spelling = RealData.Orthographic("en");
        var mix = new Navigator(new[] { new SpaceOptions(meaning, 0.5f), new SpaceOptions(spelling, 0.5f) }, null,
            new NavigatorOptions(Mode: TravelMode.Walk));

        foreach (var (from, to) in new[] { ("cat", "dog"), ("rain", "snow"), ("cold", "warm"), ("house", "home") })
        {
            var path = mix.Travel(Route.Between(from, to));
            for (int i = 1; i < path.Count - 1; i++)
                Assert.True(meaning.Distance(path[i - 1], path[i]) >= 0.12f,
                    $"{path[i - 1]} → {path[i]} is a near-duplicate in meaning: {string.Join(" → ", path)}");
        }
    }

    [Fact]
    public void A_setting_left_empty_is_the_spaces_own()
    {
        var meaning = RealData.LoadSemantic("en");
        var leftEmpty = new Navigator(new[] { new SpaceOptions(meaning) }).Travel(Route.Between("war", "peace"));
        var spelledOut = new Navigator(new[] { new SpaceOptions(meaning, 1f, Stride: 0.6f, MinStep: 0.12f, MaxSteps: 12) })
            .Travel(Route.Between("war", "peace"));
        Assert.Equal(spelledOut, leftEmpty);
    }
}
