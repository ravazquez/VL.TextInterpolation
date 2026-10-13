using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Poem-to-poem journeys on REAL data (missing data fails), with the vocabulary restricted
/// to exactly the relevant languages: English→English loads English only, Spanish→English
/// loads Spanish+English only — semantic and phonetic tested separately, each judged by the
/// space actually navigated. Contract-level: exact endpoints, structural sanity across a
/// full sweep, and every in-between word provably from an allowed language.
/// </summary>
public class RealPoemTests
{
    private static string EnPack => RealData.SemanticPackPath("en");
    private static string[] EsEnPacks => new[] { RealData.SemanticPackPath("es"), RealData.SemanticPackPath("en") };

    private static readonly Lazy<Semantic> En = new(() => Semantic.Load(EnPack.P1()));
    private static readonly Lazy<Semantic> EsEn = new(() => Semantic.Load(EsEnPacks.Ps()));

    private const string EnSource = "the cold moon\nthe long night";
    private const string EnTarget = "a warm sun,\nthe bright day";
    private const string EsSource = "la luna blanca\nla noche negra";

    private static readonly NavigatorOptions Meaning =
        new(Mode: TravelMode.Gradient, MinStep: 0.15f, StepBudget: 6);
    private static readonly NavigatorOptions Sound =
        new(Mode: TravelMode.Walk, BeamWidth: 8, Stride: 0.6f, MinStep: 0.02f, ProposalsPerStep: 32, StepBudget: 8, Drift: 0.15f);

    // ── 1. poem → poem, same language (English only) ──

    [Fact]
    public void English_poem_to_english_poem_by_meaning()
    {
        RealData.Require(File.Exists(EnPack), "en.sempack not built (see docs/DATA.md)");

        var lerp = new TextLerp(EnSource, EnTarget, new Navigator(En.Value, Meaning));
        var journeyWords = SweepAndCheck(lerp, EnSource, EnTarget);

        AssertLanguages(journeyWords, En.Value, "en");
        Assert.True(journeyWords.Count > 0, "a meaning journey between these poems should pass through real words");
    }

    [Fact]
    public void English_poem_to_english_poem_by_sound()
    {
        var phonetic = RealData.LoadPhonetic("en");
        var lerp = new TextLerp(EnSource, EnTarget, new Navigator(phonetic, Sound));
        var journeyWords = SweepAndCheck(lerp, EnSource, EnTarget);

        AssertLanguages(journeyWords, phonetic, "en");
    }

    // ── 2. poem → poem across languages (Spanish → English only) ──

    [Fact]
    public void Spanish_poem_to_english_poem_by_meaning()
    {
        RealData.Require(EsEnPacks.All(File.Exists), "es/en packs not built (see docs/DATA.md)");

        var lerp = new TextLerp(EsSource, EnTarget, new Navigator(EsEn.Value, Meaning));
        var journeyWords = SweepAndCheck(lerp, EsSource, EnTarget);

        // Every in-between word belongs to Spanish or English — no third language can leak,
        // because the space itself only contains those two.
        AssertLanguages(journeyWords, EsEn.Value, "es", "en");
        Assert.True(journeyWords.Count > 0, "the crossing should pass through real words");
    }

    [Fact]
    public void Spanish_poem_to_english_poem_by_sound()
    {
        var phonetic = RealData.LoadPhonetic("es", "en");

        var lerp = new TextLerp(EsSource, EnTarget, new Navigator(phonetic, Sound));
        var journeyWords = SweepAndCheck(lerp, EsSource, EnTarget);

        AssertLanguages(journeyWords, phonetic, "es", "en"); // judged by the space actually navigated
    }

    // ── helpers ──

    /// <summary>
    /// Samples the whole journey: endpoints must be byte-exact, every sample structurally
    /// sound (the characters spell the text exactly, no stacked blank lines, no stray edges). Returns the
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
            Assert.Equal(result.Text, string.Concat(result.Characters.Select(c => c.Text))); // the characters spell the text exactly
            Assert.DoesNotContain("\n\n\n", result.Text);
            Assert.False(result.Text.StartsWith('\n') || result.Text.EndsWith('\n'));

            foreach (var word in Tokens(result.Text))
                if (!endpointTokens.Contains(word))
                    inBetween.Add(word);
        }
        return inBetween;
    }

    /// <summary>Every in-between word must belong to one of the allowed languages.</summary>
    private static void AssertLanguages(HashSet<string> words, ILanguageAware space, params string[] allowed)
    {
        foreach (var word in words)
        {
            // Every reading of every in-between word must be from an allowed language.
            var languages = space.LanguagesOf(word);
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
