using System.Text;

namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// Provider for simple plain text word lists (one word per line).
/// Supports .txt, .words, .list, and .wordlist extensions.
/// </summary>
public sealed class PlainTextDictionaryProvider : IWordDictionaryProvider
{
    public string Name => "Plain Text Dictionary";

    public IReadOnlyList<string> SupportedExtensions => new[] { ".txt", ".words", ".list", ".wordlist" };

    public bool CanLoad(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return false;

        var ext = Path.GetExtension(path);
        
        // Check extension
        if (SupportedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            // Peek at content to verify it's a word list, not tab-separated (phonetic)
            try
            {
                using var reader = new StreamReader(path);
                for (int i = 0; i < 5; i++)
                {
                    var line = reader.ReadLine();
                    if (line == null) break;
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
                    
                    // If line contains tab, it's probably a phonetic dictionary
                    if (line.Contains('\t'))
                        return false;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
        
        return false;
    }

    public IWordDictionary Load(string path, DictionaryLoadOptions? options = null)
    {
        options ??= new DictionaryLoadOptions();
        
        var words = ReadWords(path, options);
        var (language, region) = ParseLanguageFromPath(path);

        return new HashSetDictionary(
            words,
            name: options.Name ?? Path.GetFileNameWithoutExtension(path),
            language: options.Language ?? language,
            region: options.Region ?? region);
    }

    public async Task<IWordDictionary> LoadAsync(
        string path, 
        DictionaryLoadOptions? options = null, 
        CancellationToken cancellationToken = default)
    {
        options ??= new DictionaryLoadOptions();
        
        var words = await ReadWordsAsync(path, options, cancellationToken);
        var (language, region) = ParseLanguageFromPath(path);

        return new HashSetDictionary(
            words,
            name: options.Name ?? Path.GetFileNameWithoutExtension(path),
            language: options.Language ?? language,
            region: options.Region ?? region);
    }

    private static IEnumerable<string> ReadWords(string path, DictionaryLoadOptions options)
    {
        var encoding = options.Encoding ?? Encoding.UTF8;
        
        foreach (var line in File.ReadLines(path, encoding))
        {
            var word = ProcessLine(line, options);
            if (word != null)
                yield return word;
        }
    }

    private static async Task<List<string>> ReadWordsAsync(
        string path, 
        DictionaryLoadOptions options,
        CancellationToken cancellationToken)
    {
        var encoding = options.Encoding ?? Encoding.UTF8;
        var words = new List<string>();
        
        using var reader = new StreamReader(path, encoding);
        
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            var word = ProcessLine(line, options);
            if (word != null)
                words.Add(word);
        }
        
        return words;
    }

    private static string? ProcessLine(string line, DictionaryLoadOptions options)
    {
        // Skip empty lines and comments
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            return null;

        var word = line.Trim();
        
        // Apply length filters
        if (word.Length < options.MinWordLength || word.Length > options.MaxWordLength)
            return null;

        // Normalize case if requested
        if (options.NormalizeToLower)
            word = word.ToLowerInvariant();

        return word;
    }

    /// <summary>
    /// Try to extract language and region from filename patterns like:
    /// en_US.txt, de.txt, es-MX.words, english.txt
    /// </summary>
    private static (string? language, string? region) ParseLanguageFromPath(string path)
    {
        var filename = Path.GetFileNameWithoutExtension(path);
        
        // Pattern: en_US or en-US
        if (filename.Length >= 5 && (filename[2] == '_' || filename[2] == '-'))
        {
            var lang = filename[..2].ToLowerInvariant();
            var reg = filename[3..].ToUpperInvariant();
            if (reg.Length >= 2)
                reg = reg[..2];
            return (lang, reg);
        }
        
        // Pattern: en or de (just language)
        if (filename.Length == 2 && filename.All(char.IsLetter))
        {
            return (filename.ToLowerInvariant(), null);
        }

        // Common language names
        var langMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["english"] = "en",
            ["spanish"] = "es",
            ["german"] = "de",
            ["french"] = "fr",
            ["portuguese"] = "pt",
            ["italian"] = "it",
            ["dutch"] = "nl",
            ["russian"] = "ru",
            ["chinese"] = "zh",
            ["japanese"] = "ja",
            ["korean"] = "ko",
        };

        if (langMap.TryGetValue(filename, out var langCode))
        {
            return (langCode, null);
        }

        return (null, null);
    }
}
