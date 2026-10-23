using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The founding cross-lingual promise (docs/DESIGN.md §0, §11): with several languages loaded, a
/// journey roams across languages by meaning, and the result reports which language each rendered
/// word is in. Real data: the English and Spanish semantic packs, loaded together.
/// </summary>
public class MultilingualJourneyTests
{
    private static Semantic EnglishAndSpanish() => RealData.LoadSemantic("en", "es");

    private static readonly NavigatorOptions Gradient = new(Mode: TravelMode.Gradient);

    [Fact]
    public void Gradient_journey_crosses_languages()
    {
        var space = EnglishAndSpanish();
        var path = new Navigator(space, Gradient).Travel(Route.Between("cold", "caliente"));

        Assert.Equal("cold", path[0]);
        Assert.Equal("caliente", path[^1]);
        Assert.True(path.Count >= 4, $"expected a real bridge, got: {string.Join(" → ", path)}");

        // The interior itself bridges through both languages' words.
        var between = path.Skip(1).SkipLast(1).SelectMany(space.LanguagesOf).Distinct().ToList();
        Assert.Contains("en", between);
        Assert.Contains("es", between);
    }

    [Fact]
    public void Lerp_reports_the_language_of_every_rendered_word_over_progress()
    {
        var lerp = new TextLerp("cold", "caliente", new Navigator(EnglishAndSpanish(), Gradient));

        var seen = new HashSet<string>();
        for (int s = 0; s <= 20; s++)
        {
            var word = Assert.Single(lerp.Sample(s / 20f).Elements);
            Assert.NotEmpty(word.Languages); // every rendered word is a word of the loaded languages
            foreach (var language in word.Languages)
                seen.Add(language);
        }

        // Scrubbing the whole lerp passes through both languages.
        Assert.Contains("en", seen);
        Assert.Contains("es", seen);
    }

    [Fact]
    public void Each_element_with_its_languages_sits_exactly_in_the_text()
    {
        var lerp = new TextLerp("cold hot", "caliente frío", new Navigator(EnglishAndSpanish(), Gradient));

        for (int s = 0; s <= 10; s++)
        {
            var result = lerp.Sample(s / 10f);
            ElementAssert.SitInTheText(result);
            Assert.All(result.Elements, e => Assert.NotEmpty(e.Languages));
        }
    }

    [Fact]
    public void Without_a_language_aware_space_no_element_has_languages()
    {
        var lerp = new TextLerp("cat", "dog", new Navigator(RealData.Orthographic("en")));

        Assert.All(lerp.Sample(0.5f).Elements, e => Assert.Empty(e.Languages));
    }
}
