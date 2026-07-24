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
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Data");

    private static string EnPack => Path.Combine(DataDir, "numberbatch", "en-common.sempack");
    private static string SixPack => Path.Combine(DataDir, "numberbatch", "6lang-common.sempack");
    private static string IpaDir => Path.Combine(DataDir, "ipa-dict");

    private static readonly Lazy<SemanticSpace> En = new(() => SemanticSpace.Load(EnPack));
    private static readonly Lazy<SemanticSpace> Six = new(() => SemanticSpace.Load(SixPack));

    // Spanish+English semantic space: the 6-language pack filtered to exactly those languages.
    private static readonly Lazy<SemanticSpace> EsEn = new(() => LanguageSubset(Six.Value, "es", "en"));

    private const string EnSource = "the cold moon\nthe long night";
    private const string EnTarget = "a warm sun,\nthe bright day";
    private const string EsSource = "la luna blanca\nla noche negra";

    private static readonly NavigatorOptions Meaning =
        new(Mode: TravelMode.Gradient, MinStep: 0.15f, StepBudget: 6);
    private static readonly NavigatorOptions Sound =
        new(Mode: TravelMode.Walk, BeamWidth: 8, Stride: 3f, MinStep: 0.02f, ProposalsPerStep: 32, StepBudget: 8, Drift: 0.15f);

    // ── 1. poem → poem, same language (English only) ──

    [SkippableFact]
    public void English_poem_to_english_poem_by_meaning()
    {
        Skip.IfNot(File.Exists(EnPack), "en-common.sempack not built (see docs/DATA.md)");

        var lerp = new TextLerp(EnSource, EnTarget, new Navigator(En.Value, Meaning));
        var journeyWords = SweepAndCheck(lerp, EnSource, EnTarget);

        AssertLanguages(journeyWords, En.Value.Vectors, "en");
        Assert.True(journeyWords.Count > 0, "a meaning journey between these poems should pass through real words");
    }

    [SkippableFact]
    public void English_poem_to_english_poem_by_sound()
    {
        Skip.IfNot(File.Exists(EnPack), "en-common.sempack not built (see docs/DATA.md)");
        Skip.IfNot(File.Exists(Path.Combine(IpaDir, "en_US.txt")), "en_US IPA data missing (see docs/DATA.md)");

        var phonetic = PhoneticSpace.Load(IpaSubdir("en_US.txt"), En.Value.Vectors.Words);
        var lerp = new TextLerp(EnSource, EnTarget, new Navigator(phonetic, Sound));
        var journeyWords = SweepAndCheck(lerp, EnSource, EnTarget);

        AssertLanguages(journeyWords, En.Value.Vectors, "en");
    }

    // ── 2. poem → poem across languages (Spanish → English only) ──

    [SkippableFact]
    public void Spanish_poem_to_english_poem_by_meaning()
    {
        Skip.IfNot(File.Exists(SixPack), "6lang-common.sempack not built (see docs/DATA.md)");

        var lerp = new TextLerp(EsSource, EnTarget, new Navigator(EsEn.Value, Meaning));
        var journeyWords = SweepAndCheck(lerp, EsSource, EnTarget);

        // Every in-between word belongs to Spanish or English — no third language can leak,
        // because the space itself only contains those two.
        AssertLanguages(journeyWords, EsEn.Value.Vectors, "es", "en");
        Assert.True(journeyWords.Count > 0, "the crossing should pass through real words");
    }

    [SkippableFact]
    public void Spanish_poem_to_english_poem_by_sound()
    {
        Skip.IfNot(File.Exists(SixPack), "6lang-common.sempack not built (see docs/DATA.md)");
        Skip.IfNot(File.Exists(Path.Combine(IpaDir, "es_ES.txt")), "es_ES IPA data missing (see docs/DATA.md)");

        var vocabulary = Six.Value.Vectors.Words
            .Where(w => Six.Value.Vectors.LanguageOf(w) is "es" or "en")
            .ToArray();
        var phonetic = PhoneticSpace.Load(IpaSubdir("en_US.txt", "es_ES.txt"), vocabulary);

        var lerp = new TextLerp(EsSource, EnTarget, new Navigator(phonetic, Sound));
        var journeyWords = SweepAndCheck(lerp, EsSource, EnTarget);

        AssertLanguages(journeyWords, Six.Value.Vectors, "es", "en");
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
            var language = vectors.LanguageOf(word);
            Assert.True(allowed.Contains(language),
                $"'{word}' (language '{language}') is not from an allowed language [{string.Join(",", allowed)}]");
        }
    }

    /// <summary>Words of a text, stripped of decoration (punctuation riding the words).</summary>
    private static IEnumerable<string> Tokens(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().TrimStart('“', '"', '(', '¿', '¡').TrimEnd(',', '.', '!', '?', ')', '”', '"', '-'))
            .Where(t => t.Length > 0);

    /// <summary>A stable scratch directory holding only the named IPA files — the language restriction.</summary>
    private static string IpaSubdir(params string[] files)
    {
        var dir = Path.Combine(Path.GetTempPath(), "vl-textinterp-tests-ipa-" +
            string.Join("+", files.Select(f => Path.GetFileNameWithoutExtension(f))));
        Directory.CreateDirectory(dir);
        foreach (var file in files)
            File.Copy(Path.Combine(IpaDir, file), Path.Combine(dir, file), overwrite: true);
        return dir;
    }

    /// <summary>A semantic space containing only the given languages' words (vectors copied via the chart).</summary>
    private static SemanticSpace LanguageSubset(SemanticSpace source, params string[] languages)
    {
        var subset = new WordVectors();
        for (int i = 0; i < source.Elements.Count; i++)
        {
            string word = source.Elements[i];
            string language = source.Vectors.LanguageOf(word);
            if (languages.Contains(language))
                subset.Add(word, language, (float[])source.CoordinateAt(i).Clone());
        }
        return new SemanticSpace(subset);
    }
}
