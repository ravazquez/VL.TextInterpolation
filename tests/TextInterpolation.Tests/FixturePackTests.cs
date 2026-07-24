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

        var space = SemanticSpace.Load(_path.P1());
        Assert.Equal(16, space.Elements.Count);
        Assert.Equal("en", Assert.Single(space.LanguagesOf("one")));
        Assert.Equal("es", Assert.Single(space.LanguagesOf("uno")));

        // A gradient journey across the arc advances through real fixture words.
        var nav = new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 6));
        var path = nav.Travel(Route.Between("one", "eight"));
        Assert.Equal("one", path[0]);
        Assert.Equal("eight", path[^1]);
        Assert.True(path.Count >= 4, $"journey too thin: {string.Join(" → ", path)}");
        Assert.All(path, w => Assert.True(space.CoordinateOf(w) is not null));
    }

    [Fact]
    public void Modular_packs_combine_symmetrically_in_any_order()
    {
        // One pack per language; loading [en, es] and [es, en] must give identical spaces.
        var store = FixtureStore();
        var en = new WordVectors();
        var es = new WordVectors();
        for (int row = 0; row < store.Count; row++)
        {
            var target = store.LanguageAt(row) == "en" ? en : es;
            target.Add(store.WordAt(row), store.LanguageAt(row), (float[])store.RawVector(row).Clone());
        }

        string enPath = _path + ".en";
        string esPath = _path + ".es";
        try
        {
            SemanticPack.Save(enPath, en, new IvfIndex(en));
            SemanticPack.Save(esPath, es, new IvfIndex(es));

            var ab = SemanticSpace.Load(new[] { enPath, esPath }.Ps());
            var ba = SemanticSpace.Load(new[] { esPath, enPath }.Ps());

            Assert.Equal(16, ab.Elements.Count);
            Assert.Equal("en", Assert.Single(ab.LanguagesOf("one")));
            Assert.Equal("es", Assert.Single(ab.LanguagesOf("uno")));
            Assert.Equal(ab.Distance("one", "ocho"), ba.Distance("one", "ocho")); // order means nothing
            Assert.Equal(ab.Distance("uno", "eight"), ba.Distance("uno", "eight"));

            // And the languages selection narrows the combination.
            Assert.Equal(8, SemanticSpace.Load(new[] { enPath, esPath }.Ps(), new[] { "es" }).Elements.Count);
        }
        finally
        {
            if (File.Exists(enPath)) File.Delete(enPath);
            if (File.Exists(esPath)) File.Delete(esPath);
        }
    }

    [Fact]
    public void TextLerp_over_a_loaded_pack_attaches_language_results()
    {
        var vectors = FixtureStore();
        SemanticPack.Save(_path, vectors, new IvfIndex(vectors));
        var space = SemanticSpace.Load(_path.P1());

        var lerp = new TextLerp("one two", "ocho siete",
            new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 4)));

        for (int i = 0; i <= 10; i++)
        {
            var result = lerp.Sample(i / 10f);
            var languages = result.Get<LanguageResult>();
            Assert.NotNull(languages); // language-aware space in the mix → component present
            foreach (var word in languages!.Words)
                Assert.All(word.Languages, l => Assert.True(l is "en" or "es", $"unexpected language '{l}' for '{word.Word}'"));
        }
        Assert.Equal("one two", lerp.Sample(0f).Text);
        Assert.Equal("ocho siete", lerp.Sample(1f).Text);
    }
}
