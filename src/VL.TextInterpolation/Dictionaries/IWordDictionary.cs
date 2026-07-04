namespace VL.TextInterpolation.Dictionaries;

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
    /// Find words of a specific length. Useful for word ladder optimization.
    /// </summary>
    IEnumerable<string> GetByLength(int length);
}
