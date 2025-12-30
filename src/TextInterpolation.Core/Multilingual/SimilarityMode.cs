namespace VL.TextInterpolation;

/// <summary>
/// Defines how similarity between words is measured in multilingual interpolation.
/// Each mode creates different intermediate states during transitions.
/// 
/// <example>
/// Transitioning "noche" (ES) → "night" (EN):
/// - Orthographic: noche → noite → notte → night (visually similar spellings)
/// - Phonetic: noche → notʃe → nait → night (similar sounds)
/// - Semantic: noche → nuit → nacht → night (same meaning across languages)
/// </example>
/// </summary>
public enum SimilarityMode
{
    /// <summary>
    /// Words with similar spelling are considered close.
    /// Creates visually continuous transitions.
    /// 
    /// <para>
    /// Best for: Visual poetry, text animations where appearance matters.
    /// Example: "amor" → "amore" → "amour" (spelling evolves smoothly)
    /// </para>
    /// 
    /// <remarks>
    /// Implemented via edit distance (Levenshtein) and character overlap.
    /// No external dependencies required.
    /// </remarks>
    /// </summary>
    Orthographic,
    
    /// <summary>
    /// Words that sound similar are considered close.
    /// Creates phonetically flowing transitions.
    /// 
    /// <para>
    /// Best for: Spoken word, audio-visual pieces, musical text.
    /// Example: "coeur" → "core" → "heart" (sound bridges)
    /// </para>
    /// 
    /// <remarks>
    /// Implemented via phonetic encoding (Soundex, Metaphone, or IPA).
    /// </remarks>
    /// </summary>
    Phonetic,
    
    /// <summary>
    /// Words with similar meaning are considered close.
    /// Creates semantically coherent transitions.
    /// 
    /// <para>
    /// Best for: Conceptual art, meaning-focused pieces, translations.
    /// Example: "love" → "amour" → "amore" → "amor" (meaning preserved)
    /// </para>
    /// 
    /// <remarks>
    /// Requires word embeddings (e.g., MUSE, LASER, multilingual-BERT).
    /// Falls back to Orthographic if embeddings unavailable.
    /// </remarks>
    /// </summary>
    Semantic
}
