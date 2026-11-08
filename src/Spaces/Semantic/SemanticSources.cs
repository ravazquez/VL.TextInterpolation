using System.Globalization;
using System.IO.Compression;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Reads the downloaded semantic source — ConceptNet Numberbatch embeddings (CC BY-SA 4.0) —
/// into <see cref="WordVectors"/>; build time only: PackBuilder curates it into
/// <see cref="SemanticPack"/>s, the only semantic files the runtime reads.
/// It reads the multilingual file, whose keys carry their language (<c>/c/en/cat</c>); a key without
/// a language (the per-language releases' bare terms) is refused — every reading names its language. Words keep their language code, and languages combine SYMMETRICALLY: a
/// spelling that exists in several languages (en <i>gift</i> vs de <i>Gift</i>) keeps every
/// reading — no priority, no owner, load order means nothing. The journey engages whichever
/// reading fits, by proximity.
/// Prefer building a pack once with the PackBuilder tool over loading raw text at runtime
/// (docs/DESIGN.md §11, §13).
/// </summary>
internal static class SemanticSources
{
    /// <summary>Loads embeddings from a Numberbatch text file — plain, or gzip-compressed as published (.gz).</summary>
    /// <param name="path">Path to the Numberbatch .txt or .txt.gz file.</param>
    /// <param name="languages">Languages to keep (an unordered selection). Null = all languages.</param>
    /// <param name="maxWords">If given, stop after loading this many words (a simple top-of-file subset).</param>
    /// <param name="wordsByLanguage">
    /// Optional per-language vocabularies: a word is kept only if its language's set contains it.
    /// A language with no entry keeps everything. This is
    /// where vocabulary curation lives — the frequency cut and lemma filtering are applied by
    /// building these sets (see the PackBuilder tool), keeping word quality a DATA decision rather
    /// than engine code.
    /// </param>
    /// <param name="singleWordsOnly">Drop ConceptNet's multi-word concept nodes and named entities (e.g. <c>pet_animal</c>) — keep only single all-letter words. Default true.</param>
    /// <param name="excludeByLanguage">
    /// Optional per-language blocklists (the curation veto: junk tokens, slurs): a word is dropped
    /// only from the language whose list names it — vetoing English "sotto" leaves Italian
    /// "sotto" alone. The mirror of <paramref name="wordsByLanguage"/>.
    /// </param>
    public static WordVectors ReadNumberbatch(
        string path,
        IReadOnlyList<string>? languages = null,
        int? maxWords = null,
        IReadOnlyDictionary<string, ISet<string>>? wordsByLanguage = null,
        bool singleWordsOnly = true,
        IReadOnlyDictionary<string, ISet<string>>? excludeByLanguage = null)
    {
        Stream stream = File.OpenRead(path);
        if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
            stream = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(stream);
        return ReadNumberbatch(reader, languages, maxWords, wordsByLanguage, singleWordsOnly, excludeByLanguage);
    }

    /// <summary>Loads embeddings from a reader (Numberbatch text format). See <see cref="ReadNumberbatch(string, IReadOnlyList{string}, int?, IReadOnlyDictionary{string, ISet{string}}, bool, IReadOnlyDictionary{string, ISet{string}})"/>.</summary>
    public static WordVectors ReadNumberbatch(
        TextReader reader,
        IReadOnlyList<string>? languages = null,
        int? maxWords = null,
        IReadOnlyDictionary<string, ISet<string>>? wordsByLanguage = null,
        bool singleWordsOnly = true,
        IReadOnlyDictionary<string, ISet<string>>? excludeByLanguage = null)
    {
        var allowed = languages is null or { Count: 0 }
            ? null
            : new HashSet<string>(languages, StringComparer.OrdinalIgnoreCase);
        var vectors = new WordVectors();

        string? line;
        bool first = true;

        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0) continue;

            // Decide on the KEY alone before splitting the ~300 numbers that follow it — the
            // full multilingual archive is ~9M lines, most of them unwanted languages.
            int space = line.IndexOf(' ');
            if (space <= 0) continue;
            string key = line[..space];

            // Skip the "<count> <dim>" header if present.
            if (first)
            {
                first = false;
                if (int.TryParse(key, out _) && int.TryParse(line[(space + 1)..].Trim(), out _))
                    continue;
            }

            ParseKey(key, out string lang, out string word);

            if (allowed is not null && !allowed.Contains(lang))
                continue; // language not requested

            if (singleWordsOnly && !IsSingleWord(word))
                continue;

            if (excludeByLanguage is not null &&
                excludeByLanguage.TryGetValue(lang, out var veto) &&
                veto.Contains(word))
                continue;

            if (wordsByLanguage is not null &&
                wordsByLanguage.TryGetValue(lang, out var vocabulary) &&
                !vocabulary.Contains(word))
                continue;

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;

            var vector = new float[parts.Length - 1];
            bool ok = true;
            for (int i = 1; i < parts.Length; i++)
            {
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out vector[i - 1]))
                {
                    ok = false;
                    break;
                }
            }
            if (!ok) continue;

            vectors.Add(word, lang, vector);

            if (maxWords is { } limit && vectors.Count >= limit)
                break;
        }

        return vectors;
    }

    // A usable lerp step: a single all-letter word — no underscores (compounds), digits, or
    // punctuation. char.IsLetter keeps accented/non-Latin letters, so it stays multilingual.
    private static bool IsSingleWord(string word)
    {
        if (word.Length == 0) return false;
        foreach (char c in word)
            if (!char.IsLetter(c)) return false;
        return true;
    }

    private static void ParseKey(string key, out string lang, out string word)
    {
        // "/c/<lang>/<term>" (multilingual), optionally "/c/<lang>/<term>/<pos>" (POS-tagged
        // ConceptNet exports — the trailing sense segment is dropped, keeping the term). Anything
        // else has no language and is refused.
        if (key.StartsWith("/c/", StringComparison.Ordinal))
        {
            var body = key.Substring(3);
            int slash = body.IndexOf('/');
            if (slash > 0 && slash < body.Length - 1)
            {
                lang = body[..slash];
                word = body[(slash + 1)..];
                int pos = word.IndexOf('/');
                if (pos > 0) word = word[..pos];
                return;
            }
        }

        throw new InvalidDataException(
            $"'{key}' carries no language — read the multilingual Numberbatch file, whose keys are /c/<language>/<term> (docs/DATA.md).");
    }
}
