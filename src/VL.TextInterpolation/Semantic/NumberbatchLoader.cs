using System.Globalization;

namespace VL.TextInterpolation.Semantic;

/// <summary>
/// Loads ConceptNet Numberbatch embeddings (CC BY-SA 4.0) into <see cref="WordVectors"/>.
/// The multilingual file uses keys like <c>/c/en/cat</c>; the per-language files use bare terms.
/// Both are handled. Words keep their language code, and languages combine SYMMETRICALLY: a
/// spelling that exists in several languages (en <i>gift</i> vs de <i>Gift</i>) keeps every
/// reading — no priority, no owner, load order means nothing. The journey engages whichever
/// reading fits, by proximity.
/// Prefer building a pack once with the PackBuilder tool over loading raw text at runtime
/// (docs/DESIGN.md §11, §13).
/// </summary>
public static class NumberbatchLoader
{
    /// <summary>Loads embeddings from a Numberbatch text file.</summary>
    /// <param name="path">Path to the Numberbatch .txt (or per-language .txt) file.</param>
    /// <param name="languages">Languages to keep (an unordered selection). Null = all languages.</param>
    /// <param name="maxWords">If given, stop after loading this many words (a simple top-of-file subset).</param>
    /// <param name="wordsByLanguage">
    /// Optional per-language allowlists: a word is kept only if its language's set contains it
    /// (key "" = entries with unknown language). A language with no entry keeps everything. This is
    /// where vocabulary curation lives — the frequency cut and lemma filtering are applied by
    /// building these sets (see the PackBuilder tool), keeping word quality a DATA decision rather
    /// than engine code.
    /// </param>
    /// <param name="singleWordsOnly">Drop ConceptNet's multi-word concept nodes and named entities (e.g. <c>pet_animal</c>) — keep only single all-letter words. Default true.</param>
    /// <param name="exclude">
    /// Optional blocklist: words never loaded, in any language (junk tokens, slurs — the
    /// curation veto; see the PackBuilder tool's --exclude).
    /// </param>
    public static WordVectors Load(
        string path,
        IReadOnlyList<string>? languages = null,
        int? maxWords = null,
        IReadOnlyDictionary<string, ISet<string>>? wordsByLanguage = null,
        bool singleWordsOnly = true,
        IReadOnlySet<string>? exclude = null)
    {
        using var reader = new StreamReader(path);
        return LoadFrom(reader, languages, maxWords, wordsByLanguage, singleWordsOnly, exclude);
    }

    /// <summary>Loads embeddings from a reader (Numberbatch text format). See <see cref="Load"/>.</summary>
    public static WordVectors LoadFrom(
        TextReader reader,
        IReadOnlyList<string>? languages = null,
        int? maxWords = null,
        IReadOnlyDictionary<string, ISet<string>>? wordsByLanguage = null,
        bool singleWordsOnly = true,
        IReadOnlySet<string>? exclude = null)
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

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // Skip the "<count> <dim>" header if present.
            if (first)
            {
                first = false;
                if (parts.Length == 2 && int.TryParse(parts[0], out _) && int.TryParse(parts[1], out _))
                    continue;
            }

            if (parts.Length < 2) continue;

            ParseKey(parts[0], out string lang, out string word);

            if (allowed is not null && !allowed.Contains(lang))
                continue; // language not requested

            if (singleWordsOnly && !IsSingleWord(word))
                continue;

            if (exclude is not null && exclude.Contains(word))
                continue;

            if (wordsByLanguage is not null &&
                wordsByLanguage.TryGetValue(lang, out var allow) &&
                !allow.Contains(word))
                continue;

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
        // ConceptNet exports — the trailing sense segment is dropped, keeping the term), or a
        // bare term (per-language files, language unknown).
        if (key.StartsWith("/c/", StringComparison.Ordinal))
        {
            var body = key.Substring(3);
            int slash = body.IndexOf('/');
            if (slash > 0)
            {
                lang = body[..slash];
                word = body[(slash + 1)..];
                int pos = word.IndexOf('/');
                if (pos > 0) word = word[..pos];
                return;
            }

            lang = string.Empty;
            word = body;
            return;
        }

        lang = string.Empty;
        word = key;
    }
}
