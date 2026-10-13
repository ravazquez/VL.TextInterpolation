using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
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
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Data", "processed", "numberbatch");

    private static string EnPack => Path.Combine(PackDir, "en.sempack");
    private static string[] AllPacks => new[] { "en", "es", "de", "fr", "it", "ru", "pt" }
        .Select(l => Path.Combine(PackDir, $"{l}.sempack")).ToArray();

    // Load each pack at most once for the whole class.
    private static readonly Lazy<SemanticSpace> En = new(() => SemanticSpace.Load(EnPack.P1()));
    private static readonly Lazy<SemanticSpace> Multi = new(() => SemanticSpace.Load(AllPacks.Ps()));

    [Fact]
    public void Pack_order_never_changes_real_journeys()
    {
        RealData.Require(AllPacks.All(File.Exists), "per-language packs not built (see docs/DATA.md)");
        var forward = Multi.Value;
        var reversed = SemanticSpace.Load(AllPacks.Reverse().ToArray().Ps());

        Assert.Equal(forward.Elements, reversed.Elements);
        foreach (var probe in new[] { "gift", "casa", "come", "night" })
            Assert.Equal(forward.Propose(probe, 8), reversed.Propose(probe, 8));

        foreach (var mode in new[] { TravelMode.Gradient, TravelMode.Walk })
        {
            var options = new NavigatorOptions(Mode: mode, MinStep: 0.15f);
            foreach (var (from, to) in new[] { ("gift", "poison"), ("casa", "house"), ("night", "love") })
                Assert.Equal(
                    new Navigator(forward, options).Travel(Route.Between(from, to)),
                    new Navigator(reversed, options).Travel(Route.Between(from, to)));
        }
    }

    [Fact]
    public void Close_pairs_journey_and_every_journey_approaches_monotonically()
    {
        RealData.Require(File.Exists(EnPack), "en.sempack not built (see docs/DATA.md)");
        var space = En.Value;
        var nav = new Navigator(space, new NavigatorOptions(Mode: TravelMode.Gradient, MinStep: 0.15f, StepBudget: 8));

        // Close pairs (king~queen is 0.08 apart) must still be journeys, not a single jump.
        foreach (var (a, b) in new[] { ("king", "queen"), ("cat", "dog"), ("day", "night") })
        {
            var path = nav.Travel(Route.Between(a, b));
            Assert.True(path.Count >= 4, $"{a}→{b} collapsed: {string.Join(" → ", path)}");
        }

        // Once a journey has left its start, it never steps away from its destination again.
        foreach (var (a, b) in new[] { ("king", "queen"), ("pencil", "ocean"), ("winter", "music"), ("love", "hate") })
        {
            var path = nav.Travel(Route.Between(a, b));
            for (int i = 2; i < path.Count; i++)
                Assert.True(space.Distance(path[i], b) < space.Distance(path[i - 1], b),
                    $"{a}→{b} steps away from the goal at {path[i - 1]} → {path[i]}: {string.Join(" → ", path)}");
        }
    }

    [Fact]
    public void English_pack_is_lemma_clean()
    {
        RealData.Require(File.Exists(EnPack), "en.sempack not built (see docs/DATA.md)");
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

    [Fact]
    public void English_gradient_journeys_are_structurally_sound()
    {
        RealData.Require(File.Exists(EnPack), "en.sempack not built (see docs/DATA.md)");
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

    [Fact]
    public void Multilingual_pack_bridges_across_languages()
    {
        RealData.Require(AllPacks.All(File.Exists), "per-language packs not built (see docs/DATA.md)");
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
        var languages = journey.SelectMany(space.LanguagesOf).Distinct().ToList();
        Assert.True(languages.Count >= 2,
            $"expected a multilingual bridge, got [{string.Join(",", languages)}]: {string.Join(" → ", journey)}");
    }

    [Fact]
    public void All_five_languages_are_substantially_present_and_lemma_filtered()
    {
        RealData.Require(AllPacks.All(File.Exists), "per-language packs not built (see docs/DATA.md)");
        var vectors = Multi.Value.Vectors;

        // Every language contributes a real share of the vocabulary (same pipeline as English).
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var word in vectors.Words)
        {
            var lang = vectors.LanguagesOf(word).FirstOrDefault(string.Empty);
            counts[lang] = counts.GetValueOrDefault(lang) + 1;
        }
        foreach (var lang in new[] { "en", "es", "de", "it", "fr" })
            Assert.True(counts.GetValueOrDefault(lang) >= 10_000,
                $"{lang}: only {counts.GetValueOrDefault(lang)} words made it into the pack");

        // Everyday words from each language are present…
        foreach (var w in new[] { "perro", "hund", "gatto", "chien", "agua", "feuer" })
            Assert.True(vectors.Contains(w), $"expected '{w}' in the pack");

        // …and each language's lemma list filtered its plurals, same as English.
        foreach (var w in new[] { "gatos", "gatti", "hunde", "chiens" })
            Assert.False(vectors.Contains(w), $"inflected form '{w}' leaked into the pack");
    }

    [Fact]
    public void Multilingual_pack_tags_languages()
    {
        RealData.Require(AllPacks.All(File.Exists), "per-language packs not built (see docs/DATA.md)");
        var vectors = Multi.Value.Vectors;

        // A spelling used by several languages honestly reports "mul" — languages are
        // symmetric, no one owns a spelling. Unambiguous spellings report their language.
        Assert.Contains("de", vectors.LanguagesOf("hund"));
        Assert.Contains("it", vectors.LanguagesOf("gatto"));
        Assert.Contains("en", vectors.LanguagesOf("dog"));
        Assert.Equal("ru", Assert.Single(vectors.LanguagesOf("собака"))); // Cyrillic cannot collide
    }
}
