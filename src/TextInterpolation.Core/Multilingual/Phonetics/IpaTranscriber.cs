namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Converts words to IPA (International Phonetic Alphabet) transcriptions.
/// Uses a combination of:
/// 1. Lookup in known IPA database
/// 2. Language-specific grapheme-to-phoneme rules
/// 
/// <para>
/// Romance languages (Spanish, Italian, Portuguese) have fairly regular
/// spelling-to-sound correspondences, making rule-based transcription viable.
/// French and English are more irregular and benefit from dictionary lookup.
/// </para>
/// </summary>
public class IpaTranscriber
{
    private readonly Dictionary<string, string> _ipaDatabase;
    private readonly Dictionary<string, Func<string, string>> _languageRules;
    
    public IpaTranscriber()
    {
        _ipaDatabase = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        _languageRules = new Dictionary<string, Func<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "es", TranscribeSpanish },
            { "pt", TranscribePortuguese },
            { "it", TranscribeItalian },
            { "fr", TranscribeFrench },
            { "de", TranscribeGerman },
            { "en", TranscribeEnglish },
        };
        
        // Load built-in IPA data
        LoadBuiltInData();
    }
    
    /// <summary>
    /// Gets IPA transcription for a word.
    /// First checks database, then falls back to language-specific rules.
    /// </summary>
    public string Transcribe(string word, string? languageHint = null)
    {
        if (string.IsNullOrEmpty(word))
            return "";
        
        word = word.ToLowerInvariant().Trim();
        
        // Try database lookup first
        if (_ipaDatabase.TryGetValue(word, out var ipa))
            return ipa;
        
        // Try language-specific rules
        if (languageHint != null && _languageRules.TryGetValue(languageHint, out var transcriber))
        {
            return transcriber(word);
        }
        
        // Try to detect language from CognateClusters
        var detectedLang = CognateClusters.GetLanguage(word);
        if (detectedLang != null && _languageRules.TryGetValue(detectedLang, out transcriber))
        {
            return transcriber(word);
        }
        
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
    // ITALIAN - Very regular orthography
    // ═══════════════════════════════════════════════════════════════════════════
    
    private static string TranscribeItalian(string word)
    {
        var result = new System.Text.StringBuilder();
        int i = 0;
        
        while (i < word.Length)
        {
            char c = word[i];
            char next = i + 1 < word.Length ? word[i + 1] : '\0';
            char next2 = i + 2 < word.Length ? word[i + 2] : '\0';
            
            switch (c)
            {
                // Vowels
                case 'a': result.Append('a'); break;
                case 'e': result.Append('e'); break; // could be [e] or [ɛ]
                case 'i':
                    // i after c/g before a/o/u is silent (marks palatalization)
                    if ((i > 0 && (word[i-1] == 'c' || word[i-1] == 'g')) && 
                        (next == 'a' || next == 'o' || next == 'u'))
                        break; // silent
                    result.Append('i');
                    break;
                case 'o': result.Append('o'); break; // could be [o] or [ɔ]
                case 'u': result.Append('u'); break;
                case 'à': result.Append('a'); break;
                case 'è': result.Append('ɛ'); break;
                case 'é': result.Append('e'); break;
                case 'ì': result.Append('i'); break;
                case 'ò': result.Append('ɔ'); break;
                case 'ó': result.Append('o'); break;
                case 'ù': result.Append('u'); break;
                
                // Consonants
                case 'b': result.Append('b'); break;
                case 'c':
                    if (next == 'e' || next == 'i')
                        result.Append("tʃ");
                    else if (next == 'h')
                    {
                        result.Append('k');
                        i++; // skip h
                    }
                    else if (next == 'c')
                    {
                        result.Append("kk");
                        i++; // skip second c
                    }
                    else
                        result.Append('k');
                    break;
                case 'd': result.Append('d'); break;
                case 'f': result.Append('f'); break;
                case 'g':
                    if (next == 'e' || next == 'i')
                        result.Append("dʒ");
                    else if (next == 'h')
                    {
                        result.Append('ɡ');
                        i++; // skip h
                    }
                    else if (next == 'l' && next2 == 'i')
                    {
                        result.Append('ʎ');
                        i += 2; // skip li
                    }
                    else if (next == 'n')
                    {
                        result.Append('ɲ');
                        i++; // skip n
                    }
                    else
                        result.Append('ɡ');
                    break;
                case 'h': break; // silent
                case 'l': result.Append('l'); break;
                case 'm': result.Append('m'); break;
                case 'n': result.Append('n'); break;
                case 'p': result.Append('p'); break;
                case 'q': result.Append('k'); break;
                case 'r': result.Append('r'); break; // trill
                case 's':
                    // voiced between vowels
                    if (i > 0 && IsVowel(word[i-1]) && IsVowel(next))
                        result.Append('z');
                    else if (next == 'c' && (next2 == 'e' || next2 == 'i'))
                    {
                        result.Append('ʃ');
                        i++; // skip c
                    }
                    else
                        result.Append('s');
                    break;
                case 't': result.Append('t'); break;
                case 'v': result.Append('v'); break;
                case 'z':
                    result.Append("ts"); // or dz, varies
                    break;
                
                default:
                    result.Append(c);
                    break;
            }
            i++;
        }
        
        return result.ToString();
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // PORTUGUESE - Moderately regular
    // ═══════════════════════════════════════════════════════════════════════════
    
    private static string TranscribePortuguese(string word)
    {
        var result = new System.Text.StringBuilder();
        int i = 0;
        
        while (i < word.Length)
        {
            char c = word[i];
            char next = i + 1 < word.Length ? word[i + 1] : '\0';
            
            switch (c)
            {
                // Vowels
                case 'a': result.Append('a'); break;
                case 'e': 
                    if (i == word.Length - 1)
                        result.Append('ɨ'); // final e is reduced
                    else
                        result.Append('e');
                    break;
                case 'i': result.Append('i'); break;
                case 'o':
                    if (i == word.Length - 1)
                        result.Append('u'); // final o -> u
                    else
                        result.Append('o');
                    break;
                case 'u': result.Append('u'); break;
                case 'á': result.Append('a'); break;
                case 'â': result.Append('ɐ'); break;
                case 'ã': result.Append("ɐ̃"); break;
                case 'à': result.Append('a'); break;
                case 'é': result.Append('ɛ'); break;
                case 'ê': result.Append('e'); break;
                case 'í': result.Append('i'); break;
                case 'ó': result.Append('ɔ'); break;
                case 'ô': result.Append('o'); break;
                case 'õ': result.Append('õ'); break;
                case 'ú': result.Append('u'); break;
                case 'ü': result.Append('u'); break;
                
                // Consonants
                case 'b': result.Append('b'); break;
                case 'c':
                    if (next == 'e' || next == 'i')
                        result.Append('s');
                    else if (next == 'h')
                    {
                        result.Append('ʃ');
                        i++;
                    }
                    else
                        result.Append('k');
                    break;
                case 'ç': result.Append('s'); break;
                case 'd':
                    if (next == 'i' || (i == word.Length - 2 && next == 'e'))
                        result.Append("dʒ"); // di/de palatalization (Brazilian)
                    else
                        result.Append('d');
                    break;
                case 'f': result.Append('f'); break;
                case 'g':
                    if (next == 'e' || next == 'i')
                        result.Append('ʒ');
                    else
                        result.Append('ɡ');
                    break;
                case 'h': break; // silent
                case 'j': result.Append('ʒ'); break;
                case 'l':
                    if (next == 'h')
                    {
                        result.Append('ʎ');
                        i++;
                    }
                    else if (i == word.Length - 1 || !IsVowel(next))
                        result.Append('w'); // coda l -> w
                    else
                        result.Append('l');
                    break;
                case 'm': result.Append('m'); break;
                case 'n':
                    if (next == 'h')
                    {
                        result.Append('ɲ');
                        i++;
                    }
                    else
                        result.Append('n');
                    break;
                case 'p': result.Append('p'); break;
                case 'q': result.Append('k'); break;
                case 'r':
                    if (i == 0 || (i > 0 && word[i-1] == 'n'))
                        result.Append('ʁ'); // uvular at start
                    else if (next == 'r')
                    {
                        result.Append('ʁ');
                        i++;
                    }
                    else
                        result.Append('ɾ'); // tap
                    break;
                case 's':
                    if (i == word.Length - 1)
                        result.Append('ʃ'); // final s -> sh (European)
                    else if (i > 0 && IsVowel(word[i-1]) && IsVowel(next))
                        result.Append('z'); // intervocalic
                    else
                        result.Append('s');
                    break;
                case 't':
                    if (next == 'i' || (i == word.Length - 2 && next == 'e'))
                        result.Append("tʃ"); // ti/te palatalization (Brazilian)
                    else
                        result.Append('t');
                    break;
                case 'v': result.Append('v'); break;
                case 'x': result.Append('ʃ'); break; // usually
                case 'z':
                    if (i == word.Length - 1)
                        result.Append('ʃ');
                    else
                        result.Append('z');
                    break;
                
                default:
                    result.Append(c);
                    break;
            }
            i++;
        }
        
        return result.ToString();
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // FRENCH - Complex orthography, rules are approximations
    // ═══════════════════════════════════════════════════════════════════════════
    
    private static string TranscribeFrench(string word)
    {
        var result = new System.Text.StringBuilder();
        int i = 0;
        
        while (i < word.Length)
        {
            char c = word[i];
            char next = i + 1 < word.Length ? word[i + 1] : '\0';
            char next2 = i + 2 < word.Length ? word[i + 2] : '\0';
            
            switch (c)
            {
                // Vowels and combinations
                case 'a':
                    if (next == 'i')
                    {
                        result.Append('ɛ');
                        i++;
                    }
                    else if (next == 'u')
                    {
                        result.Append('o');
                        i++;
                    }
                    else
                        result.Append('a');
                    break;
                case 'e':
                    if (next == 'a' && next2 == 'u')
                    {
                        result.Append('o');
                        i += 2;
                    }
                    else if (next == 'u')
                    {
                        result.Append('ø');
                        i++;
                    }
                    else if (i == word.Length - 1)
                        break; // silent final e
                    else
                        result.Append('ə');
                    break;
                case 'i': result.Append('i'); break;
                case 'o':
                    if (next == 'i')
                    {
                        result.Append("wa");
                        i++;
                    }
                    else if (next == 'u')
                    {
                        result.Append('u');
                        i++;
                    }
                    else
                        result.Append('o');
                    break;
                case 'u': result.Append('y'); break;
                case 'y': result.Append('i'); break;
                case 'à': result.Append('a'); break;
                case 'â': result.Append('ɑ'); break;
                case 'é': result.Append('e'); break;
                case 'è': case 'ê': result.Append('ɛ'); break;
                case 'ë': result.Append('ɛ'); break;
                case 'î': case 'ï': result.Append('i'); break;
                case 'ô': result.Append('o'); break;
                case 'ù': case 'û': result.Append('y'); break;
                case 'ü': result.Append('y'); break;
                case 'œ': result.Append('œ'); break;
                case 'æ': result.Append('e'); break;
                
                // Nasal vowels
                case 'n':
                    if (i > 0 && IsVowel(word[i - 1]) && (i == word.Length - 1 || !IsVowel(next)))
                    {
                        // nasalize previous vowel
                        if (result.Length > 0)
                        {
                            char lastVowel = result[result.Length - 1];
                            result.Remove(result.Length - 1, 1);
                            result.Append(GetNasalVowel(lastVowel));
                        }
                    }
                    else
                        result.Append('n');
                    break;
                case 'm':
                    if (i > 0 && IsVowel(word[i - 1]) && (i == word.Length - 1 || !IsVowel(next)))
                    {
                        if (result.Length > 0)
                        {
                            char lastVowel = result[result.Length - 1];
                            result.Remove(result.Length - 1, 1);
                            result.Append(GetNasalVowel(lastVowel));
                        }
                    }
                    else
                        result.Append('m');
                    break;
                
                // Consonants
                case 'b': result.Append('b'); break;
                case 'c':
                    if (next == 'e' || next == 'i' || next == 'y')
                        result.Append('s');
                    else if (next == 'h')
                    {
                        result.Append('ʃ');
                        i++;
                    }
                    else
                        result.Append('k');
                    break;
                case 'ç': result.Append('s'); break;
                case 'd':
                    if (i == word.Length - 1)
                        break; // silent final d
                    result.Append('d');
                    break;
                case 'f': result.Append('f'); break;
                case 'g':
                    if (next == 'e' || next == 'i' || next == 'y')
                        result.Append('ʒ');
                    else if (next == 'n')
                    {
                        result.Append('ɲ');
                        i++;
                    }
                    else
                        result.Append('ɡ');
                    break;
                case 'h': break; // silent (usually)
                case 'j': result.Append('ʒ'); break;
                case 'k': result.Append('k'); break;
                case 'l':
                    if (i > 0 && word[i - 1] == 'i' && next == 'l')
                    {
                        result.Append('j'); // ill -> j
                        i++;
                    }
                    else
                        result.Append('l');
                    break;
                case 'p':
                    if (next == 'h')
                    {
                        result.Append('f');
                        i++;
                    }
                    else
                        result.Append('p');
                    break;
                case 'q': result.Append('k'); break;
                case 'r': result.Append('ʁ'); break;
                case 's':
                    if (i == word.Length - 1)
                        break; // silent final s
                    if (i > 0 && IsVowel(word[i - 1]) && IsVowel(next))
                        result.Append('z');
                    else
                        result.Append('s');
                    break;
                case 't':
                    if (i == word.Length - 1)
                        break; // silent final t
                    if (next == 'i' && IsVowel(next2))
                        result.Append('s'); // -tion
                    else if (next == 'h')
                    {
                        result.Append('t');
                        i++; // th -> t in French
                    }
                    else
                        result.Append('t');
                    break;
                case 'v': result.Append('v'); break;
                case 'w': result.Append('w'); break;
                case 'x':
                    if (i == word.Length - 1)
                        break; // silent final x
                    result.Append("ks");
                    break;
                case 'z':
                    if (i == word.Length - 1)
                        break; // silent final z
                    result.Append('z');
                    break;
                
                default:
                    result.Append(c);
                    break;
            }
            i++;
        }
        
        return result.ToString();
    }
    
    private static string GetNasalVowel(char vowel) => vowel switch
    {
        'a' or 'ɑ' => "ɑ̃",
        'e' or 'ə' or 'ɛ' => "ɛ̃",
        'o' or 'ɔ' => "ɔ̃",
        'ø' or 'œ' => "œ̃",
        _ => vowel.ToString()
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // GERMAN - Fairly regular orthography
    // ═══════════════════════════════════════════════════════════════════════════
    
    private static string TranscribeGerman(string word)
    {
        var result = new System.Text.StringBuilder();
        int i = 0;
        
        while (i < word.Length)
        {
            char c = word[i];
            char next = i + 1 < word.Length ? word[i + 1] : '\0';
            char next2 = i + 2 < word.Length ? word[i + 2] : '\0';
            
            switch (c)
            {
                // Vowels
                case 'a': result.Append('a'); break;
                case 'e':
                    if (i == word.Length - 1 || (i == word.Length - 2 && next == 'n'))
                        result.Append('ə'); // schwa in final syllables
                    else
                        result.Append('e');
                    break;
                case 'i':
                    if (next == 'e')
                    {
                        result.Append("iː");
                        i++;
                    }
                    else
                        result.Append('ɪ');
                    break;
                case 'o': result.Append('o'); break;
                case 'u': result.Append('u'); break;
                case 'ä': result.Append('ɛ'); break;
                case 'ö': result.Append('ø'); break;
                case 'ü': result.Append('y'); break;
                case 'y': result.Append('y'); break;
                
                // Diphthongs
                case 'E':
                    if (next == 'I' || next == 'i')
                    {
                        result.Append("aɪ");
                        i++;
                    }
                    break;
                case 'A':
                    if (next == 'U' || next == 'u')
                    {
                        result.Append("aʊ");
                        i++;
                    }
                    break;
                
                // Consonants
                case 'b':
                    if (i == word.Length - 1 || !IsVowel(next))
                        result.Append('p'); // final devoicing
                    else
                        result.Append('b');
                    break;
                case 'c':
                    if (next == 'h')
                    {
                        // ch: [ç] after front vowels, [x] after back vowels
                        if (i > 0 && "ieäöü".Contains(word[i - 1]))
                            result.Append('ç');
                        else
                            result.Append('x');
                        i++;
                    }
                    else if (next == 'k')
                    {
                        result.Append('k');
                        i++;
                    }
                    else
                        result.Append('k');
                    break;
                case 'd':
                    if (i == word.Length - 1 || !IsVowel(next))
                        result.Append('t'); // final devoicing
                    else
                        result.Append('d');
                    break;
                case 'f': result.Append('f'); break;
                case 'g':
                    if (i == word.Length - 1 || !IsVowel(next))
                        result.Append('k'); // final devoicing
                    else
                        result.Append('ɡ');
                    break;
                case 'h':
                    if (i == 0 || !IsVowel(word[i - 1]))
                        result.Append('h');
                    // else silent (lengthening vowel)
                    break;
                case 'j': result.Append('j'); break;
                case 'k': result.Append('k'); break;
                case 'l': result.Append('l'); break;
                case 'm': result.Append('m'); break;
                case 'n':
                    if (next == 'g')
                    {
                        result.Append('ŋ');
                        i++;
                    }
                    else
                        result.Append('n');
                    break;
                case 'p':
                    if (next == 'f')
                    {
                        result.Append("pf");
                        i++;
                    }
                    else
                        result.Append('p');
                    break;
                case 'q': result.Append("kv"); break;
                case 'r': result.Append('ʁ'); break;
                case 's':
                    if (next == 'c' && next2 == 'h')
                    {
                        result.Append('ʃ');
                        i += 2;
                    }
                    else if (next == 't' || next == 'p')
                    {
                        result.Append('ʃ');
                    }
                    else if (i == 0 && IsVowel(next))
                        result.Append('z');
                    else
                        result.Append('s');
                    break;
                case 'ß': result.Append('s'); break;
                case 't':
                    if (next == 's' && next2 == 'c')
                    {
                        result.Append("tʃ");
                        i += 2;
                    }
                    else
                        result.Append('t');
                    break;
                case 'v': result.Append('f'); break; // usually
                case 'w': result.Append('v'); break;
                case 'x': result.Append("ks"); break;
                case 'z': result.Append("ts"); break;
                
                default:
                    result.Append(c);
                    break;
            }
            i++;
        }
        
        return result.ToString();
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // ENGLISH - Highly irregular, rules are rough approximations
    // ═══════════════════════════════════════════════════════════════════════════
    
    private static string TranscribeEnglish(string word)
    {
        // English is too irregular for good rule-based transcription
        // This is a very rough approximation
        var result = new System.Text.StringBuilder();
        int i = 0;
        
        while (i < word.Length)
        {
            char c = word[i];
            char next = i + 1 < word.Length ? word[i + 1] : '\0';
            char next2 = i + 2 < word.Length ? word[i + 2] : '\0';
            
            switch (c)
            {
                // Vowels (very rough)
                case 'a':
                    if (next == 'i' || next == 'y')
                    {
                        result.Append("eɪ");
                        i++;
                    }
                    else
                        result.Append('æ');
                    break;
                case 'e':
                    if (next == 'e')
                    {
                        result.Append("iː");
                        i++;
                    }
                    else if (next == 'a')
                    {
                        result.Append("iː");
                        i++;
                    }
                    else if (i == word.Length - 1)
                        break; // often silent
                    else
                        result.Append('ɛ');
                    break;
                case 'i':
                    if (next == 'g' && next2 == 'h')
                    {
                        result.Append("aɪ");
                        i += 2;
                    }
                    else
                        result.Append('ɪ');
                    break;
                case 'o':
                    if (next == 'o')
                    {
                        result.Append("uː");
                        i++;
                    }
                    else if (next == 'u')
                    {
                        result.Append("aʊ");
                        i++;
                    }
                    else
                        result.Append('ɒ');
                    break;
                case 'u': result.Append('ʌ'); break;
                case 'y':
                    if (!IsVowel(next) || i == word.Length - 1)
                        result.Append('i');
                    else
                        result.Append('j');
                    break;
                
                // Consonants
                case 'b': result.Append('b'); break;
                case 'c':
                    if (next == 'e' || next == 'i' || next == 'y')
                        result.Append('s');
                    else if (next == 'h')
                    {
                        result.Append("tʃ");
                        i++;
                    }
                    else if (next == 'k')
                    {
                        result.Append('k');
                        i++;
                    }
                    else
                        result.Append('k');
                    break;
                case 'd': result.Append('d'); break;
                case 'f': result.Append('f'); break;
                case 'g':
                    if (next == 'h')
                    {
                        // gh is complex: often silent, sometimes f
                        i++;
                    }
                    else if ((next == 'e' || next == 'i' || next == 'y') && !(next2 == 't'))
                        result.Append("dʒ");
                    else
                        result.Append('ɡ');
                    break;
                case 'h': result.Append('h'); break;
                case 'j': result.Append("dʒ"); break;
                case 'k':
                    if (i == 0 && next == 'n')
                        break; // silent k in kn-
                    result.Append('k');
                    break;
                case 'l': result.Append('l'); break;
                case 'm': result.Append('m'); break;
                case 'n':
                    if (next == 'g')
                    {
                        result.Append('ŋ');
                        i++;
                    }
                    else
                        result.Append('n');
                    break;
                case 'p':
                    if (next == 'h')
                    {
                        result.Append('f');
                        i++;
                    }
                    else
                        result.Append('p');
                    break;
                case 'q': result.Append('k'); break;
                case 'r': result.Append('ɹ'); break;
                case 's':
                    if (next == 'h')
                    {
                        result.Append('ʃ');
                        i++;
                    }
                    else
                        result.Append('s');
                    break;
                case 't':
                    if (next == 'h')
                    {
                        result.Append('θ'); // or ð
                        i++;
                    }
                    else if (next == 'i' && next2 == 'o')
                    {
                        result.Append('ʃ');
                    }
                    else
                        result.Append('t');
                    break;
                case 'v': result.Append('v'); break;
                case 'w': result.Append('w'); break;
                case 'x': result.Append("ks"); break;
                case 'z': result.Append('z'); break;
                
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
