namespace VL.TextInterpolation.Affinities;

/// <summary>
/// Reads and writes rarity packs — the built, per-language word rankings the
/// <see cref="Rarity"/> affinity loads (docs/DATA.md): text, one word per line, most common
/// first, <c>word&lt;TAB&gt;language</c>. Every line carries its language, so a pack declares what it
/// contains. PackBuilder writes them from the downloaded frequency lists; the sibling of the
/// semantic and phonetic packs.
/// </summary>
internal static class RarityPack
{
    /// <summary>Reads a rarity pack, in rank order. Fails loudly on anything else, raw frequency lists included.</summary>
    public static IEnumerable<(string Word, string Language)> Load(string path)
    {
        int lineNumber = 0;
        foreach (var line in File.ReadLines(path))
        {
            lineNumber++;
            if (line.Length == 0) continue;

            var parts = line.Split('\t');
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
                throw new InvalidDataException(
                    $"{path}:{lineNumber}: not a rarity pack (expected word<TAB>language, most common first) — " +
                    "build it with PackBuilder (docs/DATA.md).");

            yield return (parts[0], parts[1]);
        }
    }

    /// <summary>Writes one language's words, most common first, as a rarity pack.</summary>
    public static void Save(string path, string language, IEnumerable<string> wordsByRank)
    {
        if (Path.GetDirectoryName(path) is { Length: > 0 } directory)
            Directory.CreateDirectory(directory);
        File.WriteAllLines(path, wordsByRank.Select(word => $"{word}\t{language}"));
    }
}
