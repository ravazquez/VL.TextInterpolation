namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Calculates phonetic distance between IPA transcriptions using phonological features.
/// 
/// <para>
/// This uses a proper linguistic model where:
/// - Consonants are compared by place and manner of articulation
/// - Vowels are compared by height, backness, and rounding  
/// - Substitution costs reflect articulatory similarity
/// </para>
/// 
/// <para>
/// The algorithm uses a modified Levenshtein distance where substitution
/// costs are variable based on phonetic similarity rather than being binary.
/// </para>
/// </summary>
internal class PhoneticDistance
{
    // ═══════════════════════════════════════════════════════════════════════════
    // CONSONANT FEATURES
    // ═══════════════════════════════════════════════════════════════════════════
    
    // Place of articulation (where in the mouth)
    private enum Place { Bilabial, Labiodental, Dental, Alveolar, Postalveolar, Retroflex, Palatal, Velar, Uvular, Pharyngeal, Glottal }
    
    // Manner of articulation (how air flows)
    private enum Manner { Plosive, Nasal, Trill, TapFlap, Fricative, LateralFricative, Approximant, LateralApproximant, Affricate }
    
    // Voicing
    private enum Voice { Voiceless, Voiced }
    
    private record ConsonantFeatures(Place Place, Manner Manner, Voice Voice);
    
    private static readonly Dictionary<char, ConsonantFeatures> Consonants = new()
    {
        // Plosives
        { 'p', new(Place.Bilabial, Manner.Plosive, Voice.Voiceless) },
        { 'b', new(Place.Bilabial, Manner.Plosive, Voice.Voiced) },
        { 't', new(Place.Alveolar, Manner.Plosive, Voice.Voiceless) },
        { 'd', new(Place.Alveolar, Manner.Plosive, Voice.Voiced) },
        { 'ʈ', new(Place.Retroflex, Manner.Plosive, Voice.Voiceless) },
        { 'ɖ', new(Place.Retroflex, Manner.Plosive, Voice.Voiced) },
        { 'c', new(Place.Palatal, Manner.Plosive, Voice.Voiceless) },
        { 'ɟ', new(Place.Palatal, Manner.Plosive, Voice.Voiced) },
        { 'k', new(Place.Velar, Manner.Plosive, Voice.Voiceless) },
        { 'ɡ', new(Place.Velar, Manner.Plosive, Voice.Voiced) },
        { 'g', new(Place.Velar, Manner.Plosive, Voice.Voiced) }, // ASCII fallback
        { 'q', new(Place.Uvular, Manner.Plosive, Voice.Voiceless) },
        { 'ɢ', new(Place.Uvular, Manner.Plosive, Voice.Voiced) },
        { 'ʔ', new(Place.Glottal, Manner.Plosive, Voice.Voiceless) },
        
        // Nasals
        { 'm', new(Place.Bilabial, Manner.Nasal, Voice.Voiced) },
        { 'ɱ', new(Place.Labiodental, Manner.Nasal, Voice.Voiced) },
        { 'n', new(Place.Alveolar, Manner.Nasal, Voice.Voiced) },
        { 'ɳ', new(Place.Retroflex, Manner.Nasal, Voice.Voiced) },
        { 'ɲ', new(Place.Palatal, Manner.Nasal, Voice.Voiced) },
        { 'ŋ', new(Place.Velar, Manner.Nasal, Voice.Voiced) },
        { 'ɴ', new(Place.Uvular, Manner.Nasal, Voice.Voiced) },
        
        // Trills
        { 'ʙ', new(Place.Bilabial, Manner.Trill, Voice.Voiced) },
        { 'r', new(Place.Alveolar, Manner.Trill, Voice.Voiced) },
        { 'ʀ', new(Place.Uvular, Manner.Trill, Voice.Voiced) },
        
        // Taps/Flaps
        { 'ⱱ', new(Place.Labiodental, Manner.TapFlap, Voice.Voiced) },
        { 'ɾ', new(Place.Alveolar, Manner.TapFlap, Voice.Voiced) },
        { 'ɽ', new(Place.Retroflex, Manner.TapFlap, Voice.Voiced) },
        
        // Fricatives
        { 'ɸ', new(Place.Bilabial, Manner.Fricative, Voice.Voiceless) },
        { 'β', new(Place.Bilabial, Manner.Fricative, Voice.Voiced) },
        { 'f', new(Place.Labiodental, Manner.Fricative, Voice.Voiceless) },
        { 'v', new(Place.Labiodental, Manner.Fricative, Voice.Voiced) },
        { 'θ', new(Place.Dental, Manner.Fricative, Voice.Voiceless) },
        { 'ð', new(Place.Dental, Manner.Fricative, Voice.Voiced) },
        { 's', new(Place.Alveolar, Manner.Fricative, Voice.Voiceless) },
        { 'z', new(Place.Alveolar, Manner.Fricative, Voice.Voiced) },
        { 'ʃ', new(Place.Postalveolar, Manner.Fricative, Voice.Voiceless) },
        { 'ʒ', new(Place.Postalveolar, Manner.Fricative, Voice.Voiced) },
        { 'ɕ', new(Place.Postalveolar, Manner.Fricative, Voice.Voiceless) }, // alveolo-palatal (ru щ)
        { 'ʑ', new(Place.Postalveolar, Manner.Fricative, Voice.Voiced) },    // alveolo-palatal
        { 'ʂ', new(Place.Retroflex, Manner.Fricative, Voice.Voiceless) },
        { 'ʐ', new(Place.Retroflex, Manner.Fricative, Voice.Voiced) },
        { 'ç', new(Place.Palatal, Manner.Fricative, Voice.Voiceless) },
        { 'ʝ', new(Place.Palatal, Manner.Fricative, Voice.Voiced) },
        { 'x', new(Place.Velar, Manner.Fricative, Voice.Voiceless) },
        { 'ɣ', new(Place.Velar, Manner.Fricative, Voice.Voiced) },
        { 'χ', new(Place.Uvular, Manner.Fricative, Voice.Voiceless) },
        { 'ʁ', new(Place.Uvular, Manner.Fricative, Voice.Voiced) },
        { 'ħ', new(Place.Pharyngeal, Manner.Fricative, Voice.Voiceless) },
        { 'ʕ', new(Place.Pharyngeal, Manner.Fricative, Voice.Voiced) },
        { 'h', new(Place.Glottal, Manner.Fricative, Voice.Voiceless) },
        { 'ɦ', new(Place.Glottal, Manner.Fricative, Voice.Voiced) },
        
        // Lateral Fricatives
        { 'ɬ', new(Place.Alveolar, Manner.LateralFricative, Voice.Voiceless) },
        { 'ɮ', new(Place.Alveolar, Manner.LateralFricative, Voice.Voiced) },
        
        // Approximants
        { 'ʋ', new(Place.Labiodental, Manner.Approximant, Voice.Voiced) },
        { 'ɹ', new(Place.Alveolar, Manner.Approximant, Voice.Voiced) },
        { 'ɻ', new(Place.Retroflex, Manner.Approximant, Voice.Voiced) },
        { 'j', new(Place.Palatal, Manner.Approximant, Voice.Voiced) },
        { 'ɰ', new(Place.Velar, Manner.Approximant, Voice.Voiced) },
        { 'w', new(Place.Velar, Manner.Approximant, Voice.Voiced) }, // labial-velar
        
        // Lateral Approximants
        { 'l', new(Place.Alveolar, Manner.LateralApproximant, Voice.Voiced) },
        { 'ɫ', new(Place.Alveolar, Manner.LateralApproximant, Voice.Voiced) }, // velarized l (ru л)
        { 'ɭ', new(Place.Retroflex, Manner.LateralApproximant, Voice.Voiced) },
        { 'ʎ', new(Place.Palatal, Manner.LateralApproximant, Voice.Voiced) },
        { 'ʟ', new(Place.Velar, Manner.LateralApproximant, Voice.Voiced) },
    };
    
    // Affricates are stored as digraphs - we handle them specially
    private static readonly Dictionary<string, ConsonantFeatures> AffricateStrings = new()
    {
        { "tʃ", new(Place.Postalveolar, Manner.Affricate, Voice.Voiceless) },
        { "dʒ", new(Place.Postalveolar, Manner.Affricate, Voice.Voiced) },
        { "ts", new(Place.Alveolar, Manner.Affricate, Voice.Voiceless) },
        { "dz", new(Place.Alveolar, Manner.Affricate, Voice.Voiced) },
        { "pf", new(Place.Labiodental, Manner.Affricate, Voice.Voiceless) },
        { "tɕ", new(Place.Postalveolar, Manner.Affricate, Voice.Voiceless) },
        { "dʑ", new(Place.Postalveolar, Manner.Affricate, Voice.Voiced) },
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // VOWEL FEATURES
    // ═══════════════════════════════════════════════════════════════════════════
    
    // Using a continuous vowel space model
    // Height: 0 = close, 1 = near-close, 2 = close-mid, 3 = mid, 4 = open-mid, 5 = near-open, 6 = open
    // Backness: 0 = front, 1 = near-front, 2 = central, 3 = near-back, 4 = back
    // Rounded: bool
    
    private record VowelFeatures(float Height, float Backness, bool Rounded, bool Nasal = false);
    
    // Use string keys to handle combining diacritics (nasal vowels)
    private static readonly Dictionary<string, VowelFeatures> Vowels = new()
    {
        // Close vowels
        { "i", new(0, 0, false) },
        { "y", new(0, 0, true) },
        { "ɨ", new(0, 2, false) },
        { "ʉ", new(0, 2, true) },
        { "ɯ", new(0, 4, false) },
        { "u", new(0, 4, true) },
        
        // Near-close
        { "ɪ", new(1, 0.5f, false) },
        { "ʏ", new(1, 0.5f, true) },
        { "ʊ", new(1, 3.5f, true) },
        
        // Close-mid
        { "e", new(2, 0, false) },
        { "ø", new(2, 0, true) },
        { "ɘ", new(2, 2, false) },
        { "ɵ", new(2, 2, true) },
        { "ɤ", new(2, 4, false) },
        { "o", new(2, 4, true) },
        
        // Mid
        { "ə", new(3, 2, false) },
        { "ɐ", new(5, 2, false) }, // near-open central
        
        // Open-mid  
        { "ɛ", new(4, 0, false) },
        { "œ", new(4, 0, true) },
        { "ɜ", new(4, 2, false) },
        { "ɞ", new(4, 2, true) },
        { "ʌ", new(4, 4, false) },
        { "ɔ", new(4, 4, true) },
        
        // Near-open
        { "æ", new(5, 0, false) },
        
        // Open
        { "a", new(6, 0, false) },
        { "ɶ", new(6, 0, true) },
        { "ä", new(6, 2, false) }, // used for central a
        { "ɑ", new(6, 4, false) },
        { "ɒ", new(6, 4, true) },
        
        // Nasal vowels (French) - base + combining tilde
        { "ɑ̃", new(6, 4, false, true) },
        { "ɛ̃", new(4, 0, false, true) },
        { "ɔ̃", new(4, 4, true, true) },
        { "œ̃", new(4, 0, true, true) },
        { "õ", new(2, 4, true, true) },
    };
    
    // Simple vowel lookup by first char (for fast detection)
    private static readonly HashSet<char> VowelChars = new()
    {
        'i', 'y', 'ɨ', 'ʉ', 'ɯ', 'u', 'ɪ', 'ʏ', 'ʊ', 'e', 'ø', 'ɘ', 'ɵ', 'ɤ', 'o',
        'ə', 'ɐ', 'ɛ', 'œ', 'ɜ', 'ɞ', 'ʌ', 'ɔ', 'æ', 'a', 'ɶ', 'ä', 'ɑ', 'ɒ'
    };
    
    // ═══════════════════════════════════════════════════════════════════════════
    // DISTANCE CALCULATION
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Calculate phonetic distance between two IPA strings.
    /// Uses a modified Levenshtein distance with phonologically-informed substitution costs.
    /// </summary>
    /// <param name="ipa1">First IPA transcription</param>
    /// <param name="ipa2">Second IPA transcription</param>
    /// <returns>Normalized distance from 0 (identical) to 1 (maximally different)</returns>
    public static float Calculate(string ipa1, string ipa2)
    {
        if (string.IsNullOrEmpty(ipa1) && string.IsNullOrEmpty(ipa2))
            return 0;
        if (string.IsNullOrEmpty(ipa1) || string.IsNullOrEmpty(ipa2))
            return 1;
        
        // Tokenize IPA strings into phonemes (handling digraphs like tʃ, dʒ)
        var phones1 = Tokenize(ipa1);
        var phones2 = Tokenize(ipa2);
        
        if (phones1.Count == 0 && phones2.Count == 0)
            return 0;
        if (phones1.Count == 0 || phones2.Count == 0)
            return 1;
        
        // Dynamic programming for edit distance with variable substitution costs
        int m = phones1.Count;
        int n = phones2.Count;
        var dp = new float[m + 1, n + 1];
        
        // Initialize
        for (int i = 0; i <= m; i++)
            dp[i, 0] = i * InsertionCost;
        for (int j = 0; j <= n; j++)
            dp[0, j] = j * InsertionCost;
        
        // Fill matrix
        for (int i = 1; i <= m; i++)
        {
            for (int j = 1; j <= n; j++)
            {
                float subCost = SubstitutionCost(phones1[i - 1], phones2[j - 1]);
                
                dp[i, j] = Math.Min(
                    dp[i - 1, j] + DeletionCost,
                    Math.Min(
                        dp[i, j - 1] + InsertionCost,
                        dp[i - 1, j - 1] + subCost
                    )
                );
            }
        }
        
        // Normalize by max possible distance
        float maxLen = Math.Max(m, n);
        return dp[m, n] / (maxLen * InsertionCost);
    }
    
    private const float InsertionCost = 1.0f;
    private const float DeletionCost = 1.0f;
    
    /// <summary>
    /// Tokenize IPA string into individual phonemes, handling digraphs.
    /// </summary>
    private static List<string> Tokenize(string ipa)
    {
        var result = new List<string>();
        int i = 0;
        
        while (i < ipa.Length)
        {
            // Try digraphs first
            if (i + 1 < ipa.Length)
            {
                string digraph = ipa.Substring(i, 2);
                if (AffricateStrings.ContainsKey(digraph))
                {
                    result.Add(digraph);
                    i += 2;
                    continue;
                }
            }
            
            // Handle combining diacritics (e.g., nasalization, length marks)
            char c = ipa[i];
            string phone = c.ToString();
            
            // Check for following diacritics
            while (i + 1 < ipa.Length && IsDiacritic(ipa[i + 1]))
            {
                i++;
                phone += ipa[i];
            }
            
            // Skip whitespace and stress marks
            if (!char.IsWhiteSpace(c) && c != 'ˈ' && c != 'ˌ' && c != '.')
            {
                result.Add(phone);
            }
            
            i++;
        }
        
        return result;
    }
    
    private static bool IsDiacritic(char c)
    {
        // Common IPA diacritics
        return c == 'ː' || c == 'ˑ' || c == '̃' || c == '̩' || c == '̯' || 
               c == '̥' || c == '̬' || c == '̤' || c == '̰' ||
               (c >= '\u0300' && c <= '\u036F') || // Unicode combining diacritical marks
               // Spacing modifier letters attach to the preceding phone: \u02B2 palatalization
               // (every soft consonant in Russian), \u02B7 labialization, \u02B0 aspiration, \u2026
               // Stress marks \u02C8 \u02CC stay excluded \u2014 they are skipped by the tokenizer.
               (c >= '\u02B0' && c <= '\u02FF' && c != '\u02C8' && c != '\u02CC');
    }
    
    /// <summary>
    /// Calculate substitution cost between two phonemes based on phonological features.
    /// </summary>
    private static float SubstitutionCost(string phone1, string phone2)
    {
        if (phone1 == phone2)
            return 0;
        
        // Get the base character (without diacritics) for lookup
        char c1 = phone1[0];
        char c2 = phone2[0];
        
        // Check if both are consonants
        bool isConsonant1 = Consonants.ContainsKey(c1) || AffricateStrings.ContainsKey(phone1);
        bool isConsonant2 = Consonants.ContainsKey(c2) || AffricateStrings.ContainsKey(phone2);
        
        // Check if both are vowels (use string lookup for full phoneme including diacritics)
        bool isVowel1 = VowelChars.Contains(c1) || Vowels.ContainsKey(phone1);
        bool isVowel2 = VowelChars.Contains(c2) || Vowels.ContainsKey(phone2);
        
        // Consonant to consonant
        if (isConsonant1 && isConsonant2)
        {
            return ConsonantSubstitutionCost(phone1, c1, phone2, c2);
        }
        
        // Vowel to vowel
        if (isVowel1 && isVowel2)
        {
            return VowelSubstitutionCost(phone1, phone2);
        }
        
        // Different categories (consonant <-> vowel): high cost
        return 1.0f;
    }
    
    private static float ConsonantSubstitutionCost(string phone1, char c1, string phone2, char c2)
    {
        // Same base consonant, different secondary articulation (s vs sʲ): a real but small
        // difference — palatalization is how Russian minimal pairs work.
        if (c1 == c2)
            return 0.1f;

        // Get features
        ConsonantFeatures? f1 = null;
        ConsonantFeatures? f2 = null;
        
        if (AffricateStrings.TryGetValue(phone1, out var af1))
            f1 = af1;
        else if (Consonants.TryGetValue(c1, out var cf1))
            f1 = cf1;
        
        if (AffricateStrings.TryGetValue(phone2, out var af2))
            f2 = af2;
        else if (Consonants.TryGetValue(c2, out var cf2))
            f2 = cf2;
        
        if (f1 == null || f2 == null)
            return 0.8f; // Unknown consonants
        
        // Calculate feature distance
        float cost = 0;
        
        // Place: small steps (adjacent places) are cheap
        int placeDiff = Math.Abs((int)f1.Place - (int)f2.Place);
        cost += placeDiff * 0.1f; // Max ~1.0 for opposite places
        
        // Manner: similar manners are cheaper
        if (f1.Manner != f2.Manner)
        {
            // Related manners
            if ((f1.Manner == Manner.Plosive && f2.Manner == Manner.Affricate) ||
                (f1.Manner == Manner.Affricate && f2.Manner == Manner.Plosive) ||
                (f1.Manner == Manner.Fricative && f2.Manner == Manner.Affricate) ||
                (f1.Manner == Manner.Affricate && f2.Manner == Manner.Fricative))
                cost += 0.2f;
            else if ((f1.Manner == Manner.Trill && f2.Manner == Manner.TapFlap) ||
                     (f1.Manner == Manner.TapFlap && f2.Manner == Manner.Trill))
                cost += 0.1f;
            else if ((f1.Manner == Manner.Approximant && f2.Manner == Manner.LateralApproximant) ||
                     (f1.Manner == Manner.LateralApproximant && f2.Manner == Manner.Approximant))
                cost += 0.15f;
            else if ((f1.Manner == Manner.Fricative && f2.Manner == Manner.LateralFricative) ||
                     (f1.Manner == Manner.LateralFricative && f2.Manner == Manner.Fricative))
                cost += 0.15f;
            else
                cost += 0.35f; // Unrelated manners
        }
        
        // Voicing: small cost
        if (f1.Voice != f2.Voice)
            cost += 0.15f;
        
        return Math.Min(cost, 1.0f);
    }
    
    private static float VowelSubstitutionCost(string phone1, string phone2)
    {
        // Try full phone first (for nasal vowels with combining marks)
        // Then try just the base character
        if (!Vowels.TryGetValue(phone1, out var v1))
        {
            string baseChar1 = phone1.Length > 0 ? phone1[0].ToString() : "";
            if (!Vowels.TryGetValue(baseChar1, out v1))
                return 0.5f; // Unknown vowel
        }
        
        if (!Vowels.TryGetValue(phone2, out var v2))
        {
            string baseChar2 = phone2.Length > 0 ? phone2[0].ToString() : "";
            if (!Vowels.TryGetValue(baseChar2, out v2))
                return 0.5f; // Unknown vowel
        }
        
        // Euclidean distance in vowel space
        float heightDiff = Math.Abs(v1.Height - v2.Height) / 6f; // Normalize to 0-1
        float backDiff = Math.Abs(v1.Backness - v2.Backness) / 4f;
        float roundDiff = v1.Rounded != v2.Rounded ? 0.3f : 0;
        float nasalDiff = v1.Nasal != v2.Nasal ? 0.25f : 0;
        
        float distance = MathF.Sqrt(heightDiff * heightDiff + backDiff * backDiff);
        distance += roundDiff + nasalDiff;
        
        return Math.Min(distance, 1.0f);
    }
    
    // ═══════════════════════════════════════════════════════════════════════════
    // CONVENIENCE METHODS
    // ═══════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Calculate similarity (inverse of distance).
    /// </summary>
    public static float Similarity(string ipa1, string ipa2)
    {
        return 1.0f - Calculate(ipa1, ipa2);
    }
    
    /// <summary>
    /// Check if a phoneme is a consonant.
    /// </summary>
    public static bool IsConsonant(char c)
    {
        return Consonants.ContainsKey(c);
    }
    
    /// <summary>
    /// Check if a phoneme is a vowel.
    /// </summary>
    public static bool IsVowel(char c)
    {
        return VowelChars.Contains(c);
    }
}
