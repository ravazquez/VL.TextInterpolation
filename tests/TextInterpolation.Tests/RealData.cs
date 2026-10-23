using System.Collections.Concurrent;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests run on the project's real data. Missing data is a FAILURE, never a skip — a green run
/// must mean the real semantic, phonetic and rarity packs were actually exercised (docs/DATA.md).
/// </summary>
internal static class RealData
{
    /// <summary>
    /// The supported languages. Every one has the same features — packs for every space, an
    /// alphabet, look-alikes, letter-to-sound — and the parity tests check each one; adding a
    /// language starts here (docs/DATA.md).
    /// </summary>
    public static readonly string[] Languages = { "en", "es", "de", "fr", "it", "ru", "pt" };

    public static void Require(bool present, string message)
    {
        if (!present)
            Assert.Fail($"{message} — tests run on real data and never skip; build it per docs/DATA.md.");
    }

    /// <summary>src/Data/processed — what PackBuilder builds and the runtime loads.</summary>
    public static readonly string Processed = Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Data", "processed"));

    /// <summary>src/Data/sources — the untouched downloads.</summary>
    public static readonly string Sources = Path.GetFullPath(Path.Combine(Processed, "..", "sources"));

    public static string SemanticPackPath(string lang) => Path.Combine(Processed, "semantic", $"{lang}.sempack");

    public static string PhoneticPackPath(string lang) => Path.Combine(Processed, "phonetic", $"{lang}.txt");

    public static string RarityPackPath(string lang) => Path.Combine(Processed, "rarity", $"{lang}.txt");

    private static readonly ConcurrentDictionary<string, Phonetic> SoundCache = new();
    private static readonly ConcurrentDictionary<string, Semantic> MeaningCache = new();
    private static readonly ConcurrentDictionary<(string, int), Orthographic> SpellingCache = new();
    private static readonly ConcurrentDictionary<(string, int), Visual> LookCache = new();
    private static readonly ConcurrentDictionary<string, (string Word, Phonemes.Phoneme[] Sounds)[]> PronunciationCache = new();

    /// <summary>
    /// The phonetic space over exactly these languages' real phonetic packs, loaded once per
    /// language set for the whole run (order-invariance tests call <see cref="Phonetic.Load"/> themselves).
    /// </summary>
    public static Phonetic LoadPhonetic(params string[] langs)
    {
        foreach (var lang in langs)
            Require(File.Exists(PhoneticPackPath(lang)), $"{lang}.txt phonetic pack not built");
        return SoundCache.GetOrAdd(SelectionKey(langs),
            _ => Phonetic.Load(langs.Select(PhoneticPackPath).ToArray().Ps()));
    }

    /// <summary>
    /// A language's real pronunciations, each word split into its phonemes — read once for the
    /// whole run; the ground truth the sound tests measure the coordinates and proposals against.
    /// </summary>
    public static (string Word, Phonemes.Phoneme[] Sounds)[] Pronunciations(string lang)
    {
        Require(File.Exists(PhoneticPackPath(lang)), $"{lang}.txt phonetic pack not built");
        return PronunciationCache.GetOrAdd(lang,
            l => PhoneticPack.Load(PhoneticPackPath(l)).Select(r => (r.Word, Phonemes.Split(r.Ipa))).ToArray());
    }

    /// <summary>
    /// The semantic space over exactly these languages' real semantic packs, loaded once per
    /// language set for the whole run (order-invariance tests call <see cref="Semantic.Load"/> themselves).
    /// </summary>
    public static Semantic LoadSemantic(params string[] langs)
    {
        foreach (var lang in langs)
            Require(File.Exists(SemanticPackPath(lang)), $"{lang}.sempack semantic pack not built");
        return MeaningCache.GetOrAdd(SelectionKey(langs),
            _ => Semantic.Load(langs.Select(SemanticPackPath).ToArray().Ps()));
    }

    /// <summary>
    /// A language's real vocabulary: the words of its semantic pack — what a patch hands
    /// <see cref="Spaces.Orthographic"/> and <see cref="Spaces.Visual"/> (README).
    /// </summary>
    public static IReadOnlyList<string> Vocabulary(string lang) => LoadSemantic(lang).Elements;

    /// <summary>Orthographic over a language's real vocabulary, built once per setting for the whole run.</summary>
    public static Orthographic Orthographic(string lang, int maxEditDistance = 2)
        => SpellingCache.GetOrAdd((lang, maxEditDistance), _ => new Orthographic(Vocabulary(lang), maxEditDistance));

    /// <summary>Visual over a language's real vocabulary, built once per setting for the whole run.</summary>
    public static Visual Visual(string lang, int maxEditDistance = 2)
        => LookCache.GetOrAdd((lang, maxEditDistance), _ => new Visual(Vocabulary(lang), maxEditDistance));

    /// <summary>How many letters change between two words — an Orthographic distance in letters.</summary>
    public static int LetterEdits(string a, string b)
        => (int)Math.Round(Orthographic("en").Distance(a, b) * Math.Max(a.Length, b.Length));

    private static string SelectionKey(string[] langs) => string.Join(",", langs.OrderBy(l => l, StringComparer.Ordinal));
}
