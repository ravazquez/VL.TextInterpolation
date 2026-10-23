using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Every language's words are points in one space; a word and its translation sit at (almost) the
/// same point, so a journey that crosses languages never passes the same point twice — no two of
/// its words closer than the space's MinStep, whatever their languages (no pacifist … pacifista,
/// no caballo right before horse). Real English and Spanish meaning.
/// </summary>
public class SamePointTests
{
    [Fact]
    public void A_word_and_its_translation_sit_at_the_same_point()
    {
        // Under meaning's MinStep (0.12): one point, whatever the language.
        var meaning = RealData.LoadSemantic("en", "es");
        foreach (var (a, b) in new[] { ("perro", "dog"), ("burro", "donkey"), ("pacifist", "pacifista"), ("caballo", "horse"), ("reina", "queen"), ("pacífico", "peaceful") })
            Assert.True(meaning.Distance(a, b) < 0.12f, $"{a} / {b}: {meaning.Distance(a, b):F3}");
    }

    [Theory]
    [InlineData(TravelMode.Gradient)]
    [InlineData(TravelMode.Walk)]
    public void A_journey_across_languages_never_passes_the_same_point_twice(TravelMode mode)
    {
        var meaning = RealData.LoadSemantic("en", "es");
        var navigator = new Navigator(meaning, new NavigatorOptions(Mode: mode));
        foreach (var (from, to) in new[] { ("war", "peace"), ("mouse", "horse"), ("cat", "dog"), ("red", "blue"), ("night", "día"), ("perro", "cat") })
        {
            var path = navigator.Travel(Route.Between(from, to));
            for (int i = 0; i < path.Count; i++)
                for (int j = i + 1; j < path.Count; j++)
                    if (!(i == 0 && j == path.Count - 1)) // the endpoints are given, not chosen
                        Assert.True(meaning.Distance(path[i], path[j]) >= 0.12f,
                            $"{path[i]} and {path[j]} are one point ({meaning.Distance(path[i], path[j]):F3}): {string.Join(" → ", path)}");
        }
    }
}
