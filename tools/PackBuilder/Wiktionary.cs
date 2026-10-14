using System.IO.Compression;
using System.Text;
using System.Text.Json;

/// <summary>
/// Reads the Wiktionary extract (kaikki.org's machine-readable English Wiktionary, one JSON
/// entry per line, all languages; see docs/DATA.md) into the dictionary check: for each
/// requested language, the words Wiktionary lists in THAT language as a real word — a noun,
/// verb, adjective, … but not only a proper noun (names: Quinn, Judah) and not only a
/// misspelling. Months and weekdays are the exception: English capitalizes them, so Wiktionary
/// files April and Monday as proper nouns, yet they are everyday words (Spanish abril and lunes
/// are plain nouns) — a proper noun in a language's Months or Days of the week counts.
/// Words are lowercased (Wiktionary keeps German nouns and names capitalized); Russian words
/// also count with ё written as е, as everyday Russian text writes them.
/// </summary>
static class Wiktionary
{
    // The parts of speech that make a word. Everything else does not: names (proper nouns),
    // characters, symbols, prefixes/suffixes, romanizations, redirects, abbreviations.
    private static readonly HashSet<string> WordPartsOfSpeech = new(StringComparer.Ordinal)
    {
        "noun", "verb", "adj", "adv", "pron", "prep", "conj", "det", "article",
        "intj", "num", "particle", "contraction", "postp", "counter",
    };

    public static Dictionary<string, HashSet<string>> ReadWords(string path, IReadOnlyCollection<string> languages)
    {
        var words = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);

        Stream stream = File.OpenRead(path);
        if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
            stream = new GZipStream(stream, CompressionMode.Decompress);
        using (stream)
            foreach (var line in Lines(stream))
            {
                var (word, language, partOfSpeech, onlyMisspellings, monthOrWeekday) = ReadEntry(line.Span);
                if (word is null || language is null || partOfSpeech is null) continue;
                if (!words.TryGetValue(language, out var set)) continue;
                bool isWord = WordPartsOfSpeech.Contains(partOfSpeech) || (partOfSpeech == "name" && monthOrWeekday);
                if (!isWord || onlyMisspellings) continue;

                var lower = word.ToLowerInvariant();
                set.Add(lower);
                if (language == "ru") set.Add(lower.Replace('ё', 'е'));
            }
        return words;
    }

    // The top-level word, lang_code and pos of one entry, whether every one of its senses is
    // tagged as a misspelling, and whether it is filed under a language's Months or Days of the
    // week. Everything else in the (sometimes very large) entry is skipped.
    private static (string? Word, string? Language, string? PartOfSpeech, bool OnlyMisspellings, bool MonthOrWeekday) ReadEntry(ReadOnlySpan<byte> json)
    {
        string? word = null, language = null, partOfSpeech = null;
        int senses = 0, misspellings = 0;
        bool monthOrWeekday = false;
        var reader = new Utf8JsonReader(json);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return default;

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (reader.ValueTextEquals("word"u8)) { reader.Read(); word = reader.GetString(); }
            else if (reader.ValueTextEquals("lang_code"u8)) { reader.Read(); language = reader.GetString(); }
            else if (reader.ValueTextEquals("pos"u8)) { reader.Read(); partOfSpeech = reader.GetString(); }
            else if (reader.ValueTextEquals("senses"u8))
            {
                reader.Read(); // [
                while (reader.Read() && reader.TokenType == JsonTokenType.StartObject)
                {
                    senses++;
                    bool misspelling = false;
                    while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
                    {
                        if (reader.ValueTextEquals("tags"u8))
                        {
                            reader.Read(); // [
                            while (reader.Read() && reader.TokenType == JsonTokenType.String)
                                if (reader.ValueTextEquals("misspelling"u8)) misspelling = true;
                        }
                        else
                        {
                            reader.Read();
                            reader.Skip();
                        }
                    }
                    if (misspelling) misspellings++;
                }
            }
            else if (reader.ValueTextEquals("categories"u8))
            {
                reader.Read(); // [
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    if (reader.TokenType == JsonTokenType.String)
                        monthOrWeekday |= reader.ValueSpan.EndsWith(":Months"u8) || reader.ValueSpan.EndsWith(":Days of the week"u8);
                    else
                        reader.Skip();
                }
            }
            else
            {
                reader.Read();
                reader.Skip();
            }
        }
        return (word, language, partOfSpeech, senses > 0 && misspellings == senses, monthOrWeekday);
    }

    // Splits the stream into lines as raw UTF-8 bytes (entries can be hundreds of kilobytes).
    private static IEnumerable<ReadOnlyMemory<byte>> Lines(Stream stream)
    {
        var buffer = new byte[1 << 22];
        int start = 0, end = 0;
        while (true)
        {
            int newline = Array.IndexOf(buffer, (byte)'\n', start, end - start);
            if (newline >= 0)
            {
                yield return new ReadOnlyMemory<byte>(buffer, start, newline - start);
                start = newline + 1;
                continue;
            }
            if (start > 0)
            {
                Buffer.BlockCopy(buffer, start, buffer, 0, end - start);
                end -= start;
                start = 0;
            }
            if (end == buffer.Length)
                Array.Resize(ref buffer, buffer.Length * 2);
            int read = stream.Read(buffer, end, buffer.Length - end);
            if (read == 0)
            {
                if (end > start) yield return new ReadOnlyMemory<byte>(buffer, start, end - start);
                yield break;
            }
            end += read;
        }
    }
}
