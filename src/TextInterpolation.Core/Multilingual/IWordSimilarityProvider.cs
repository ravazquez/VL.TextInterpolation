namespace VL.TextInterpolation;

/// <summary>
/// Represents a word with its associated language.
/// Used in multilingual interpolation to track which language each word belongs to.
/// </summary>
/// <param name="Word">The word text (normalized to lowercase).</param>
/// <param name="Language">ISO 639-1 language code (e.g., "es", "en", "fr", "it", "pt").</param>
/// <param name="Embedding">Optional embedding vector for semantic similarity. Null for orthographic-only.</param>
public readonly record struct MultilingualWord(
    string Word,
    string Language,
    float[]? Embedding = null
)
{
    /// <summary>
    /// Creates a word with automatic normalization.
    /// </summary>
    public static MultilingualWord Create(string word, string language, float[]? embedding = null) =>
        new(word.Trim().ToLowerInvariant(), language.ToLowerInvariant(), embedding);
    
    /// <summary>
    /// Display string for debugging.
    /// </summary>
    public override string ToString() => $"{Word} ({Language})";
}

/// <summary>
/// Result of finding the nearest word in the multilingual space.
/// </summary>
/// <param name="Word">The matched word.</param>
/// <param name="Distance">Distance from the query (lower = more similar). Scale depends on similarity mode.</param>
public readonly record struct NearestWordResult(
    MultilingualWord Word,
    float Distance
);

/// <summary>
/// Provides word embeddings and nearest-neighbor search for multilingual interpolation.
/// 
/// <para>
/// This interface abstracts the similarity computation, allowing different implementations:
/// - <see cref="OrthographicSimilarityProvider"/>: Edit distance based (ships with library)
/// - Future: MUSE/LASER based semantic embeddings
/// </para>
/// 
/// <remarks>
/// Implementations should be stateless and thread-safe.
/// </remarks>
/// </summary>
public interface IWordSimilarityProvider
{
    /// <summary>
    /// The similarity mode this provider implements.
    /// </summary>
    SimilarityMode Mode { get; }
    
    /// <summary>
    /// Languages supported by this provider.
    /// </summary>
    IReadOnlySet<string> SupportedLanguages { get; }
    
    /// <summary>
    /// Gets all known words in the dictionary.
    /// </summary>
    IEnumerable<MultilingualWord> AllWords { get; }
    
    /// <summary>
    /// Computes the distance between two words.
    /// Lower values indicate higher similarity.
    /// </summary>
    /// <param name="a">First word.</param>
    /// <param name="b">Second word.</param>
    /// <returns>Distance value (interpretation depends on Mode).</returns>
    float ComputeDistance(string a, string b);
    
    /// <summary>
    /// Finds the nearest known word to a query string.
    /// </summary>
    /// <param name="query">The word to find neighbors for.</param>
    /// <param name="excludeLanguages">Optional languages to exclude from results.</param>
    /// <returns>The nearest word and its distance.</returns>
    NearestWordResult FindNearest(string query, IReadOnlySet<string>? excludeLanguages = null);
    
    /// <summary>
    /// Finds multiple nearest words to a query.
    /// </summary>
    /// <param name="query">The word to find neighbors for.</param>
    /// <param name="count">Maximum number of results.</param>
    /// <param name="excludeLanguages">Optional languages to exclude from results.</param>
    /// <returns>Nearest words ordered by distance (ascending).</returns>
    IEnumerable<NearestWordResult> FindNearestN(string query, int count, IReadOnlySet<string>? excludeLanguages = null);
    
    /// <summary>
    /// Interpolates between two words at the given progress, finding the best intermediate word.
    /// </summary>
    /// <param name="from">Source word.</param>
    /// <param name="to">Target word.</param>
    /// <param name="progress">Interpolation progress (0 = from, 1 = to).</param>
    /// <returns>The best intermediate word for this progress value.</returns>
    NearestWordResult InterpolateWord(string from, string to, float progress);
}
