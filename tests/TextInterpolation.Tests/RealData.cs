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

    /// <summary>
    /// The phonetic space over exactly these languages' real phonetic packs, loaded once per
    /// language set for the whole run (order-invariance tests call <see cref="Phonetic.Load"/> themselves).
    /// </summary>
    public static Phonetic LoadPhonetic(params string[] langs)
    {
        foreach (var lang in langs)
            Require(File.Exists(PhoneticPackPath(lang)), $"{lang}.txt phonetic pack not built");
        return SoundCache.GetOrAdd(string.Join(",", langs.OrderBy(l => l, StringComparer.Ordinal)),
            _ => Phonetic.Load(langs.Select(PhoneticPackPath).ToArray().Ps()));
    }
}
