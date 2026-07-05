using System.Text.RegularExpressions;

namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Loads IPA transcription data from external sources.
/// 
/// <para>
/// Supported formats:
/// - TSV (tab-separated): word\tIPA\t[language]
/// - CMU Pronouncing Dictionary format: WORD  F OW N IY M
/// - JSON: {"word": "ipa", ...}
/// </para>
/// 
/// <para>
/// Recommended data sources:
/// - CMU Pronouncing Dictionary: http://www.speech.cs.cmu.edu/cgi-bin/cmudict
/// - Wiktionary dumps: https://dumps.wikimedia.org/
/// - Open IPA datasets on GitHub
/// </para>
/// </summary>
internal static class IpaDataLoader
{
    // CMU ARPAbet to IPA mapping
    private static readonly Dictionary<string, string> ArpabetToIpa = new(StringComparer.OrdinalIgnoreCase)
    {
        // Vowels
        { "AA", "ɑ" },   // odd
        { "AE", "æ" },   // at
        { "AH", "ʌ" },   // hut (also schwa when unstressed)
        { "AO", "ɔ" },   // ought
        { "AW", "aʊ" },  // cow
        { "AY", "aɪ" },  // hide
        { "EH", "ɛ" },   // ed
        { "ER", "ɝ" },   // hurt
        { "EY", "eɪ" },  // ate
        { "IH", "ɪ" },   // it
        { "IY", "i" },   // eat
        { "OW", "oʊ" },  // oat
        { "OY", "ɔɪ" },  // toy
        { "UH", "ʊ" },   // hood
        { "UW", "u" },   // two
        
        // Consonants
        { "B", "b" },
        { "CH", "tʃ" },
        { "D", "d" },
        { "DH", "ð" },   // the
        { "F", "f" },
        { "G", "ɡ" },
        { "HH", "h" },
        { "JH", "dʒ" },  // judge
        { "K", "k" },
        { "L", "l" },
        { "M", "m" },
        { "N", "n" },
        { "NG", "ŋ" },   // sing
        { "P", "p" },
        { "R", "ɹ" },
        { "S", "s" },
        { "SH", "ʃ" },
        { "T", "t" },
        { "TH", "θ" },   // think
        { "V", "v" },
        { "W", "w" },
        { "Y", "j" },
        { "Z", "z" },
        { "ZH", "ʒ" },   // measure
    };
    
    /// <summary>
    /// Loads IPA data from a TSV file.
    /// Format: word[TAB]ipa[TAB]language (language is optional)
    /// Lines starting with # are comments.
    /// </summary>
    public static Dictionary<string, string> LoadTsv(string filePath)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var line in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;
            
            var parts = line.Split('\t');
            if (parts.Length >= 2)
            {
                string word = parts[0].Trim().ToLowerInvariant();
                string ipa = parts[1].Trim();
                
                if (!string.IsNullOrEmpty(word) && !string.IsNullOrEmpty(ipa))
                {
                    result[word] = ipa;
                }
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// Loads IPA data from the open-dict-data/ipa-dict format.
    /// Format: word[TAB]/ipa/, /ipa2/  (multiple pronunciations possible)
    /// Files from: https://github.com/open-dict-data/ipa-dict
    /// </summary>
    public static Dictionary<string, string> LoadIpaDictFile(string filePath)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var line in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            
            var tabIndex = line.IndexOf('\t');
            if (tabIndex > 0)
            {
                string originalWord = line[..tabIndex].Trim();
                string word = originalWord.ToLowerInvariant();
                string ipaField = line[(tabIndex + 1)..].Trim();
                
                // Extract first pronunciation - format: /ipa/, /ipa2/
                // Take first one (before comma if multiple)
                var commaIndex = ipaField.IndexOf(',');
                if (commaIndex > 0)
                    ipaField = ipaField[..commaIndex];
                
                // Remove /slashes/
                string ipa = ipaField.Trim().Trim('/');
                
                // Validate word - filter out junk entries (pass original for case check)
                if (!string.IsNullOrEmpty(word) && !string.IsNullOrEmpty(ipa) && IsValidWord(originalWord))
                {
                    result[word] = ipa;
                }
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// Validates that a word is suitable for phonetic interpolation.
    /// Filters out abbreviations, single letters with punctuation, prefixes/suffixes, and other junk.
    /// </summary>
    private static bool IsValidWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
            return false;
        
        // Single letters: only allow known single-letter words (articles, conjunctions, pronouns)
        // Not letter names like "a" (the letter), "e" (the letter), etc.
        if (word.Length == 1)
        {
            char c = char.ToLowerInvariant(word[0]);
            // Known single-letter words:
            // "a" - English article, Spanish/Portuguese preposition
            // "i" - English pronoun
            // "o" - Spanish/Portuguese/Italian conjunction "or", article
            // "y" - Spanish conjunction "and"
            // "e" - Spanish/Portuguese/Italian conjunction "and"
            // "u" - Spanish conjunction "or" (before o/ho)
            return c is 'a' or 'i' or 'o' or 'y' or 'e' or 'u';
        }
        
        // Filter out entries like "a.", "b.", "u.", "t." (single letter + punctuation)
        if (word.Length == 2 && char.IsLetter(word[0]) && !char.IsLetter(word[1]))
            return false;
        
        // Filter out entries that are mostly punctuation or numbers
        int letterCount = word.Count(char.IsLetter);
        if (letterCount < word.Length / 2)
            return false;
        
        // Filter out entries that end with just a dot (abbreviations like "mr.", "dr.")
        // unless they're longer words
        if (word.EndsWith('.') && word.Length <= 4)
            return false;
        
        // Filter out entries with multiple consecutive dots or unusual punctuation
        if (word.Contains("..") || word.Contains("--"))
            return false;
        
        // Filter out prefix entries (ending with hyphen like "di-", "pre-", "anti-")
        // These are word fragments, not standalone words
        if (word.EndsWith('-'))
            return false;
        
        // Filter out suffix entries (starting with hyphen like "-tion", "-ing")
        if (word.StartsWith('-'))
            return false;
        
        // Filter out all-caps abbreviations (like "DP", "USA", "NATO")
        // Allow if it's a single letter word that passed earlier checks
        if (word.Length >= 2 && word.All(c => !char.IsLetter(c) || char.IsUpper(c)))
            return false;
        
        return true;
    }
    
    /// <summary>
    /// Loads all IPA dictionaries from a directory containing ipa-dict format files.
    /// Returns a dictionary keyed by language code (en, es, fr, de, pt, etc.)
    /// </summary>
    public static Dictionary<string, Dictionary<string, string>> LoadIpaDictDirectory(string directoryPath)
    {
        var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        
        // Map file names to language codes
        var languageMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "en_US.txt", "en" },
            { "en_UK.txt", "en-uk" },
            { "es_ES.txt", "es" },
            { "es_MX.txt", "es-mx" },
            { "fr_FR.txt", "fr" },
            { "fr_QC.txt", "fr-qc" },
            { "de.txt", "de" },
            { "pt_BR.txt", "pt" },
            { "it.txt", "it" },
            { "nl.txt", "nl" },
        };
        
        foreach (var file in Directory.GetFiles(directoryPath, "*.txt"))
        {
            var fileName = Path.GetFileName(file);
            
            // Try to get language code from our map, or extract from filename
            string langCode;
            if (languageMap.TryGetValue(fileName, out var mapped))
            {
                langCode = mapped;
            }
            else
            {
                // Use filename without extension (e.g., "de.txt" -> "de")
                langCode = Path.GetFileNameWithoutExtension(file).Split('_')[0].ToLowerInvariant();
            }
            
            var dict = LoadIpaDictFile(file);
            if (dict.Count > 0)
            {
                result[langCode] = dict;
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// Loads IPA data from a TSV stream.
    /// </summary>
    public static Dictionary<string, string> LoadTsv(Stream stream)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        using var reader = new StreamReader(stream);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;
            
            var parts = line.Split('\t');
            if (parts.Length >= 2)
            {
                string word = parts[0].Trim().ToLowerInvariant();
                string ipa = parts[1].Trim();
                
                if (!string.IsNullOrEmpty(word) && !string.IsNullOrEmpty(ipa))
                {
                    result[word] = ipa;
                }
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// Loads the CMU Pronouncing Dictionary.
    /// Format: WORD  P R OW N UH N S IY EY SH AH N
    /// Converts ARPAbet phonemes to IPA.
    /// 
    /// Download from: http://www.speech.cs.cmu.edu/cgi-bin/cmudict
    /// Or: https://github.com/cmusphinx/cmudict
    /// </summary>
    public static Dictionary<string, string> LoadCmuDict(string filePath)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        foreach (var line in File.ReadLines(filePath))
        {
            // Skip comments (lines starting with ;;;)
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith(";;;"))
                continue;
            
            // Format: WORD  P R OW N UH N S
            // or: WORD(1)  P R OW N UH N S (for alternate pronunciations)
            var match = Regex.Match(line, @"^([A-Z']+)(?:\(\d+\))?\s+(.+)$");
            if (match.Success)
            {
                string word = match.Groups[1].Value.ToLowerInvariant();
                string arpabet = match.Groups[2].Value;
                
                // Convert ARPAbet to IPA
                string ipa = ConvertArpabetToIpa(arpabet);
                
                // Only store first pronunciation (skip alternates)
                if (!result.ContainsKey(word))
                {
                    result[word] = ipa;
                }
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// Loads CMU dictionary from a stream.
    /// </summary>
    public static Dictionary<string, string> LoadCmuDict(Stream stream)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        using var reader = new StreamReader(stream);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith(";;;"))
                continue;
            
            var match = Regex.Match(line, @"^([A-Z']+)(?:\(\d+\))?\s+(.+)$");
            if (match.Success)
            {
                string word = match.Groups[1].Value.ToLowerInvariant();
                string arpabet = match.Groups[2].Value;
                string ipa = ConvertArpabetToIpa(arpabet);
                
                if (!result.ContainsKey(word))
                {
                    result[word] = ipa;
                }
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// Converts ARPAbet phoneme string to IPA.
    /// </summary>
    public static string ConvertArpabetToIpa(string arpabet)
    {
        var result = new System.Text.StringBuilder();
        
        // Split by whitespace
        var phonemes = arpabet.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var phoneme in phonemes)
        {
            // Remove stress markers (0, 1, 2)
            string basePhoneme = Regex.Replace(phoneme, @"\d+$", "");
            
            if (ArpabetToIpa.TryGetValue(basePhoneme, out var ipa))
            {
                result.Append(ipa);
            }
            else
            {
                // Unknown phoneme - keep as-is
                result.Append(basePhoneme.ToLowerInvariant());
            }
        }
        
        return result.ToString();
    }
    
    /// <summary>
    /// Loads IPA data from a JSON file.
    /// Format: {"word": "ipa", "word2": "ipa2", ...}
    /// </summary>
    public static Dictionary<string, string> LoadJson(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return LoadJsonString(json);
    }
    
    /// <summary>
    /// Loads IPA data from a JSON string.
    /// </summary>
    public static Dictionary<string, string> LoadJsonString(string json)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        
        // Simple JSON parsing (no external dependencies)
        // Expects: {"word": "ipa", ...}
        var pattern = new Regex(@"""([^""]+)""\s*:\s*""([^""]+)""");
        foreach (Match match in pattern.Matches(json))
        {
            string word = match.Groups[1].Value.ToLowerInvariant();
            string ipa = match.Groups[2].Value;
            result[word] = ipa;
        }
        
        return result;
    }
    
    /// <summary>
    /// Downloads and loads the CMU dictionary from GitHub.
    /// This is a convenience method for quick setup.
    /// </summary>
    public static async Task<Dictionary<string, string>> DownloadCmuDictAsync(
        HttpClient? httpClient = null,
        CancellationToken cancellationToken = default)
    {
        const string url = "https://raw.githubusercontent.com/cmusphinx/cmudict/master/cmudict.dict";
        
        var client = httpClient ?? new HttpClient();
        var shouldDispose = httpClient == null;
        
        try
        {
            using var stream = await client.GetStreamAsync(url, cancellationToken);
            return LoadCmuDict(stream);
        }
        finally
        {
            if (shouldDispose)
                client.Dispose();
        }
    }
    
    /// <summary>
    /// Creates a sample TSV file showing the expected format.
    /// </summary>
    public static void CreateSampleTsv(string filePath)
    {
        var sample = @"# IPA Transcription Data
# Format: word[TAB]ipa[TAB]language (optional)
# Lines starting with # are comments

# Spanish
aceptar	aθeptaɾ	es
amor	amoɾ	es
corazón	koɾaθon	es
noche	notʃe	es

# Portuguese  
aceitar	asejtar	pt
coração	kuɾɐsɐ̃w	pt
noite	nojte	pt

# Italian
accettare	attʃettare	it
amore	amore	it
cuore	kwɔre	it
notte	nɔtte	it

# French
accepter	aksɛpte	fr
amour	amuʁ	fr
cœur	kœʁ	fr
nuit	nɥi	fr

# German
akzeptieren	aktsɛptiːrən	de
herz	hɛʁts	de
nacht	naxt	de

# English
accept	əksɛpt	en
heart	hɑːrt	en
love	lʌv	en
night	naɪt	en
";
        
        File.WriteAllText(filePath, sample);
    }
}
