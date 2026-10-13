using VL.TextInterpolation;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Semantic;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Poem-to-poem journeys on REAL data (gitignored; skipped when absent), with the vocabulary
/// restricted to exactly the relevant languages: English→English uses English-only data,
/// Spanish→English uses Spanish+English only — semantic and phonetic tested separately.
/// Contract-level: exact endpoints, structural sanity across a full sweep, and every
/// in-between word provably from an allowed language.
/// </summary>
public class RealPoemTests
{
    private static readonly string DataDir = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Data", "processed");

    private static string EnPack => Path.Combine(DataDir, "numberbatch", "en.sempack");
    private static string[] AllPacks => new[] { "en", "es", "de", "it", "fr", "ru" }
        .Select(l => Path.Combine(DataDir, "numberbatch", $"{l}.sempack")).ToArray();
    private static string IpaDir => Path.Combine(DataDir, "ipa-dict");

    private static readonly Lazy<SemanticSpace> En = new(() => SemanticSpace.Load(EnPack.P1()));
    private static readonly Lazy<SemanticSpace> Six = new(() => SemanticSpace.Load(AllPacks.Ps()));

    // Spanish+English semantic space: the 6-language pack restricted to exactly those languages.
    private static readonly Lazy<SemanticSpace> EsEn = new(() => Six.Value.ForLanguages("es", "en"));

    private const string EnSource = "the cold moon\nthe long night";
    private const string EnTarget = "a warm sun,\nthe bright day";
    private const string EsSource = "la luna blanca\nla noche negra";

    private static readonly NavigatorOptions Meaning =
        new(Mode: TravelMode.Gradient, MinStep: 0.15f, StepBudget: 6);
    private static readonly NavigatorOptions Sound =
        new(Mode: TravelMode.Walk, BeamWidth: 8, Stride: 3f, MinStep: 0.02f, ProposalsPerStep: 32, StepBudget: 8, Drift: 0.15f);

    // ── 1. poem → poem, same language (English only) ──

    [Fact]
    public void English_poem_to_english_poem_by_meaning()
    {
        RealData.Require(File.Exists(EnPack), "en.sempack not built (see docs/DATA.md)");

        var lerp = new TextLerp(EnSource, EnTarget, new Navigator(En.Value, Meaning));
        var journeyWords = SweepAndCheck(lerp, EnSource, EnTarget);

        AssertLanguages(journeyWords, En.Value.Vectors, "en");
        Assert.True(journeyWords.Count > 0, "a meaning journey between these poems should pass through real words");
    }

    [Fact]
    public void English_poem_to_english_poem_by_sound()
    {
        RealData.Require(File.Exists(EnPack), "en.sempack not built (see docs/DATA.md)");
        RealData.Require(File.Exists(Path.Combine(IpaDir, "en.txt")), "en.txt IPA data missing (see docs/DATA.md)");

        var phonetic = PhoneticSpace.Load(IpaDir.P(), En.Value.Vectors.Words, files: new[] { "en.txt" });
        var lerp = new TextLerp(EnSource, EnTarget, new Navigator(phonetic, Sound));
        var journeyWords = SweepAndCheck(lerp, EnSource, EnTarget);

        AssertLanguages(journeyWords, En.Value.Vectors, "en");
    }

    // ── 2. poem → poem across languages (Spanish → English only) ──

    [Fact]
    public void Spanish_poem_to_english_poem_by_meaning()
    {
        RealData.Require(AllPacks.All(File.Exists), "per-language packs not built (see docs/DATA.md)");

        var lerp = new TextLerp(EsSource, EnTarget, new Navigator(EsEn.Value, Meaning));
        var journeyWords = SweepAndCheck(lerp, EsSource, EnTarget);

        // Every in-between word belongs to Spanish or English — no third language can leak,
        // because the space itself only contains those two.
        AssertLanguages(journeyWords, EsEn.Value.Vectors, "es", "en");
        Assert.True(journeyWords.Count > 0, "the crossing should pass through real words");
    }

    [Fact]
    public void Spanish_poem_to_english_poem_by_sound()
    {
        RealData.Require(AllPacks.All(File.Exists), "per-language packs not built (see docs/DATA.md)");
        RealData.Require(File.Exists(Path.Combine(IpaDir, "es.txt")), "es.txt IPA data missing (see docs/DATA.md)");

        var phonetic = PhoneticSpace.Load(IpaDir.P(), EsEn.Value.Vectors.Words,
            files: new[] { "en.txt", "es.txt" });

        var lerp = new TextLerp(EsSource, EnTarget, new Navigator(phonetic, Sound));
        var journeyWords = SweepAndCheck(lerp, EsSource, EnTarget);

        AssertLanguages(journeyWords, EsEn.Value.Vectors, "es", "en"); // judge against the space actually navigated
    }

    // ── helpers ──

    /// <summary>
    /// Samples the whole journey: endpoints must be byte-exact, every sample structurally
    /// sound (cells 1:1 with text, no stacked blank lines, no stray edges). Returns the
    /// distinct in-between words — everything that is not a token of either poem.
    /// </summary>
    private static HashSet<string> SweepAndCheck(TextLerp lerp, string source, string target)
    {
        Assert.Equal(source, lerp.Sample(0f).Text);
        Assert.Equal(target, lerp.Sample(1f).Text);

        var endpointTokens = new HashSet<string>(
            Tokens(source).Concat(Tokens(target)), StringComparer.OrdinalIgnoreCase);
        var inBetween = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i <= 200; i++)
        {
            var result = lerp.Sample(i / 200f);
            Assert.Equal(result.Text.Length, result.Core!.Cells.Count);
            Assert.DoesNotContain("\n\n\n", result.Text);
            Assert.False(result.Text.StartsWith('\n') || result.Text.EndsWith('\n'));

            foreach (var word in Tokens(result.Text))
                if (!endpointTokens.Contains(word))
                    inBetween.Add(word);
        }
        return inBetween;
    }

    /// <summary>Every in-between word must belong to one of the allowed languages.</summary>
    private static void AssertLanguages(HashSet<string> words, WordVectors vectors, params string[] allowed)
    {
        foreach (var word in words)
        {
            // Every reading of every in-between word must be from an allowed language.
            var languages = vectors.LanguagesOf(word);
            Assert.True(languages.Count > 0, $"'{word}' is not in the space at all");
            foreach (var language in languages)
                Assert.True(allowed.Contains(language),
                    $"'{word}' has a reading in '{language}', outside [{string.Join(",", allowed)}]");
        }
    }

    /// <summary>Words of a text, stripped of decoration (punctuation riding the words).</summary>
    private static IEnumerable<string> Tokens(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().TrimStart('“', '"', '(', '¿', '¡').TrimEnd(',', '.', '!', '?', ')', '”', '"', '-'))
            .Where(t => t.Length > 0);

}
