namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Reads and writes phonetic packs — the built, per-language pronunciation data the
/// <see cref="Phonetic"/> space loads (docs/DATA.md): text, one reading per line,
/// <c>word&lt;TAB&gt;/ipa/&lt;TAB&gt;language</c>. Every line carries its language, so a pack declares
/// what it contains (nothing is inferred from file names). PackBuilder writes them from the
/// curated sources (<see cref="PhoneticSources"/>); the mirror of <see cref="SemanticPack"/>.
/// </summary>
internal static class PhoneticPack
{
    /// <summary>Reads a phonetic pack. Fails loudly on anything else, raw sources included.</summary>
    public static IEnumerable<(string Word, string Ipa, string Language)> Load(string path)
    {
        int lineNumber = 0;
        foreach (var line in File.ReadLines(path))
        {
            lineNumber++;
            if (line.Length == 0) continue;

            var parts = line.Split('\t');
            if (parts.Length != 3 || parts[0].Length == 0 || parts[2].Length == 0)
                throw new InvalidDataException(
                    $"{path}:{lineNumber}: not a phonetic pack (expected word<TAB>/ipa/<TAB>language) — " +
                    "build it with PackBuilder (docs/DATA.md).");

            var ipa = parts[1].Trim().Trim('/');
            if (ipa.Length == 0)
                throw new InvalidDataException($"{path}:{lineNumber}: '{parts[0]}' has an empty pronunciation.");

            yield return (parts[0], ipa, parts[2]);
        }
    }

    /// <summary>Writes one language's readings as a phonetic pack, in the order given.</summary>
    public static void Save(string path, string language, IEnumerable<(string Word, string Ipa)> readings)
    {
        if (Path.GetDirectoryName(path) is { Length: > 0 } directory)
            Directory.CreateDirectory(directory);
        File.WriteAllLines(path, readings.Select(r => $"{r.Word}\t/{r.Ipa}/\t{language}"));
    }
}
