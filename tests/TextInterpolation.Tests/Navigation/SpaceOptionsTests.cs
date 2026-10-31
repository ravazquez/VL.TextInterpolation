using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Each space in a mix carries its own settings (docs/DESIGN.md §3, §6): how a journey led by it
/// travels (Mode), its smallest step (MinGap) and how many steps a journey through it takes, its
/// pace (MaxSteps) — left empty, the
/// space's own defaults apply, so every space behaves well without tuning. Real data.
/// </summary>
public class SpaceOptionsTests
{
    [Fact]
    public void Letters_pass_one_at_a_time_through_the_whole_alphabet()
    {
        // Characters run along their order, and the alphabet's own MaxSteps (one step per letter)
        // lets a → z pass all 26.
        var path = new Navigator(Ordinal.Alphabet("en")).Travel(Route.Between("a", "z"));
        Assert.Equal("abcdefghijklmnopqrstuvwxyz".Select(c => c.ToString()), path);
    }

    [Fact]
    public void Where_meaning_is_in_the_mix_a_journey_follows_the_gradient_by_default()
    {
        var meaning = RealData.LoadSemantic("en");
        var byDefault = new Navigator(meaning).Travel(Route.Between("light", "dark"));
        var gradient = new Navigator(new[] { new SpaceOptions(meaning, Mode: new Gradient()) }).Travel(Route.Between("light", "dark"));
        var walk = new Navigator(new[] { new SpaceOptions(meaning, Mode: new Walk()) }).Travel(Route.Between("light", "dark"));

        Assert.Equal(gradient, byDefault);
        Assert.True(byDefault.Count > walk.Count,
            $"the gradient should pass more words: {string.Join(" → ", byDefault)} vs {string.Join(" → ", walk)}");
    }

    [Fact]
    public void Sound_walks_by_default_offering_48_neighbors_a_step()
    {
        // Halfway between two words' sounds lies no word, so sound steps from neighbor to neighbor;
        // 48 of them a step let it find ladders where 24 leave it to jump at the end
        // (laugh → raff → cry at 24; laugh → lass → class → crass → cry at 48).
        var sound = RealData.LoadPhonetic("en");
        foreach (var (from, to) in new[] { ("wet", "dry"), ("laugh", "cry"), ("seed", "tree") })
            Assert.Equal(
                new Navigator(new[] { new SpaceOptions(sound, Mode: new Walk()) }).Travel(Route.Between(from, to)),
                new Navigator(sound).Travel(Route.Between(from, to)));
        Assert.Equal(48, new SpaceOptions(sound).CandidatesPerStep);
        Assert.Equal(24, new SpaceOptions(RealData.Orthographic("en")).CandidatesPerStep);
    }

    [Fact]
    public void A_journey_travels_the_way_of_the_space_counting_most()
    {
        // Meaning draws a line, sound walks: whichever counts more in the mix leads.
        var meaning = RealData.LoadSemantic("en");
        var sound = RealData.LoadPhonetic("en");
        Navigator Mix(float meaningWeight, TravelMode meaningMode) => new(new[]
        {
            new SpaceOptions(meaning, meaningWeight, Mode: meaningMode),
            new SpaceOptions(sound, 1f - meaningWeight),
        });

        foreach (var (from, to) in new[] { ("war", "peace"), ("light", "dark") })
        {
            // Led by meaning, the mix follows meaning's way; led by sound, it walks whatever meaning's.
            Assert.NotEqual(Mix(0.7f, new Walk()).Travel(Route.Between(from, to)), Mix(0.7f, new Gradient()).Travel(Route.Between(from, to)));
            Assert.Equal(Mix(0.3f, new Walk()).Travel(Route.Between(from, to)), Mix(0.3f, new Gradient()).Travel(Route.Between(from, to)));
        }
    }

    [Fact]
    public void In_a_mix_no_step_is_smaller_than_meaning_allows()
    {
        // Meaning's own MinGap (0.12) keeps near-duplicates (cat → cats) out of a mix with spelling,
        // whose own MinGap allows any step: every step but the arrival moves at least 0.12 in meaning.
        var meaning = RealData.LoadSemantic("en");
        var spelling = RealData.Orthographic("en");
        var mix = new Navigator(new[] { new SpaceOptions(meaning, 0.5f), new SpaceOptions(spelling, 0.5f, Mode: new Walk()) });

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
        var spelledOut = new Navigator(new[] { new SpaceOptions(meaning, 1f, MinGap: 0.12f, MaxSteps: 13) })
            .Travel(Route.Between("war", "peace"));
        Assert.Equal(spelledOut, leftEmpty);
    }
}
