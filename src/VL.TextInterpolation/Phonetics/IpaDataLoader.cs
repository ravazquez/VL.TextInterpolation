namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Reads pronunciation data (docs/DATA.md). At runtime only the PROCESSED format is read —
/// <c>word&lt;TAB&gt;/ipa/&lt;TAB&gt;language</c>, one reading per line, written by PackBuilder from the
/// curated sources. Every line carries its language, so a file declares what it contains
/// (nothing is inferred from file names). The raw source formats (ipa-dict, WikiPron) are
/// parsed only by PackBuilder.
/// </summary>
internal static class IpaDataLoader
{
    /// <summary>Reads a processed pronunciation file. Fails loudly on anything else.</summary>
    public static IEnumerable<(string Word, string Ipa, string Language)> ReadProcessed(string path)
    {
        int lineNumber = 0;
        foreach (var line in File.ReadLines(path))
        {
            lineNumber++;
            if (line.Length == 0) continue;

            var parts = line.Split('\t');
            if (parts.Length != 3 || parts[0].Length == 0 || parts[2].Length == 0)
                throw new InvalidDataException(
                    $"{path}:{lineNumber}: not a processed pronunciation file (expected word<TAB>/ipa/<TAB>language) — " +
                    "build it with PackBuilder (docs/DATA.md).");

            var ipa = parts[1].Trim().Trim('/');
            if (ipa.Length == 0)
                throw new InvalidDataException($"{path}:{lineNumber}: '{parts[0]}' has an empty pronunciation.");

            yield return (parts[0], ipa, parts[2]);
        }
    }

    /// <summary>
    /// Raw open-dict-data/ipa-dict format: <c>word&lt;TAB&gt;/ipa/, /ipa2/</c> — every
    /// pronunciation of each line, in the order listed, cleaned like every source (PackBuilder only).
    /// </summary>
    public static IEnumerable<(string Word, string Ipa)> ReadIpaDict(string path)
    {
        foreach (var line in File.ReadLines(path))
        {
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;

            var word = line[..tab].Trim();
            foreach (var field in line[(tab + 1)..].Split(','))
            {
                var ipa = Clean(field.Trim().Trim('/'));
                if (ipa.Length > 0)
                    yield return (word, ipa);
            }
        }
    }

    /// <summary>
    /// Raw WikiPron scrape format: <c>word&lt;TAB&gt;p h o n e s</c>, one line per pronunciation —
    /// phones joined, cleaned like every source (PackBuilder only).
    /// </summary>
    public static IEnumerable<(string Word, string Ipa)> ReadWikiPron(string path)
    {
        foreach (var line in File.ReadLines(path))
        {
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;

            var ipa = Clean(line[(tab + 1)..].Replace(" ", ""));
            if (ipa.Length > 0)
                yield return (line[..tab].Trim(), ipa);
        }
    }

    // One cleaning for every source, so the same sound is written the same way in every
    // language: tie bars dropped (ipa-dict writes German /t͡s/, WikiPron Russian /ts/ — the
    // tokenizer reads both as the affricate ts), optionality parentheses dropped.
    private static string Clean(string ipa)
        => ipa.Replace("͡", "").Replace("͜", "")   // tie bars
              .Replace("⁽", "").Replace("⁾", "")   // superscript ( ) around optional sounds
              .Replace("(", "").Replace(")", "");
}
