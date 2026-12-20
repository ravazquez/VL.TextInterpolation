using System.Collections.Concurrent;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests run on the project's real data. Missing data is a FAILURE, never a skip: a green run
/// must mean the real semantic, phonetic, rarity and profanity packs were actually exercised (docs/DATA.md).
/// The data is the repository's own (src/Data) or, without one, what the PackBuilder node built
/// in its default folder.
/// </summary>
internal static class RealData
{
    /// <summary>
    /// The supported languages. Every one has the same features (packs for every space, an
    /// alphabet, look-alikes, letter-to-sound) and the parity tests check each one; adding a
    /// language starts here (docs/DATA.md).
    /// </summary>
    public static readonly string[] Languages = { "en", "es", "de", "fr", "it", "ru", "pt" };

    public static void Require(bool present, string message)
    {
        if (!present)
            Assert.Fail($"{message} in {Processed}. Tests run on real data and never skip: build the packs of all seven languages with the PackBuilder node, or by hand (docs/DATA.md).");
    }

    /// <summary>The repository's root folder.</summary>
    public static readonly string Repository = Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static readonly bool InRepository = Directory.Exists(Path.Combine(Repository, "src", "Data", "processed"));

    /// <summary>The packs: src/Data/processed, or the packs the PackBuilder node built.</summary>
    public static readonly string Processed = InRepository
        ? Path.Combine(Repository, "src", "Data", "processed")
        : Path.Combine(VL.TextInterpolation.Packs.PackBuilder.DefaultFolder, "packs");

    /// <summary>The untouched downloads: src/Data/sources, or the PackBuilder node's.</summary>
    public static readonly string Sources = InRepository
        ? Path.Combine(Repository, "src", "Data", "sources")
        : Path.Combine(VL.TextInterpolation.Packs.PackBuilder.DefaultFolder, "sources");

    public static string SemanticPackPath(string lang) => Path.Combine(Processed, "semantic", $"{lang}.sempack");

    public static string PhoneticPackPath(string lang) => Path.Combine(Processed, "phonetic", $"{lang}.txt");

    public static string RarityPackPath(string lang) => Path.Combine(Processed, "rarity", $"{lang}.txt");

    public static string ProfanityPackPath(string lang) => Path.Combine(Processed, "profanity", $"{lang}.txt");

    /// <summary>The profanity packs of exactly these languages, combined.</summary>
    public static Profanity LoadProfanity(params string[] langs)
    {
        foreach (var lang in langs)
            Require(File.Exists(ProfanityPackPath(lang)), $"{lang}.txt profanity pack not built");
        return Profanity.Load(langs.Select(ProfanityPackPath).ToArray().Ps());
    }

    private static readonly ConcurrentDictionary<string, Phonetic> SoundCache = new();
    private static readonly ConcurrentDictionary<string, Semantic> MeaningCache = new();
    private static readonly ConcurrentDictionary<string, Orthographic> SpellingCache = new();
    private static readonly ConcurrentDictionary<string, Visual> LookCache = new();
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
    /// A language's real pronunciations, each word split into its phonemes, read once for the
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
    /// A language's real vocabulary: the words of its semantic pack, which is what a patch hands
    /// <see cref="Spaces.Orthographic"/> and <see cref="Spaces.Visual"/> (README).
    /// </summary>
    public static IReadOnlyList<string> Vocabulary(string lang) => LoadSemantic(lang).Elements;

    /// <summary>Orthographic over a language's real vocabulary, built once for the whole run.</summary>
    public static Orthographic Orthographic(string lang)
        => SpellingCache.GetOrAdd(lang, _ => new Orthographic(Vocabulary(lang)));

    /// <summary>Visual over a language's real vocabulary, built once for the whole run.</summary>
    public static Visual Visual(string lang)
        => LookCache.GetOrAdd(lang, _ => new Visual(Vocabulary(lang)));

    /// <summary>How many letters change between two words: an Orthographic distance in letters.</summary>
    public static int LetterEdits(string a, string b)
        => (int)Math.Round(Orthographic("en").Distance(a, b) * Math.Max(a.Length, b.Length));

    private static string SelectionKey(string[] langs) => string.Join(",", langs.OrderBy(l => l, StringComparer.Ordinal));
}
