namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// Factory interface for loading dictionaries from files or other sources.
/// Implement this to add support for new dictionary formats.
/// </summary>
public interface IWordDictionaryProvider
{
    /// <summary>
    /// Human-readable name for this provider (e.g., "Hunspell Dictionary Provider").
    /// </summary>
    string Name { get; }

    /// <summary>
    /// File extensions this provider can handle (e.g., [".dic", ".txt", ".csv"]).
    /// Used for auto-detection when loading folders.
    /// </summary>
    IReadOnlyList<string> SupportedExtensions { get; }

    /// <summary>
    /// Check if this provider can load the given source.
    /// May inspect file headers, extensions, or content.
    /// </summary>
    bool CanLoad(string path);

    /// <summary>
    /// Load a dictionary from the given path.
    /// </summary>
    /// <param name="path">Path to the dictionary file or folder.</param>
    /// <param name="options">Optional provider-specific options.</param>
    IWordDictionary Load(string path, DictionaryLoadOptions? options = null);

    /// <summary>
    /// Asynchronously load a dictionary. Preferred for large files.
    /// </summary>
    Task<IWordDictionary> LoadAsync(string path, DictionaryLoadOptions? options = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Options for loading dictionaries. Providers may use these or ignore them.
/// </summary>
public record DictionaryLoadOptions
{
    /// <summary>
    /// Override the auto-detected language code.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Override the auto-detected region code.
    /// </summary>
    public string? Region { get; init; }

    /// <summary>
    /// Custom name for the dictionary (overrides auto-detected name).
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Text encoding to use when reading the file. Null = auto-detect.
    /// </summary>
    public System.Text.Encoding? Encoding { get; init; }

    /// <summary>
    /// Whether to normalize words to lowercase.
    /// </summary>
    public bool NormalizeToLower { get; init; } = true;

    /// <summary>
    /// Whether to strip diacritics/accents for matching purposes.
    /// Original forms are preserved in output.
    /// </summary>
    public bool IgnoreDiacritics { get; init; } = false;

    /// <summary>
    /// Minimum word length to include. Useful for filtering out abbreviations.
    /// </summary>
    public int MinWordLength { get; init; } = 1;

    /// <summary>
    /// Maximum word length to include. Useful for filtering out compound words.
    /// </summary>
    public int MaxWordLength { get; init; } = int.MaxValue;

    /// <summary>
    /// Provider-specific additional options.
    /// </summary>
    public IReadOnlyDictionary<string, object>? ExtendedOptions { get; init; }
}
