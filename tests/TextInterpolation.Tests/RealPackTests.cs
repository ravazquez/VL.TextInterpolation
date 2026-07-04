using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Quality checks against the REAL semantic packs (gitignored; skipped when absent). These are the
/// tests that say how good the actual results are: lemma-clean vocabulary, structurally sound
/// gradient journeys, and cross-lingual bridges on the 5-language pack.
/// </summary>
public class RealPackTests
{
    private static readonly string PackDir = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Data", "numberbatch");

    private static string EnPack => Path.Combine(PackDir, "en-common.sempack");
    private static string MultiPack => Path.Combine(PackDir, "5lang-common.sempack");

    // Load each pack at most once for the whole class.
    private static readonly Lazy<SemanticSpace> En = new(() => SemanticSpace.Load(EnPack));
    private static readonly Lazy<SemanticSpace> Multi = new(() => SemanticSpace.Load(MultiPack));

    [SkippableFact]
    public void English_pack_is_lemma_clean()
    {
        Skip.IfNot(File.Exists(EnPack), "en-common.sempack not built (see docs/DATA.md)");
        var vectors = En.Value.Vectors;

        // Lemmas present…
        foreach (var w in new[] { "cat", "dog", "house", "run", "night" })
            Assert.True(vectors.Contains(w), $"expected lemma '{w}' in the pack");

        // …their inflected forms filtered out by the data pipeline (no stemming in the engine),
        // including irregulars like "ran". (Forms that are ALSO lemmas — "running" the noun —
        // rightly survive: that's the homograph rule.)
        foreach (var w in new[] { "cats", "dogs", "houses", "ran", "nights" })
            Assert.False(vectors.Contains(w), $"inflected form '{w}' leaked into the pack");

        // …and no ConceptNet compound nodes.
        Assert.False(vectors.Contains("pet_animal"));
    }

    [SkippableFact]
    public void English_gradient_journeys_are_structurally_sound()
    {
        Skip.IfNot(File.Exists(EnPack), "en-common.sempack not built (see docs/DATA.md)");
        var space = En.Value;
        var nav = new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f));

        foreach (var (a, b) in new[] { ("cat", "dog"), ("day", "night"), ("water", "fire") })
        {
            var path = nav.Travel(Route.Between(a, b));

            Assert.Equal(a, path[0]);
            Assert.Equal(b, path[^1]);
            Assert.True(path.Count >= 5, $"{a}→{b} too thin: {string.Join(" → ", path)}");
            Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());

            // Every waypoint is a usable word (letters only, no compounds/junk)…
            Assert.All(path, w => Assert.True(w.Length > 1 && w.All(char.IsLetter), $"junk word '{w}' in {a}→{b}"));

            // …and each step is a genuinely distinct concept (MinStep honoured).
            for (int i = 1; i < path.Count - 1; i++)
                Assert.True(space.Distance(path[i - 1], path[i]) >= 0.15f - 1e-3f,
                    $"near-duplicate step {path[i - 1]} → {path[i]} in {a}→{b}");
        }
    }

    [SkippableFact]
    public void Multilingual_pack_bridges_across_languages()
    {
        Skip.IfNot(File.Exists(MultiPack), "5lang-common.sempack not built (see docs/DATA.md)");
        var space = Multi.Value;
        var nav = new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f));

        // Journeys between different-language endpoints must produce real bridges…
        foreach (var (a, b) in new[] { ("hund", "gatto"), ("agua", "feuer") })
        {
            var path = nav.Travel(Route.Between(a, b));
            Assert.True(path.Count >= 5, $"{a}→{b} found no bridge: {string.Join(" → ", path)}");
        }

        // …and roam through several languages on the way.
        var journey = nav.Travel(Route.Between("love", "amour"));
        var languages = journey.Select(space.LanguageOf).Where(l => l.Length > 0).Distinct().ToList();
        Assert.True(languages.Count >= 2,
            $"expected a multilingual bridge, got [{string.Join(",", languages)}]: {string.Join(" → ", journey)}");
    }

    [SkippableFact]
    public void Multilingual_pack_tags_languages()
    {
        Skip.IfNot(File.Exists(MultiPack), "5lang-common.sempack not built (see docs/DATA.md)");
        var vectors = Multi.Value.Vectors;

        Assert.Equal("de", vectors.LanguageOf("hund"));
        Assert.Equal("it", vectors.LanguageOf("gatto"));
        Assert.Equal("en", vectors.LanguageOf("dog"));
    }
}
