using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// A journey through meaning is a walk through a thesaurus, not a translation pipeline: a word and
/// its translation are one concept, and a journey never passes a concept twice — no translation of
/// a word it has passed (pacifist … pacifista), and none of its start or goal (caballo → horse).
/// Synonyms within one language (cat → kitten) are different words and stay. Real English and
/// Spanish meaning.
/// </summary>
public class OneConceptOnceTests
{
    [Fact]
    public void A_word_and_its_translation_are_one_concept_synonyms_are_not()
    {
        var meaning = RealData.LoadSemantic("en", "es");
        foreach (var (a, b) in new[] { ("perro", "dog"), ("can", "dog"), ("burro", "donkey"), ("pacifist", "pacifista"), ("reina", "queen") })
            Assert.True(meaning.Translates(a, b), $"{a} / {b} should be one concept");

        // Close, but not translations: reina sits 0.06 from king, yet its translation is queen.
        foreach (var (a, b) in new[] { ("reina", "king"), ("cat", "kitten"), ("dog", "puppy"), ("red", "blue") })
            Assert.False(meaning.Translates(a, b), $"{a} / {b} should be different words");
    }

    [Theory]
    [InlineData(TravelMode.Gradient)]
    [InlineData(TravelMode.Walk)]
    public void A_journey_never_passes_a_concept_twice(TravelMode mode)
    {
        var meaning = RealData.LoadSemantic("en", "es");
        var navigator = new Navigator(meaning, new NavigatorOptions(Mode: mode));
        foreach (var (from, to) in new[] { ("war", "peace"), ("mouse", "horse"), ("cat", "dog"), ("red", "blue"), ("night", "día"), ("perro", "cat") })
        {
            var path = navigator.Travel(Route.Between(from, to));
            for (int i = 0; i < path.Count; i++)
                for (int j = i + 1; j < path.Count; j++)
                    Assert.False(meaning.Translates(path[i], path[j]),
                        $"{path[i]} and {path[j]} are one concept: {string.Join(" → ", path)}");
        }
    }
}
