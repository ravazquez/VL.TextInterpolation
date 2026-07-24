using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using VL.TextInterpolation.Semantic;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The founding cross-lingual promise (docs/DESIGN.md §0, §11): with a multilingual store, a
/// journey roams across languages by meaning, and the result reports which language each rendered
/// word is in. Uses a synthetic two-language store shaped like Numberbatch: translations sit next
/// to each other in one shared space.
/// </summary>
public class MultilingualJourneyTests
{
    // A temperature arc from cold (0°) to hot (90°) with English and Spanish words interleaved —
    // each Spanish word sits right next to its concept, slightly offset, like aligned embeddings.
    private static SemanticSpace TwoLanguageSpace()
    {
        var v = new WordVectors();
        void Add(string word, string lang, double degrees)
            => v.Add(word, lang, new[] { (float)Math.Cos(degrees * Math.PI / 180), (float)Math.Sin(degrees * Math.PI / 180) });

        Add("cold", "en", 0);
        Add("frío", "es", 6);
        Add("cool", "en", 30);
        Add("fresco", "es", 36);
        Add("warm", "en", 60);
        Add("cálido", "es", 66);
        Add("hot", "en", 90);
        Add("caliente", "es", 96);
        return new SemanticSpace(v, buildIndex: false);
    }

    private static readonly NavigatorOptions Gradient = new(Mode: TravelMode.Gradient);

    [Fact]
    public void Gradient_journey_crosses_languages()
    {
        var space = TwoLanguageSpace();
        var nav = new Navigator(space, Gradient);

        var path = nav.Travel(Route.Between("cold", "caliente"));

        Assert.Equal("cold", path[0]);
        Assert.Equal("caliente", path[^1]);

        var languages = path.SelectMany(space.LanguagesOf).Distinct().ToList();
        Assert.Contains("en", languages);
        Assert.Contains("es", languages);

        // The interior actually bridges through both languages' words, in meaning order.
        Assert.True(path.Count >= 4, $"expected a real bridge, got: {string.Join(" → ", path)}");
    }

    [Fact]
    public void Lerp_reports_the_language_of_every_rendered_word_over_progress()
    {
        var nav = new Navigator(TwoLanguageSpace(), Gradient);
        var lerp = new TextLerp("cold", "caliente", nav);

        var seen = new HashSet<string>();
        for (int s = 0; s <= 20; s++)
        {
            var langs = lerp.Sample(s / 20f).Get<LanguageResult>();
            Assert.NotNull(langs);
            foreach (var w in langs!.Words)
                foreach (var language in w.Languages)
                    seen.Add(language);
        }

        // Scrubbing the whole lerp passes through both languages.
        Assert.Contains("en", seen);
        Assert.Contains("es", seen);
    }

    [Fact]
    public void Language_char_ranges_slice_the_text_exactly()
    {
        var nav = new Navigator(TwoLanguageSpace(), Gradient);
        var lerp = new TextLerp("cold hot", "caliente frío", nav);

        for (int s = 0; s <= 10; s++)
        {
            var result = lerp.Sample(s / 10f);
            var langs = result.Get<LanguageResult>();
            Assert.NotNull(langs);

            foreach (var w in langs!.Words)
                Assert.Equal(w.Word, result.Text.Substring(w.CharStart, w.CharLength));
        }
    }

    [Fact]
    public void Language_result_is_honestly_absent_without_a_language_aware_space()
    {
        var ortho = new OrthographicSpace(new[] { "cat", "cot", "dog" });
        var lerp = new TextLerp("cat", "dog", new Navigator(ortho));

        Assert.Null(lerp.Sample(0.5f).Get<LanguageResult>());
    }
}
