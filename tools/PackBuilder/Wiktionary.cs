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

    // An English sense that is no ordinary word of the language: a nonstandard spelling (ze for
    // "the"), or a dialect word (lait, to seek; hud, a husk) that is not also archaic, literary or
    // poetic (thy). Only for English: the English edition's tags on other languages' words are
    // unreliable (Portuguese mapa, "map", is tagged obsolete there; Spanish presidente nonstandard).
    private static readonly string[] Literary = { "archaic", "literary", "poetic" };

    // A capitalized noun is a name (Chicago, George, Yao) unless it names a person by where they
    // are from or what they belong to (Dane, Irishman).
    private static readonly string[] PersonGlosses =
    {
        "A person from", "A man from", "A woman from", "A native or inhabitant of", "A native of",
        "An inhabitant of", "A national of", "A member of", "A citizen of",
    };

    // Sense tags that make a sense profane: a vulgar word or a slur. Not "derogatory": it also
    // marks mere insults (dummkopf, idiot).
    private static readonly string[] ProfaneSenses = { "vulgar", "offensive", "slur" };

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
    /// <param name="onEdition">Told each edition as its reading starts: its language and its file.</param>
    /// <returns>What the editions say about the words: see <see cref="WiktionaryWords"/>.</returns>
    public static WiktionaryWords ReadWords(
        IReadOnlyList<(string Edition, string Path)> editions,
        IReadOnlyCollection<string> languages, IReadOnlyDictionary<string, HashSet<string>> candidates,
        Action<string, string>? onEdition = null)
    {
        var words = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var capitalizedAsWords = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var capitalizedOnly = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var lowercase = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var ownMeaning = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var entries = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var meaningful = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var translations = new List<(string English, string Language, string Word)>();
        var firstEntry = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var mainSenseProfane = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var everySenseProfane = languages.ToDictionary(l => l, _ => new Dictionary<string, bool>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);

        // The spellings the English edition lists in each language, and as English — as a word, a
        // form, a name or a misspelling. It decides those: a language's own edition adds only a
        // spelling the English edition lists neither in that language nor as English (the French
        // edition's the is the English word). Nothing else counts — not the other languages of the
        // run — so a language gets the same words whichever languages are built with it.
        var knownToEnglish = languages.ToDictionary(l => l, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var knownAsEnglish = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string>? anyCandidate = languages.All(candidates.ContainsKey)
            ? languages.SelectMany(l => candidates[l]).ToHashSet(StringComparer.Ordinal)
            : null;

        foreach (var (edition, path) in editions.OrderBy(e => e.Edition == MultilingualEdition ? 0 : 1))
        {
            onEdition?.Invoke(edition, path);
            bool english = edition == MultilingualEdition;
            Stream stream = File.OpenRead(path);
            if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
                stream = new GZipStream(stream, CompressionMode.Decompress);
            using (stream)
                foreach (var line in Lines(stream))
                {
                    var entry = ReadEntry(line.Span);
                    var (word, language, partOfSpeech, noWordSense, monthOrWeekday, ownSense, ownMeaningSense, firstSenseProfane, allSensesProfane) =
                        (entry.Word, entry.Language, entry.PartOfSpeech, entry.NoWordSense, entry.MonthOrWeekday, entry.OwnSense, entry.OwnMeaning, entry.FirstSenseProfane, entry.EverySenseProfane);
                    if (word is null || language is null || partOfSpeech is null) continue;
                    // An expression's table (John Doe, London Eye) holds no words of its own.
                    List<string>? forms = null;
                    if (english && (language == MultilingualEdition || words.ContainsKey(language)))
                    {
                        forms = word.Contains(' ') ? new List<string>() : ReadForms(line.Span);
                        var known = language == MultilingualEdition ? knownAsEnglish : knownToEnglish[language];
                        foreach (var spelling in forms.Prepend(word))
                            foreach (var key in Keys(spelling, language))
                                if (anyCandidate is null || anyCandidate.Contains(key)) known.Add(key);
                    }
                    if (!words.TryGetValue(language, out var set)) continue;
                    // A native edition files names as plain nouns (the Russian edition's Джон, the
                    // Portuguese edition's Maria): there a capitalized headword is a name, unless its
                    // language capitalizes every noun.
                    if (!english && (language != edition || (char.IsUpper(word[0]) && !Writing.CapitalizesNouns(language)))) continue;

                    var wanted = candidates.TryGetValue(language, out var c) ? c : null;
                    forms ??= word.Contains(' ') ? new List<string>() : ReadForms(line.Span);

                    bool isWord = WordPartsOfSpeech.Contains(partOfSpeech) || (partOfSpeech == "name" && monthOrWeekday);
                    if (!isWord || noWordSense || IsCapitals(word)) continue;
                    // The English edition knows names, brands and letters as words too: only an
                    // ordinary entry makes one (see Ordinary). The others still tell what follows —
                    // that Chardonnay is a grape and a wine gives chardonnay, filed only as its
                    // lowercase spelling, a meaning of its own.
                    if (!english || Ordinary(entry))
                        foreach (var spelling in forms.Prepend(word))
                            foreach (var key in Keys(spelling, language))
                                if ((wanted is null || wanted.Contains(key)) && (english || !(knownToEnglish[language].Contains(key) || knownAsEnglish.Contains(key))))
                                    set.Add(key);
                    foreach (var key in Keys(word, language))
                    {
                        if (wanted is not null && !wanted.Contains(key)) continue;
                        if (!char.IsUpper(word[0])) lowercase[language].Add(key);
                        else if (partOfSpeech is "adj" or "verb" || monthOrWeekday) capitalizedAsWords[language].Add(key);
                        else capitalizedOnly[language].Add(key);
                        if (!english) continue;
                        entries[language].Add(key);
                        if (ownSense) meaningful[language].Add(key);
                        // A page lists a word's main entry first: Italian rosa opens as a noun (a
                        // rose), English ran as the past of run — so the first entry decides.
                        bool main = firstEntry[language].Add(key);
                        if (main && ownMeaningSense && partOfSpeech is "noun" or "adj" or "adv")
                            ownMeaning[language].Add(key);
                        // Profane: its main sense (the main entry's first) or every sense is
                        // vulgar, offensive or a slur — merde, cazzo; not cock, a bird first.
                        if (main && firstSenseProfane) mainSenseProfane[language].Add(key);
                        everySenseProfane[language][key] = everySenseProfane[language].GetValueOrDefault(key, true) && allSensesProfane;
                    }
                    // The English word's translations, which put a word and its translations on one point.
                    if (english && language == MultilingualEdition && !word.Contains(' ') && line.Span.IndexOf(TranslationsKey) >= 0)
                        foreach (var englishWord in Keys(word, language).Take(1))
                            if (wanted is null || wanted.Contains(englishWord))
                                foreach (var (other, translation) in ReadTranslations(line.Span))
                                    if (other != MultilingualEdition && words.ContainsKey(other))
                                        foreach (var key in Keys(translation, other))
                                            if (!candidates.TryGetValue(other, out var w) || w.Contains(key))
                                                translations.Add((englishWord, other, key));
                }
        }
        var capitalized = languages.ToDictionary(
            l => l,
            l => capitalizedAsWords[l].Union(capitalizedOnly[l].Where(key => !lowercase[l].Contains(key))).ToHashSet(StringComparer.Ordinal),
            StringComparer.OrdinalIgnoreCase);
        var formsOnly = languages.ToDictionary(l => l, l => entries[l].Where(key => !meaningful[l].Contains(key)).ToHashSet(StringComparer.Ordinal), StringComparer.OrdinalIgnoreCase);
        var profane = languages.ToDictionary(
            l => l,
            l => mainSenseProfane[l].Union(everySenseProfane[l].Where(kv => kv.Value).Select(kv => kv.Key)).ToHashSet(StringComparer.Ordinal),
            StringComparer.OrdinalIgnoreCase);
        return new WiktionaryWords(words, capitalized, ownMeaning, formsOnly, translations.Distinct().ToList(), profane);
    }

    private static readonly byte[] TranslationsKey = Encoding.UTF8.GetBytes("\"translations\"");

    // The translations an English entry lists under its first sense, per language (dog: Spanish
    // perro, from "Canis lupus familiaris"; not can, from a later sense). One word each, as written.
    private static List<(string Language, string Word)> ReadTranslations(ReadOnlySpan<byte> json)
    {
        var found = new List<(string, string)>();
        var firstSense = new Dictionary<string, string>(StringComparer.Ordinal);
        var reader = new Utf8JsonReader(json);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return found;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (!reader.ValueTextEquals("translations"u8))
            {
                reader.Read();
                reader.Skip();
                continue;
            }
            reader.Read(); // [
            while (reader.Read() && reader.TokenType == JsonTokenType.StartObject)
            {
                string? language = null, word = null, sense = null;
                while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
                {
                    if (reader.ValueTextEquals("lang_code"u8)) { reader.Read(); language = reader.GetString(); }
                    else if (reader.ValueTextEquals("word"u8)) { reader.Read(); word = reader.GetString(); }
                    else if (reader.ValueTextEquals("sense"u8)) { reader.Read(); sense = reader.GetString(); }
                    else
                    {
                        reader.Read();
                        reader.Skip();
                    }
                }
                if (language is null || string.IsNullOrEmpty(word) || word.Contains(' ')) continue;
                sense ??= string.Empty;
                if (!firstSense.TryGetValue(language, out var first)) firstSense[language] = first = sense;
                if (sense == first) found.Add((language, word));
            }
        }
        return found;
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
    // tagged as no word of its own (NotWordSenses), whether it is filed under a language's
    // Months or Days of the week, whether one of its senses is its own (a word sense that is not a
    // form or another spelling of another word; a contraction is its own), and whether one of
    // those is a meaning of its own:
    // more than the act of doing what it inflects (whispering: "the act of one who whispers"), and
    // not a meaning only its plural has (dogs, a greyhound race: a plural stays a plural); and
    // whether its first sense, and every sense, is profane (ProfaneSenses); its first gloss; and
    // whether every sense is no ordinary word (see Ordinary).
    // Everything else in the (sometimes very large) entry is skipped.
    private static Entry ReadEntry(ReadOnlySpan<byte> json)
    {
        string? word = null, language = null, partOfSpeech = null, firstGloss = null;
        int senses = 0, notWords = 0, profaneSenses = 0, oddSenses = 0, oddEnglishSenses = 0;
        bool firstProfane = false;
        bool monthOrWeekday = false, ownSense = false, ownMeaning = false;
        var reader = new Utf8JsonReader(json);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return new Entry();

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
                    bool notWord = false, abbreviation = false, shortened = false, formOf = false, actOf = false, glossed = false, plural = false, profane = false;
                    bool nonstandard = false, dialectal = false, literary = false, letter = false;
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
                                if (reader.ValueTextEquals("form-of"u8) || reader.ValueTextEquals("alt-of"u8)) formOf = true;
                                if (reader.ValueTextEquals("plural"u8) || reader.ValueTextEquals("plural-only"u8)) plural = true;
                                foreach (var tag in ProfaneSenses)
                                    if (reader.ValueTextEquals(tag)) profane = true;
                                if (reader.ValueTextEquals("nonstandard"u8)) nonstandard = true;
                                if (reader.ValueTextEquals("dialectal"u8)) dialectal = true;
                                foreach (var tag in Literary)
                                    if (reader.ValueTextEquals(tag)) literary = true;
                            }
                        }
                        else if (reader.ValueTextEquals("form_of"u8) || reader.ValueTextEquals("alt_of"u8))
                        {
                            formOf = true;
                            reader.Read();
                            reader.Skip();
                        }
                        else if (reader.ValueTextEquals("glosses"u8))
                        {
                            reader.Read(); // [
                            while (reader.Read() && reader.TokenType == JsonTokenType.String)
                            {
                                if (!glossed)
                                {
                                    var gloss = reader.GetString()!;
                                    actOf = ActOf(gloss);
                                    // The name of a letter (Spanish ele, Italian bi, Cyrillic ze) is no word.
                                    letter = gloss.StartsWith("The name of the", StringComparison.Ordinal) && gloss.Contains("letter", StringComparison.Ordinal);
                                    if (senses == 1) firstGloss = gloss;
                                }
                                glossed = true;
                            }
                        }
                        else
                        {
                            reader.Read();
                            reader.Skip();
                        }
                    }
                    if (profane) profaneSenses++;
                    if (senses == 1) firstProfane = profane;
                    bool noWord = notWord || (abbreviation && !shortened);
                    if (noWord) notWords++;
                    else if (glossed && (!formOf || shortened)) // a contraction is a word of its own (im = in dem), though filed as a form
                    {
                        ownSense = true;
                        ownMeaning |= !actOf && !plural;
                    }
                    if (noWord || letter) oddSenses++;
                    if (noWord || letter || nonstandard || (dialectal && !literary)) oddEnglishSenses++;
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
        return new Entry(word, language, partOfSpeech, senses > 0 && notWords == senses, monthOrWeekday, ownSense, ownMeaning,
            firstProfane, senses > 0 && profaneSenses == senses, firstGloss,
            senses > 0 && oddSenses == senses, senses > 0 && oddEnglishSenses == senses);
    }

    // An ordinary entry, of the English edition, makes a word of its language: written in lowercase —
    // or a capitalized adjective, verb or adverb (English, Christmas), a month or weekday, a person
    // from somewhere (Dane), or any noun of a language that capitalizes nouns — and not every sense
    // no ordinary word: an abbreviation, initialism or acronym, a misspelling or pronunciation
    // spelling, the name of a letter, and for English a nonstandard spelling or a dialect word. So
    // names, brands and letters (Chicago, Toyota, Yao, ze) are not words, though the edition has
    // entries for them.
    private static bool Ordinary(Entry entry)
    {
        var word = entry.Word!;
        if (char.IsUpper(word[0])
            && !Writing.CapitalizesNouns(entry.Language!)
            && entry.PartOfSpeech is not ("adj" or "verb" or "adv")
            && !entry.MonthOrWeekday
            && !(entry.FirstGloss is { } gloss && PersonGlosses.Any(p => gloss.StartsWith(p, StringComparison.Ordinal))))
            return false;
        return entry.Language == MultilingualEdition ? !entry.EveryEnglishSenseOdd : !entry.EverySenseOdd;
    }

    // What ReadEntry reads of one entry.
    private readonly record struct Entry(
        string? Word, string? Language, string? PartOfSpeech, bool NoWordSense, bool MonthOrWeekday, bool OwnSense, bool OwnMeaning,
        bool FirstSenseProfane, bool EverySenseProfane, string? FirstGloss, bool EverySenseOdd, bool EveryEnglishSenseOdd);

    // A gloss that only names the doing of what the word inflects: whispering, "the act of one who
    // whispers"; colliding, "the action of …".
    private static bool ActOf(string gloss)
        => ActGlosses.Any(start => gloss.StartsWith(start, StringComparison.OrdinalIgnoreCase));

    private static readonly string[] ActGlosses = { "the act of", "the act or", "an act of", "an act or", "the action of", "an action of", "the process of" };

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

/// <summary>
/// What the Wiktionary editions say about each language's words (<see cref="Wiktionary.ReadWords"/>).
/// </summary>
/// <param name="Words">Per language, its words.</param>
/// <param name="Capitalized">
/// Per language, the words whose capitalized spelling is a word in its own right — so running
/// text writing them capitalized does not make them names: listed capitalized as an adjective or
/// verb (English, French, Christmas) or as a month or weekday (August, beside the lowercase august,
/// majestic), or capitalized with no lowercase entry at all (Monday). A capitalized noun sense
/// alone does not count: names have those (Charlie, a code word; Tom, a two-dollar bill), next to a
/// lowercase word (charlie, tom).
/// </param>
/// <param name="OwnMeaning">
/// From the English edition, per language: the words whose main (first) entry gives them a meaning
/// of their own as a thing, quality or manner — a noun, adjective or adverb sense that is not just a form of another word
/// (Italian rosa, a rose, although also a form of rodere; French souris, a mouse, although also a
/// form of sourire), nor just the act of doing what it inflects (whispering), nor a meaning only
/// its plural has (dogs).
/// </param>
/// <param name="FormsOnly">
/// From the English edition, per language: the words it knows only as forms or other spellings of
/// another word (children, Spanish quererlo).
/// </param>
/// <param name="Translations">
/// From the English edition: each English word's translations under its first sense, per language
/// (dog: Spanish perro, French chien) — lowercase, without stress marks.
/// </param>
/// <param name="Profane">
/// From the English edition, per language: the words whose main sense (the main entry's first),
/// or every sense, is tagged vulgar, offensive or a slur (merde, cazzo, follar — not cock or
/// bitch, whose main senses are a bird and a dog).
/// </param>
sealed record WiktionaryWords(
    Dictionary<string, HashSet<string>> Words,
    Dictionary<string, HashSet<string>> Capitalized,
    Dictionary<string, HashSet<string>> OwnMeaning,
    Dictionary<string, HashSet<string>> FormsOnly,
    IReadOnlyList<(string English, string Language, string Word)> Translations,
    Dictionary<string, HashSet<string>> Profane);
