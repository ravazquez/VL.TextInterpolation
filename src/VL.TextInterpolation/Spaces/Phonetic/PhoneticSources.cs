namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Reads the downloaded pronunciation sources (docs/DATA.md) — build time only: PackBuilder
/// curates them into <see cref="PhoneticPack"/>s, the only phonetic files the runtime reads.
/// Each reader is named after the format it reads (ipa-dict, WikiPron), and every source is
/// cleaned the same way, so the same sound is written the same way in every language.
/// </summary>
internal static class PhoneticSources
{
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
