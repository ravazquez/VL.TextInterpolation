using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Results;
using VL.TextInterpolation.Semantic;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// The full pack pipeline, runnable ANYWHERE (no local data): a deterministic synthetic
/// multilingual store is built, saved as a .sempack, loaded back, and driven end to end —
/// gradient journeys, language results, TextLerp sampling. The real-data quality checks
/// stay in RealPackTests (skippable); this guards the pipeline itself in CI.
/// </summary>
public class FixturePackTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"fixture-{Guid.NewGuid():N}.sempack");

    public void Dispose()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }

    // Two languages laid out on an arc, aligned pairwise: each en word has an es twin
    // right next to it, and consecutive concepts are neighbours — journeys can advance
    // through either language.
    private static WordVectors FixtureStore()
    {
        string[] en = { "one", "two", "three", "four", "five", "six", "seven", "eight" };
        string[] es = { "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho" };

        var store = new WordVectors();
        for (int i = 0; i < en.Length; i++)
        {
            double angle = i * Math.PI / (2 * (en.Length - 1)); // quarter arc
            var v = new[] { (float)Math.Cos(angle), (float)Math.Sin(angle), 0f };
            var twin = new[] { (float)Math.Cos(angle + 0.02), (float)Math.Sin(angle + 0.02), 0.02f };
            store.Add(en[i], "en", v);
            store.Add(es[i], "es", twin);
        }
        return store;
    }

    [Fact]
    public void Pipeline_runs_end_to_end_from_a_saved_pack()
    {
        var vectors = FixtureStore();
        SemanticPack.Save(_path, vectors, new IvfIndex(vectors));

        var space = SemanticSpace.Load(_path);
        Assert.Equal(16, space.Elements.Count);
        Assert.Equal("en", space.LanguageOf("one"));
        Assert.Equal("es", space.LanguageOf("uno"));

        // A gradient journey across the arc advances through real fixture words.
        var nav = new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 6));
        var path = nav.Travel(Route.Between("one", "eight"));
        Assert.Equal("one", path[0]);
        Assert.Equal("eight", path[^1]);
        Assert.True(path.Count >= 4, $"journey too thin: {string.Join(" → ", path)}");
        Assert.All(path, w => Assert.True(space.CoordinateOf(w) is not null));
    }

    [Fact]
    public void TextLerp_over_a_loaded_pack_attaches_language_results()
    {
        var vectors = FixtureStore();
        SemanticPack.Save(_path, vectors, new IvfIndex(vectors));
        var space = SemanticSpace.Load(_path);

        var lerp = new TextLerp("one two", "ocho siete",
            new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 4)));

        for (int i = 0; i <= 10; i++)
        {
            var result = lerp.Sample(i / 10f);
            var languages = result.Get<LanguageResult>();
            Assert.NotNull(languages); // language-aware space in the mix → component present
            foreach (var word in languages!.Words)
                Assert.True(word.Language is null or "en" or "es", $"unexpected language tag for '{word.Word}'");
        }
        Assert.Equal("one two", lerp.Sample(0f).Text);
        Assert.Equal("ocho siete", lerp.Sample(1f).Text);
    }
}
