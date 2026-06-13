using System.Text;

namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// Provider for IPA phonetic dictionaries in tab-separated format.
/// Format: word[TAB]ipa_transcription
/// Supports multiple pronunciations per word (multiple lines with same word).
/// </summary>
public sealed class PhoneticDictionaryProvider : IWordDictionaryProvider
{
    public string Name => "IPA Phonetic Dictionary";

    public IReadOnlyList<string> SupportedExtensions => new[] { ".txt", ".ipa", ".dict" };

    public bool CanLoad(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return false;

        // Check if file contains tab-separated data (word + IPA)
        try
        {
            using var reader = new StreamReader(path);
            int tabCount = 0;
            for (int i = 0; i < 10; i++)
            {
                var line = reader.ReadLine();
                if (line == null) break;
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
                
                // If line contains exactly one tab and second part looks like IPA, it's phonetic
                var parts = line.Split('\t');
                if (parts.Length == 2 && ContainsIpaCharacters(parts[1]))
                {
                    tabCount++;
                }
            }
            return tabCount >= 3; // At least 3 valid lines
        }
        catch
        {
            return false;
        }
    }

    public IWordDictionary Load(string path, DictionaryLoadOptions? options = null)
    {
        options ??= new DictionaryLoadOptions();
        
        var (words, pronunciations) = ReadPhoneticData(path, options);
        var (language, region) = ParseLanguageFromPath(path);

        return new PhoneticDictionary(
            words,
            pronunciations,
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
        
        var (words, pronunciations) = await ReadPhoneticDataAsync(path, options, cancellationToken);
        var (language, region) = ParseLanguageFromPath(path);

        return new PhoneticDictionary(
            words,
            pronunciations,
            name: options.Name ?? Path.GetFileNameWithoutExtension(path),
            language: options.Language ?? language,
            region: options.Region ?? region);
    }

    private static (HashSet<string> words, Dictionary<string, List<string>> pronunciations) 
        ReadPhoneticData(string path, DictionaryLoadOptions options)
    {
        var encoding = options.Encoding ?? Encoding.UTF8;
        var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pronunciations = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in File.ReadLines(path, encoding))
        {
            ProcessPhoneticLine(line, options, words, pronunciations);
        }

        return (words, pronunciations);
    }

    private static async Task<(HashSet<string> words, Dictionary<string, List<string>> pronunciations)>
        ReadPhoneticDataAsync(string path, DictionaryLoadOptions options, CancellationToken cancellationToken)
    {
        var encoding = options.Encoding ?? Encoding.UTF8;
        var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pronunciations = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        using var reader = new StreamReader(path, encoding);
        
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            ProcessPhoneticLine(line, options, words, pronunciations);
        }

        return (words, pronunciations);
    }

    private static void ProcessPhoneticLine(
        string line,
        DictionaryLoadOptions options,
        HashSet<string> words,
        Dictionary<string, List<string>> pronunciations)
    {
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            return;

        var tabIndex = line.IndexOf('\t');
        if (tabIndex < 1)
            return;

        var word = line[..tabIndex].Trim();
        var ipa = line[(tabIndex + 1)..].Trim();

        // Apply length filters
        if (word.Length < options.MinWordLength || word.Length > options.MaxWordLength)
            return;

        // Normalize case if requested
        if (options.NormalizeToLower)
            word = word.ToLowerInvariant();

        words.Add(word);

        // Store pronunciation (words can have multiple pronunciations)
        if (!pronunciations.TryGetValue(word, out var ipas))
        {
            ipas = new List<string>();
            pronunciations[word] = ipas;
        }

        if (!ipas.Contains(ipa))
            ipas.Add(ipa);
    }

    private static bool ContainsIpaCharacters(string text)
    {
        // Check for common IPA characters
        return text.Any(c => 
            c == 'ə' || c == 'ɪ' || c == 'ʊ' || c == 'æ' || c == 'ɒ' || c == 'ʌ' || 
            c == 'ɛ' || c == 'ɔ' || c == 'ʃ' || c == 'ʒ' || c == 'θ' || c == 'ð' || 
            c == 'ŋ' || c == 'ɹ' || c == 'ɾ' || c == 'ʔ' || c == 'ɑ' || c == 'ː' || 
            c == '/' || (c >= '\u0250' && c <= '\u02AF')); // IPA Extensions Unicode block
    }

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
        
        // Pattern: just "en" or "de"
        if (filename.Length == 2 && filename.All(char.IsLetter))
        {
            return (filename.ToLowerInvariant(), null);
        }

        return (null, null);
    }
}

/// <summary>
/// Dictionary implementation with phonetic (IPA) data.
/// </summary>
public sealed class PhoneticDictionary : HashSetDictionary, IPhoneticDictionary
{
    private readonly IReadOnlyDictionary<string, List<string>> _pronunciations;

    public PhoneticDictionary(
        IEnumerable<string> words,
        Dictionary<string, List<string>> pronunciations,
        string name = "Phonetic Dictionary",
        string? language = null,
        string? region = null)
        : base(words, name, language, region)
    {
        _pronunciations = pronunciations;
    }

    public IReadOnlyList<string> GetPronunciations(string word)
    {
        if (_pronunciations.TryGetValue(word, out var ipas))
            return ipas;
        return Array.Empty<string>();
    }

    public bool HasPronunciation(string word)
    {
        return _pronunciations.ContainsKey(word);
    }

    public IEnumerable<string> WordsWithPronunciations => _pronunciations.Keys;
}
