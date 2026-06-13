namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// Core abstraction for any word dictionary, regardless of format or source.
/// Implementations should be immutable and thread-safe for vvvv dataflow compatibility.
/// </summary>
public interface IWordDictionary
{
    /// <summary>
    /// Check if a word exists in the dictionary.
    /// </summary>
    bool Contains(string word);

    /// <summary>
    /// All words in the dictionary. May be lazy-loaded.
    /// </summary>
    IEnumerable<string> Words { get; }

    /// <summary>
    /// Number of words in the dictionary.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// ISO 639-1 language code (e.g., "en", "es", "de"). Null if unknown or mixed.
    /// </summary>
    string? Language { get; }

    /// <summary>
    /// ISO 3166-1 region code (e.g., "US", "GB", "MX"). Null if generic or unknown.
    /// </summary>
    string? Region { get; }

    /// <summary>
    /// Human-readable name for this dictionary.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Find words that differ by at most maxEditDistance edits.
    /// Useful for word ladder pathfinding.
    /// </summary>
    IEnumerable<string> GetNeighbors(string word, int maxEditDistance = 1);

    /// <summary>
    /// Find words matching a prefix. Useful for typeahead and word completion.
    /// </summary>
    IEnumerable<string> GetByPrefix(string prefix, int maxResults = 100);

    /// <summary>
    /// Find words of a specific length. Useful for word ladder optimization.
    /// </summary>
    IEnumerable<string> GetByLength(int length);
}

/// <summary>
/// Extended interface for dictionaries that provide phonetic information.
/// </summary>
public interface IPhoneticDictionary : IWordDictionary
{
    /// <summary>
    /// Get IPA pronunciation(s) for a word. Returns empty if word not found.
    /// Some words have multiple pronunciations (e.g., "read" as /riːd/ or /rɛd/).
    /// </summary>
    IReadOnlyList<string> GetPronunciations(string word);

    /// <summary>
    /// Check if phonetic data is available for a word.
    /// </summary>
    bool HasPronunciation(string word);

    /// <summary>
    /// All words that have phonetic transcriptions available.
    /// </summary>
    IEnumerable<string> WordsWithPronunciations { get; }
}

/// <summary>
/// Extended interface for dictionaries that can suggest corrections.
/// Typically implemented by Hunspell-based dictionaries.
/// </summary>
public interface ISpellCheckDictionary : IWordDictionary
{
    /// <summary>
    /// Get spelling suggestions for a potentially misspelled word.
    /// </summary>
    IReadOnlyList<string> Suggest(string word, int maxSuggestions = 10);

    /// <summary>
    /// Check if a word is valid according to affix rules.
    /// More sophisticated than simple Contains() for morphologically rich languages.
    /// </summary>
    bool IsValidWord(string word);
}
