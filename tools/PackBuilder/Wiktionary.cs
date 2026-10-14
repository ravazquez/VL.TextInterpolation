using System.IO.Compression;
using System.Text;
using System.Text.Json;

/// <summary>
/// Reads Wiktionary extracts (kaikki.org's machine-readable Wiktionary editions, one JSON entry
/// per line; see docs/DATA.md) into the dictionary check: for each requested language, the
/// words Wiktionary lists in THAT language as a real word — a noun, verb, adjective, … but not
/// only a proper noun (names: Quinn, Judah) and not only a misspelling — together with the
/// inflected forms it lists for them (хорошего, liberi, Hundes, lisons). Every language is
/// checked against the English edition and against its own edition, so the check is the same for
/// every language. The English edition, which describes every language with the same care,
/// decides every spelling it knows — word, form, name or misspelling; a language's own edition
/// adds only words the English one does not know at all (German compounds, Portuguese
/// derivations), and only for its own language: the native editions file names as plain nouns
/// (the Russian edition's Джон, Москва — so there a capitalized headword counts only in German,
/// which capitalizes every noun) and their pages about other languages are thin. Months
/// and weekdays are the exception to the names rule: English capitalizes them, so Wiktionary
/// files April and Monday as proper nouns, yet they are everyday words (Spanish abril and lunes
/// are plain nouns) — a proper noun in a language's Months or Days of the week counts. Words are lowercased (Wiktionary keeps German
/// nouns and names capitalized) and stripped of stress marks (Russian tables mark stress:
/// хоро́шего); Russian words also count with ё written as е, as everyday Russian text writes them.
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

    // The edition that vouches for every language; any other vouches for its own language only.
    private const string MultilingualEdition = "en";

    // Form tags that mark something other than an inflected form of the word: other spellings
    // and shortenings (Black Jack for Blackjack, OK for okay, Anne for Ann), scripts, and the
    // tables' own labels.
    private static readonly string[] NotInflections =
    {
        "alternative", "variant", "abbreviation", "acronym", "initialism", "also", "misspelling",
        "romanization", "transliteration", "canonical", "table-tags", "inflection-template", "class",
    };

    // The languages that write every noun capitalized. Elsewhere a capitalized headword is a name,
    // which is how the Russian and Portuguese editions file names: as plain nouns (Джон, Maria).
    private static readonly HashSet<string> CapitalizeNouns = new(StringComparer.Ordinal) { "de" };

    /// <param name="editions">The Wiktionary extracts (.jsonl or .jsonl.gz), each with its edition's language.</param>
    /// <param name="languages">The languages to collect words for.</param>
    /// <param name="candidates">
    /// Per language, the only words worth keeping (the frequency lists' words) — keeps memory small,
    /// since an edition's inflection tables run to millions of forms. A language without an entry
    /// keeps every word.
    /// </param>
    public static Dictionary<string, HashSet<string>> ReadWords(IReadOnlyList<(string Edition, string Path)> editions,
        IReadOnlyCollection<string> languages, IReadOnlyDictionary<string, HashSet<string>> candidates)
    {
        var words = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);

        // Every spelling the English edition lists in these languages — as a word, a form, a name
        // or a misspelling. It decides those; another edition only adds what it does not know.
        var knownToEnglish = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string>? anyCandidate = languages.All(candidates.ContainsKey)
            ? languages.SelectMany(l => candidates[l]).ToHashSet(StringComparer.Ordinal)
            : null;

        foreach (var (edition, path) in editions.OrderBy(e => e.Edition == MultilingualEdition ? 0 : 1))
        {
            bool english = edition == MultilingualEdition;
            Stream stream = File.OpenRead(path);
            if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
                stream = new GZipStream(stream, CompressionMode.Decompress);
            using (stream)
                foreach (var line in Lines(stream))
                {
                    var (word, language, partOfSpeech, onlyMisspellings, monthOrWeekday) = ReadEntry(line.Span);
                    if (word is null || language is null || partOfSpeech is null) continue;
                    if (!words.TryGetValue(language, out var set)) continue;
                    if (!english && (language != edition || (char.IsUpper(word[0]) && !CapitalizeNouns.Contains(language)))) continue;

                    var wanted = candidates.TryGetValue(language, out var c) ? c : null;
                    // An expression's table (John Doe, London Eye) holds no words of its own.
                    var forms = word.Contains(' ') ? new List<string>() : ReadForms(line.Span);
                    if (english)
                        foreach (var spelling in forms.Prepend(word))
                            foreach (var key in Keys(spelling, language))
                                if (anyCandidate is null || anyCandidate.Contains(key)) knownToEnglish.Add(key);

                    bool isWord = WordPartsOfSpeech.Contains(partOfSpeech) || (partOfSpeech == "name" && monthOrWeekday);
                    if (!isWord || onlyMisspellings) continue;
                    foreach (var spelling in forms.Prepend(word))
                        foreach (var key in Keys(spelling, language))
                            if ((wanted is null || wanted.Contains(key)) && (english || !knownToEnglish.Contains(key)))
                                set.Add(key);
                }
        }
        return words;
    }

    // How a spelling is looked up: lowercased, without stress marks, and for Russian also with ё
    // written as е.
    private static IEnumerable<string> Keys(string spelling, string language)
    {
        var lower = WithoutStress(spelling).ToLowerInvariant();
        yield return lower;
        if (language == "ru" && lower.Contains('ё'))
            yield return lower.Replace('ё', 'е');
    }

    // Stress marks are combining acute and grave accents written over a letter (хоро́шего); a
    // composed letter (é, à) is a different character and stays.
    private static string WithoutStress(string word)
        => word.Contains('\u0301') || word.Contains('\u0300') ? word.Replace("\u0301", "").Replace("\u0300", "") : word;

    // The inflected forms an entry lists (its inflection tables). Conjugation tables write some
    // forms with their pronoun or helper verb (je lis, il/elle/on lit, hat geliebt): those count
    // word by word.
    private static List<string> ReadForms(ReadOnlySpan<byte> json)
    {
        var forms = new List<string>();
        var reader = new Utf8JsonReader(json);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return forms;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (!reader.ValueTextEquals("forms"u8))
            {
                reader.Read();
                reader.Skip();
                continue;
            }
            reader.Read(); // [
            while (reader.Read() && reader.TokenType == JsonTokenType.StartObject)
            {
                string? form = null;
                bool inflection = true, tagged = false;
                while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
                {
                    if (reader.ValueTextEquals("form"u8)) { reader.Read(); form = reader.GetString(); }
                    else if (reader.ValueTextEquals("tags"u8))
                    {
                        reader.Read(); // [
                        while (reader.Read() && reader.TokenType == JsonTokenType.String)
                        {
                            tagged = true;
                            foreach (var tag in NotInflections)
                                if (reader.ValueTextEquals(tag)) inflection = false;
                        }
                    }
                    else
                    {
                        reader.Read();
                        reader.Skip();
                    }
                }
                if (tagged && inflection && form is not null) // an inflection is tagged with what it inflects for
                    forms.AddRange(form.Split(new[] { ' ', '/' }, StringSplitOptions.RemoveEmptyEntries));
            }
        }
        return forms;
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
