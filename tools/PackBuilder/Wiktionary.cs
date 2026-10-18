using System.IO.Compression;
using System.Text;
using System.Text.Json;

/// <summary>
/// Reads Wiktionary extracts (kaikki.org's machine-readable Wiktionary editions, one JSON entry
/// per line; see docs/DATA.md) into the dictionary check: for each requested language, the
/// words Wiktionary lists in THAT language as a real word — a noun, verb, adjective, … but not
/// only a proper noun (names: Quinn, Judah), not only senses that are no word of their own
/// (a misspelling, a pronunciation spelling like dat for that, an abbreviation), and not an
/// acronym written in capitals (DAT, IGT) — together with the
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

    // Sense tags that mark a sense which is no word of its own: misspellings, pronunciation
    // spellings (dat for that), initialisms and acronyms. Not "obsolete": the extract tags
    // everyday senses obsolete (halt, to stop; Italian talento; Portuguese mapa).
    private static readonly string[] NotWordSenses =
    {
        "misspelling", "pronunciation-spelling", "initialism", "acronym",
    };

    // An abbreviation is no word of its own either (lb, mr) — unless it is a word shortened the
    // way running text writes it: a contraction (im = in dem, au = à le), a shortened form
    // (muy for mucho, buon for buono) or a clipping. Wiktionary tags all of these "abbreviation".
    private static readonly string[] ShortenedWords = { "contraction", "apocopic", "clipping", "ellipsis" };

    // Form tags that mark something other than an inflected form of the word: other spellings
    // and shortenings (Black Jack for Blackjack, OK for okay, Anne for Ann), scripts, and the
    // tables' own labels.
    private static readonly string[] NotInflections =
    {
        "alternative", "variant", "abbreviation", "acronym", "initialism", "also", "misspelling",
        "romanization", "transliteration", "canonical", "table-tags", "inflection-template", "class",
    };

    /// <param name="editions">The Wiktionary extracts (.jsonl or .jsonl.gz), each with its edition's language.</param>
    /// <param name="languages">The languages to collect words for.</param>
    /// <param name="candidates">
    /// Per language, the only words worth keeping (the frequency lists' words) — keeps memory small,
    /// since an edition's inflection tables run to millions of forms. A language without an entry
    /// keeps every word.
    /// </param>
    /// <returns>
    /// Per language, its words; and, of those, the words whose capitalized spelling is a word in
    /// its own right — so running text writing them capitalized does not make them names: listed
    /// capitalized as an adjective or verb (English, French, Christmas) or as a month or weekday
    /// (August, beside the lowercase august, majestic), or capitalized with no lowercase entry at
    /// all (Monday). A capitalized noun sense alone does not count: names have
    /// those (Charlie, a code word; Tom, a two-dollar bill), next to a lowercase word (charlie, tom).
    /// </returns>
    public static (Dictionary<string, HashSet<string>> Words, Dictionary<string, HashSet<string>> Capitalized) ReadWords(
        IReadOnlyList<(string Edition, string Path)> editions,
        IReadOnlyCollection<string> languages, IReadOnlyDictionary<string, HashSet<string>> candidates)
    {
        var words = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var capitalizedAsWords = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var capitalizedOnly = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var lowercase = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);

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
                    var (word, language, partOfSpeech, noWordSense, monthOrWeekday) = ReadEntry(line.Span);
                    if (word is null || language is null || partOfSpeech is null) continue;
                    if (!words.TryGetValue(language, out var set)) continue;
                    // A native edition files names as plain nouns (the Russian edition's Джон, the
                    // Portuguese edition's Maria): there a capitalized headword is a name, unless its
                    // language capitalizes every noun.
                    if (!english && (language != edition || (char.IsUpper(word[0]) && !Writing.CapitalizesNouns(language)))) continue;

                    var wanted = candidates.TryGetValue(language, out var c) ? c : null;
                    // An expression's table (John Doe, London Eye) holds no words of its own.
                    var forms = word.Contains(' ') ? new List<string>() : ReadForms(line.Span);
                    if (english)
                        foreach (var spelling in forms.Prepend(word))
                            foreach (var key in Keys(spelling, language))
                                if (anyCandidate is null || anyCandidate.Contains(key)) knownToEnglish.Add(key);

                    bool isWord = WordPartsOfSpeech.Contains(partOfSpeech) || (partOfSpeech == "name" && monthOrWeekday);
                    if (!isWord || noWordSense || IsCapitals(word)) continue;
                    foreach (var spelling in forms.Prepend(word))
                        foreach (var key in Keys(spelling, language))
                            if ((wanted is null || wanted.Contains(key)) && (english || !knownToEnglish.Contains(key)))
                                set.Add(key);
                    foreach (var key in Keys(word, language))
                    {
                        if (wanted is not null && !wanted.Contains(key)) continue;
                        if (!char.IsUpper(word[0])) lowercase[language].Add(key);
                        else if (partOfSpeech is "adj" or "verb" || monthOrWeekday) capitalizedAsWords[language].Add(key);
                        else capitalizedOnly[language].Add(key);
                    }
                }
        }
        var capitalized = languages.ToDictionary(
            l => l,
            l => capitalizedAsWords[l].Union(capitalizedOnly[l].Where(key => !lowercase[l].Contains(key))).ToHashSet(StringComparer.Ordinal),
            StringComparer.OrdinalIgnoreCase);
        return (words, capitalized);
    }

    // An acronym or initialism written in capitals (DAT, IGT): lowercased it would pass for a word.
    private static bool IsCapitals(string word)
        => word.Length > 1 && word.Any(char.IsLetter) && word.All(c => !char.IsLetter(c) || char.IsUpper(c));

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
    // tagged as no word of its own (NotWordSenses), and whether it is filed under a language's
    // Months or Days of the week. Everything else in the (sometimes very large) entry is skipped.
    private static (string? Word, string? Language, string? PartOfSpeech, bool NoWordSense, bool MonthOrWeekday) ReadEntry(ReadOnlySpan<byte> json)
    {
        string? word = null, language = null, partOfSpeech = null;
        int senses = 0, notWords = 0;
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
                    bool notWord = false, abbreviation = false, shortened = false;
                    while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
                    {
                        if (reader.ValueTextEquals("tags"u8))
                        {
                            reader.Read(); // [
                            while (reader.Read() && reader.TokenType == JsonTokenType.String)
                            {
                                foreach (var tag in NotWordSenses)
                                    if (reader.ValueTextEquals(tag)) notWord = true;
                                foreach (var tag in ShortenedWords)
                                    if (reader.ValueTextEquals(tag)) shortened = true;
                                if (reader.ValueTextEquals("abbreviation"u8)) abbreviation = true;
                            }
                        }
                        else
                        {
                            reader.Read();
                            reader.Skip();
                        }
                    }
                    if (notWord || (abbreviation && !shortened)) notWords++;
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
        return (word, language, partOfSpeech, senses > 0 && notWords == senses, monthOrWeekday);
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
