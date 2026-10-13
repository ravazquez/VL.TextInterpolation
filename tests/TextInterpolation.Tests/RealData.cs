using System.Collections.Concurrent;
using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests run on the project's real data. Missing data is a FAILURE, never a skip — a green run
/// must mean the real packs and pronunciation files were actually exercised (docs/DATA.md).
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

    public static string Pack(string lang) => Path.Combine(Processed, "numberbatch", $"{lang}.sempack");

    public static string Pronunciations(string lang) => Path.Combine(Processed, "ipa-dict", $"{lang}.txt");

    private static readonly ConcurrentDictionary<string, PhoneticSpace> SoundCache = new();

    /// <summary>
    /// The phonetic space over exactly these languages' real pronunciation files, loaded once per
    /// language set for the whole run (order-invariance tests call <see cref="PhoneticSpace.Load"/> themselves).
    /// </summary>
    public static PhoneticSpace Sound(params string[] langs)
    {
        foreach (var lang in langs)
            Require(File.Exists(Pronunciations(lang)), $"{lang}.txt pronunciations not built");
        return SoundCache.GetOrAdd(string.Join(",", langs.OrderBy(l => l, StringComparer.Ordinal)),
            _ => PhoneticSpace.Load(langs.Select(Pronunciations).ToArray().Ps()));
    }
}
