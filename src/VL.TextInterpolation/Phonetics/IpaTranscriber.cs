namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Converts words to IPA (International Phonetic Alphabet) transcriptions.
/// Uses a combination of:
/// 1. Lookup in known IPA database
/// 2. Rule-based fallback (Spanish-like, the most regular orthography)
/// </summary>
internal class IpaTranscriber
{
    private readonly Dictionary<string, string> _ipaDatabase;

    public IpaTranscriber()
    {
        _ipaDatabase = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Load built-in IPA data
        LoadBuiltInData();
    }

    /// <summary>
    /// Gets IPA transcription for a word.
    /// First checks database, then falls back to rule-based transcription.
    /// </summary>
    public string Transcribe(string word)
    {
        if (string.IsNullOrEmpty(word))
            return "";

        word = word.ToLowerInvariant().Trim();

        // Try database lookup first
        if (_ipaDatabase.TryGetValue(word, out var ipa))
            return ipa;

        // Last resort: assume Spanish-like pronunciation (most phonetic)
        return TranscribeSpanish(word);
    }
    
    /// <summary>
    /// Adds IPA data from an external source.
    /// </summary>
    public void AddIpaData(IEnumerable<(string word, string ipa)> entries)
    {
        foreach (var (word, ipa) in entries)
        {
            _ipaDatabase[word.ToLowerInvariant()] = ipa;
        }
    }
    
    /// <summary>
    /// Adds IPA data from a dictionary.
    /// </summary>
    public void AddIpaData(IReadOnlyDictionary<string, string> entries)
    {
        foreach (var kvp in entries)
        {
            _ipaDatabase[kvp.Key.ToLowerInvariant()] = kvp.Value;
        }
    }
    
    /// <summary>
    /// Loads IPA data from a TSV file.
    /// Format: word[TAB]ipa[TAB]language (language optional)
    /// </summary>
    public void LoadTsvFile(string filePath)
    {
        var data = IpaDataLoader.LoadTsv(filePath);
        AddIpaData(data);
    }
    
    /// <summary>
    /// Loads the CMU Pronouncing Dictionary (English).
    /// Download from: https://github.com/cmusphinx/cmudict
    /// </summary>
    public void LoadCmuDict(string filePath)
    {
        var data = IpaDataLoader.LoadCmuDict(filePath);
        AddIpaData(data);
    }
    
    /// <summary>
    /// Downloads and loads the CMU dictionary from GitHub.
    /// Provides IPA for 134,000+ English words.
    /// </summary>
    public async Task LoadCmuDictFromWebAsync(
        HttpClient? httpClient = null,
        CancellationToken cancellationToken = default)
    {
        var data = await IpaDataLoader.DownloadCmuDictAsync(httpClient, cancellationToken);
        AddIpaData(data);
    }
    
    /// <summary>
    /// Loads IPA data from a JSON file.
    /// Format: {"word": "ipa", ...}
    /// </summary>
    public void LoadJsonFile(string filePath)
    {
        var data = IpaDataLoader.LoadJson(filePath);
        AddIpaData(data);
    }
    
    /// <summary>
    /// Gets the number of words in the IPA database.
    /// </summary>
    public int DatabaseCount => _ipaDatabase.Count;
    
    /// <summary>
    /// Checks if a word is in the IPA database (not relying on rules).
    /// </summary>
    public bool HasExactTranscription(string word) => 
        _ipaDatabase.ContainsKey(word.ToLowerInvariant());
    
    // ═══════════════════════════════════════════════════════════════════════════
    // SPANISH - Highly regular orthography
    // ═══════════════════════════════════════════════════════════════════════════
    
    private static string TranscribeSpanish(string word)
    {
        var result = new System.Text.StringBuilder();
        int i = 0;
        
        while (i < word.Length)
        {
            char c = word[i];
            char next = i + 1 < word.Length ? word[i + 1] : '\0';
            char prev = i > 0 ? word[i - 1] : '\0';
            
            switch (c)
            {
                // Vowels
                case 'a': result.Append('a'); break;
                case 'e': result.Append('e'); break;
                case 'i': result.Append('i'); break;
                case 'o': result.Append('o'); break;
                case 'u':
                    // Silent after g/q before e/i
                    if ((prev == 'g' || prev == 'q') && (next == 'e' || next == 'i'))
                        break; // silent
                    result.Append('u');
                    break;
                case 'á': result.Append('a'); break;
                case 'é': result.Append('e'); break;
                case 'í': result.Append('i'); break;
                case 'ó': result.Append('o'); break;
                case 'ú': result.Append('u'); break;
                case 'ü': result.Append('u'); break; // diaeresis means pronounced
                
                // Consonants
                case 'b':
                case 'v':
                    // [b] at start or after nasal, [β] elsewhere
                    if (i == 0 || prev == 'm' || prev == 'n')
                        result.Append('b');
                    else
                        result.Append('β');
                    break;
                case 'c':
                    if (next == 'e' || next == 'i')
                        result.Append('θ'); // ceceo (Castilian)
                    else if (next == 'h')
                    {
                        result.Append("tʃ");
                        i++; // skip h
                    }
                    else
                        result.Append('k');
                    break;
                case 'd':
                    // [d] at start or after n/l, [ð] elsewhere
                    if (i == 0 || prev == 'n' || prev == 'l')
                        result.Append('d');
                    else
                        result.Append('ð');
                    break;
                case 'f': result.Append('f'); break;
                case 'g':
                    if (next == 'e' || next == 'i')
                        result.Append('x'); // like German ch
                    else if (next == 'u' && i + 2 < word.Length && (word[i + 2] == 'e' || word[i + 2] == 'i'))
                    {
                        result.Append('ɡ'); // gu before e/i
                    }
                    else if (i == 0 || prev == 'n')
                        result.Append('ɡ');
                    else
                        result.Append('ɣ');
                    break;
                case 'h': break; // silent
                case 'j': result.Append('x'); break;
                case 'k': result.Append('k'); break;
                case 'l':
                    if (next == 'l')
                    {
                        result.Append('ʎ'); // ll -> palatal lateral (or ʝ in some dialects)
                        i++;
                    }
                    else
                        result.Append('l');
                    break;
                case 'm': result.Append('m'); break;
                case 'n':
                    if (next == 'y' || (next == 'i' && i + 2 < word.Length && IsVowel(word[i + 2])))
                        result.Append('ɲ'); // before y or palatalized
                    else
                        result.Append('n');
                    break;
                case 'ñ': result.Append('ɲ'); break;
                case 'p': result.Append('p'); break;
                case 'q': result.Append('k'); break;
                case 'r':
                    if (i == 0 || (next == 'r'))
                        result.Append('r'); // trill at start or rr
                    else
                        result.Append('ɾ'); // tap
                    if (next == 'r') i++; // skip second r
                    break;
                case 's': result.Append('s'); break;
                case 't': result.Append('t'); break;
                case 'w': result.Append('w'); break;
                case 'x': result.Append("ks"); break;
                case 'y':
                    if (i == word.Length - 1 || !IsVowel(next))
                        result.Append('i'); // vowel y
                    else
                        result.Append('ʝ'); // consonant y
                    break;
                case 'z': result.Append('θ'); break; // Castilian
                
                default:
                    result.Append(c);
                    break;
            }
            i++;
        }
        
        return result.ToString();
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ═══════════════════════════════════════════════════════════════════════════
    
    private static bool IsVowel(char c)
    {
        return "aeiouàáâãäåæèéêëìíîïòóôõöùúûüýÿœ".Contains(char.ToLowerInvariant(c));
    }
    
    /// <summary>
    /// Loads IPA dictionary files from a directory.
    /// Supports the ipa-dict format: word[TAB]/ipa/
    /// </summary>
    public void LoadIpaDictDirectory(string directoryPath)
    {
        var dictionaries = IpaDataLoader.LoadIpaDictDirectory(directoryPath);
        foreach (var dict in dictionaries.Values)
        {
            AddIpaData(dict);
        }
    }
    
    /// <summary>
    /// Loads a single ipa-dict format file.
    /// </summary>
    public void LoadIpaDictFile(string filePath)
    {
        var data = IpaDataLoader.LoadIpaDictFile(filePath);
        AddIpaData(data);
    }
    
    /// <summary>
    /// Automatically loads IPA data from the bundled Data/ipa-dict directory if present.
    /// Looks relative to the assembly location.
    /// </summary>
    public void LoadBundledData()
    {
        // Try to find ipa-dict folder relative to assembly
        var assemblyDir = Path.GetDirectoryName(typeof(IpaTranscriber).Assembly.Location);
        if (assemblyDir == null) return;
        
        // Check several possible locations
        var possiblePaths = new[]
        {
            Path.Combine(assemblyDir, "Data", "ipa-dict"),
            Path.Combine(assemblyDir, "..", "Data", "ipa-dict"),
            Path.Combine(assemblyDir, "..", "..", "Data", "ipa-dict"),
            Path.Combine(assemblyDir, "..", "..", "..", "Data", "ipa-dict"),
        };
        
        foreach (var path in possiblePaths)
        {
            if (Directory.Exists(path))
            {
                LoadIpaDictDirectory(path);
                return;
            }
        }
    }
    
    private void LoadBuiltInData()
    {
        // First try to load bundled IPA dictionaries
        LoadBundledData();
        
        // Add commonly used words with known transcriptions
        // This provides accuracy for high-frequency words where rules might fail
        // (These override any loaded data to ensure correctness)
        
        // Core vocabulary with verified IPA
        AddIpaData(new Dictionary<string, string>
        {
            // Nature - verified IPA
            { "night", "naɪt" },
            { "noche", "notʃe" },
            { "notte", "nɔtte" },
            { "nuit", "nɥi" },
            { "nacht", "naxt" },
            { "noite", "nojte" },
            
            { "heart", "hɑːrt" },
            { "corazón", "koɾaθon" },
            { "cuore", "kwɔre" },
            { "cœur", "kœʁ" },
            { "herz", "hɛʁts" },
            { "coração", "kuɾɐsɐ̃w" },
            
            { "love", "lʌv" },
            { "amor", "amoɾ" },
            { "amore", "amore" },
            { "amour", "amuʁ" },
            { "liebe", "liːbə" },
            
            // UI words
            { "accept", "əksɛpt" },
            { "aceptar", "aθeptaɾ" },
            { "accettare", "attʃettaɾe" },
            { "accepter", "aksɛpte" },
            { "akzeptieren", "aktsɛptiːɾən" },
            { "aceitar", "asejtar" },
            
            { "cancel", "kænsəl" },
            { "cancelar", "kanθelaɾ" },
            { "annuler", "anyle" },
            
            { "save", "seɪv" },
            { "guardar", "ɡwaɾðaɾ" },
            { "salvare", "salvaɾe" },
            { "speichern", "ʃpaɪçɐn" },
            
            { "search", "sɜːrtʃ" },
            { "buscar", "buskaɾ" },
            { "chercher", "ʃɛʁʃe" },
            { "suchen", "zuːxən" },
            
            // Common words
            { "yes", "jɛs" },
            { "no", "noʊ" },
            { "hello", "həloʊ" },
            { "goodbye", "ɡʊdbaɪ" },
            { "thank", "θæŋk" },
            { "thanks", "θæŋks" },
            { "please", "pliːz" },
            
            // Pronouns
            { "i", "aɪ" },
            { "you", "juː" },
            { "we", "wiː" },
            { "they", "ðeɪ" },
            
            // Frequent verbs
            { "want", "wɒnt" },
            { "have", "hæv" },
            { "be", "biː" },
            { "go", "ɡoʊ" },
            { "see", "siː" },
        });
    }
}
