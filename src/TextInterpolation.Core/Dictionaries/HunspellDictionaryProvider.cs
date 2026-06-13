using System.Text;
using System.Text.RegularExpressions;

namespace TextInterpolation.Core.Dictionaries;

/// <summary>
/// Provider for Hunspell dictionaries (.dic files with optional .aff affix files).
/// This is a basic implementation that reads word lists from .dic files.
/// 
/// For full Hunspell support (affix expansion, suggestions), consider:
/// - WeCantSpell.Hunspell (pure .NET, recommended)
/// - NHunspell (native wrapper, faster but platform-dependent)
/// 
/// Register a more capable provider if you need spell checking features.
/// </summary>
public sealed partial class HunspellDictionaryProvider : IWordDictionaryProvider
{
    public string Name => "Hunspell Dictionary (Basic)";

    public IReadOnlyList<string> SupportedExtensions => new[] { ".dic" };

    public bool CanLoad(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return false;

        return Path.GetExtension(path).Equals(".dic", StringComparison.OrdinalIgnoreCase);
    }

    public IWordDictionary Load(string path, DictionaryLoadOptions? options = null)
    {
        options ??= new DictionaryLoadOptions();
        
        var words = ReadHunspellWords(path, options);
        var (language, region) = ParseLanguageFromPath(path);
        var affPath = Path.ChangeExtension(path, ".aff");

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
        
        var words = await ReadHunspellWordsAsync(path, options, cancellationToken);
        var (language, region) = ParseLanguageFromPath(path);

        return new HashSetDictionary(
            words,
            name: options.Name ?? Path.GetFileNameWithoutExtension(path),
            language: options.Language ?? language,
            region: options.Region ?? region);
    }

    private static IEnumerable<string> ReadHunspellWords(string path, DictionaryLoadOptions options)
    {
        var encoding = options.Encoding ?? DetectEncoding(path);
        var lines = File.ReadLines(path, encoding).GetEnumerator();
        
        // First line in .dic files is the word count - skip it
        if (!lines.MoveNext())
            yield break;
        
        // If first line is a number, skip it
        if (int.TryParse(lines.Current.Trim(), out _))
        {
            // Word count line - continue to actual words
        }
        else
        {
            // First line is actually a word
            var word = ProcessHunspellLine(lines.Current, options);
            if (word != null)
                yield return word;
        }

        while (lines.MoveNext())
        {
            var word = ProcessHunspellLine(lines.Current, options);
            if (word != null)
                yield return word;
        }
    }

    private static async Task<List<string>> ReadHunspellWordsAsync(
        string path, 
        DictionaryLoadOptions options,
        CancellationToken cancellationToken)
    {
        var encoding = options.Encoding ?? DetectEncoding(path);
        var words = new List<string>();
        
        using var reader = new StreamReader(path, encoding);
        
        // Skip count line
        var firstLine = await reader.ReadLineAsync(cancellationToken);
        if (firstLine != null && !int.TryParse(firstLine.Trim(), out _))
        {
            var word = ProcessHunspellLine(firstLine, options);
            if (word != null)
                words.Add(word);
        }

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            var word = ProcessHunspellLine(line, options);
            if (word != null)
                words.Add(word);
        }
        
        return words;
    }

    private static string? ProcessHunspellLine(string line, DictionaryLoadOptions options)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        // Hunspell format: word/affixflags
        // We only want the word part
        var slashIndex = line.IndexOf('/');
        var word = slashIndex > 0 ? line[..slashIndex] : line;
        word = word.Trim();

        // Apply length filters
        if (word.Length < options.MinWordLength || word.Length > options.MaxWordLength)
            return null;

        // Normalize case if requested
        if (options.NormalizeToLower)
            word = word.ToLowerInvariant();

        return word;
    }

    /// <summary>
    /// Detect encoding from .aff file or default to UTF-8.
    /// </summary>
    private static Encoding DetectEncoding(string dicPath)
    {
        var affPath = Path.ChangeExtension(dicPath, ".aff");
        
        if (File.Exists(affPath))
        {
            try
            {
                // Read first few lines of .aff file to find SET directive
                foreach (var line in File.ReadLines(affPath).Take(20))
                {
                    if (line.StartsWith("SET ", StringComparison.OrdinalIgnoreCase))
                    {
                        var encodingName = line[4..].Trim();
                        return GetEncodingByName(encodingName);
                    }
                }
            }
            catch
            {
                // Fall through to default
            }
        }
        
        return Encoding.UTF8;
    }

    private static Encoding GetEncodingByName(string name)
    {
        return name.ToUpperInvariant() switch
        {
            "UTF-8" or "UTF8" => Encoding.UTF8,
            "ISO-8859-1" or "ISO8859-1" or "LATIN1" => Encoding.Latin1,
            "ISO-8859-15" or "ISO8859-15" or "LATIN9" => Encoding.GetEncoding("iso-8859-15"),
            "ISO-8859-2" or "ISO8859-2" => Encoding.GetEncoding("iso-8859-2"),
            "WINDOWS-1250" or "CP1250" => Encoding.GetEncoding(1250),
            "WINDOWS-1251" or "CP1251" => Encoding.GetEncoding(1251),
            "WINDOWS-1252" or "CP1252" => Encoding.GetEncoding(1252),
            "KOI8-R" => Encoding.GetEncoding("koi8-r"),
            "KOI8-U" => Encoding.GetEncoding("koi8-u"),
            _ => Encoding.UTF8
        };
    }

    private static (string? language, string? region) ParseLanguageFromPath(string path)
    {
        var filename = Path.GetFileNameWithoutExtension(path);
        
        // Handle patterns like: en_US, en-US, en_GB, de_DE, es_ES, etc.
        var match = LanguageRegionPattern().Match(filename);
        if (match.Success)
        {
            return (match.Groups[1].Value.ToLowerInvariant(), match.Groups[2].Value.ToUpperInvariant());
        }
        
        // Just language code: en, de, es
        if (filename.Length == 2 && filename.All(char.IsLetter))
        {
            return (filename.ToLowerInvariant(), null);
        }

        // Longer language codes: deu, eng, spa
        if (filename.Length == 3 && filename.All(char.IsLetter))
        {
            // Map ISO 639-2 to ISO 639-1
            var iso1 = Iso639_2To1(filename.ToLowerInvariant());
            return (iso1 ?? filename.ToLowerInvariant(), null);
        }

        return (null, null);
    }

    private static string? Iso639_2To1(string iso2)
    {
        return iso2 switch
        {
            "eng" => "en",
            "deu" or "ger" => "de",
            "spa" => "es",
            "fra" or "fre" => "fr",
            "por" => "pt",
            "ita" => "it",
            "nld" or "dut" => "nl",
            "rus" => "ru",
            "zho" or "chi" => "zh",
            "jpn" => "ja",
            "kor" => "ko",
            "ara" => "ar",
            "hin" => "hi",
            "pol" => "pl",
            "tur" => "tr",
            "ukr" => "uk",
            "vie" => "vi",
            "tha" => "th",
            "swe" => "sv",
            "nor" => "no",
            "dan" => "da",
            "fin" => "fi",
            "ces" or "cze" => "cs",
            "hun" => "hu",
            "ron" or "rum" => "ro",
            "ell" or "gre" => "el",
            "heb" => "he",
            "cat" => "ca",
            "eus" or "baq" => "eu",
            "glg" => "gl",
            _ => null
        };
    }

    [GeneratedRegex(@"^([a-zA-Z]{2,3})[-_]([a-zA-Z]{2,3})")]
    private static partial Regex LanguageRegionPattern();
}
