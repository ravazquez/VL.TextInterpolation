using System.Globalization;

namespace VL.TextInterpolation.Semantic;

/// <summary>
/// Loads ConceptNet Numberbatch embeddings (CC BY-SA 4.0) into <see cref="WordVectors"/>.
/// The multilingual file uses keys like <c>/c/en/cat</c>; the per-language files use bare terms.
/// Both are handled. Subset by language and/or word count to keep memory light (docs/DESIGN.md §11).
/// </summary>
public static class NumberbatchLoader
{
    /// <summary>Loads embeddings from a Numberbatch text file.</summary>
    /// <param name="path">Path to the Numberbatch .txt (or per-language .txt) file.</param>
    /// <param name="languages">If given, only keep words tagged with these ISO codes (e.g. "en", "es"). Null = all.</param>
    /// <param name="maxWords">If given, stop after loading this many words (a simple top-of-file subset).</param>
    /// <param name="words">If given, keep only these exact words — an allowlist (e.g. your dictionary's vocabulary). Null = all. This is the principled way to subset: load vectors only for words you actually use.</param>
    /// <param name="singleWordsOnly">Drop ConceptNet's multi-word concept nodes and named entities (e.g. <c>pet_animal</c>, <c>riley_b_king</c>) — keep only single all-letter words. Default true: this is a text-morph library, so concept nodes are unusable as steps. (Intersect with a real dictionary via <paramref name="words"/> to also drop single-token proper nouns.)</param>
    public static WordVectors Load(string path, ISet<string>? languages = null, int? maxWords = null, ISet<string>? words = null, bool singleWordsOnly = true)
    {
        using var reader = new StreamReader(path);
        return LoadFrom(reader, languages, maxWords, words, singleWordsOnly);
    }

    /// <summary>Loads embeddings from a reader (Numberbatch text format).</summary>
    public static WordVectors LoadFrom(TextReader reader, ISet<string>? languages = null, int? maxWords = null, ISet<string>? words = null, bool singleWordsOnly = true)
    {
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

            if (!TryParseKey(parts[0], languages, out var word))
                continue;

            if (singleWordsOnly && !IsSingleWord(word))
                continue;

            if (words is not null && !words.Contains(word))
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

            vectors.Add(word, vector);

            if (maxWords is { } limit && vectors.Count >= limit)
                break;
        }

        return vectors;
    }

    // A usable morph step: a single all-letter word — no underscores (compounds), digits, or
    // punctuation. char.IsLetter keeps accented/non-Latin letters, so it stays multilingual.
    private static bool IsSingleWord(string word)
    {
        if (word.Length == 0) return false;
        foreach (char c in word)
            if (!char.IsLetter(c)) return false;
        return true;
    }

    private static bool TryParseKey(string key, ISet<string>? languages, out string word)
    {
        // "/c/<lang>/<term>" (multilingual) or a bare term (per-language files).
        if (key.StartsWith("/c/", StringComparison.Ordinal))
        {
            var body = key.Substring(3);
            int slash = body.IndexOf('/');
            if (slash <= 0)
            {
                word = body;
                return languages is null;
            }

            string lang = body[..slash];
            word = body[(slash + 1)..];
            return languages is null || languages.Contains(lang);
        }

        word = key;
        return true; // bare term: keep (language unknown)
    }
}
