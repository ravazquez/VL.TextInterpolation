namespace VL.TextInterpolation.Spaces;

/// <summary>
/// The sound inventory: the one place that knows what each IPA symbol is (docs/DESIGN.md §2). It
/// splits a transcription into its phonemes — an affricate's two letters and a phoneme's
/// diacritics stay with it — and describes each by its articulatory features: a consonant by
/// where and how it is made and whether it is voiced, a vowel by how high, how far back and how
/// rounded it is, and both by their secondary marks (palatalized, labialized, nasal, long,
/// r-colored). The distance (<see cref="PhoneticDistance"/>) and the coordinates
/// (<see cref="PhoneticCoordinate"/>) both read phonemes through it, so they agree on what every
/// sound is.
/// </summary>
internal static class Phonemes
{
    /// <summary>Where a consonant is made, from the lips back to the glottis.</summary>
    public enum Place { Bilabial, Labiodental, Dental, Alveolar, Postalveolar, Retroflex, Palatal, Velar, Uvular, Pharyngeal, Glottal }

    /// <summary>How a consonant is made.</summary>
    public enum Manner { Plosive, Nasal, Trill, TapFlap, Fricative, LateralFricative, Approximant, LateralApproximant, Affricate }

    public sealed record Consonant(Place Place, Manner Manner, bool Voiced);

    /// <summary>A vowel: Height 0 = close … 6 = open; Backness 0 = front … 4 = back.</summary>
    public sealed record Vowel(float Height, float Backness, bool Rounded);

    /// <summary>
    /// One phoneme of a transcription: its text as written (base letter plus diacritics), its
    /// consonant or vowel description (neither when the symbol is unknown), and its secondary marks.
    /// </summary>
    public sealed record Phoneme(string Text, char Base, Consonant? Consonant, Vowel? Vowel,
        bool Palatalized, bool Labialized, bool Nasal, bool Long, bool RColored, bool Syllabic)
    {
        public bool IsConsonant => Consonant is not null;
        public bool IsVowel => Vowel is not null;
    }

    private static readonly Dictionary<char, Consonant> Consonants = new()
    {
        // Plosives
        ['p'] = new(Place.Bilabial, Manner.Plosive, false), ['b'] = new(Place.Bilabial, Manner.Plosive, true),
        ['t'] = new(Place.Alveolar, Manner.Plosive, false), ['d'] = new(Place.Alveolar, Manner.Plosive, true),
        ['ʈ'] = new(Place.Retroflex, Manner.Plosive, false), ['ɖ'] = new(Place.Retroflex, Manner.Plosive, true),
        ['c'] = new(Place.Palatal, Manner.Plosive, false), ['ɟ'] = new(Place.Palatal, Manner.Plosive, true),
        ['k'] = new(Place.Velar, Manner.Plosive, false), ['ɡ'] = new(Place.Velar, Manner.Plosive, true),
        ['g'] = new(Place.Velar, Manner.Plosive, true), // the ASCII letter some sources write for ɡ
        ['q'] = new(Place.Uvular, Manner.Plosive, false), ['ɢ'] = new(Place.Uvular, Manner.Plosive, true),
        ['ʔ'] = new(Place.Glottal, Manner.Plosive, false),
        // Nasals
        ['m'] = new(Place.Bilabial, Manner.Nasal, true), ['ɱ'] = new(Place.Labiodental, Manner.Nasal, true),
        ['n'] = new(Place.Alveolar, Manner.Nasal, true), ['ɳ'] = new(Place.Retroflex, Manner.Nasal, true),
        ['ɲ'] = new(Place.Palatal, Manner.Nasal, true), ['ŋ'] = new(Place.Velar, Manner.Nasal, true),
        ['ɴ'] = new(Place.Uvular, Manner.Nasal, true),
        // Trills and taps
        ['ʙ'] = new(Place.Bilabial, Manner.Trill, true), ['r'] = new(Place.Alveolar, Manner.Trill, true),
        ['ʀ'] = new(Place.Uvular, Manner.Trill, true),
        ['ⱱ'] = new(Place.Labiodental, Manner.TapFlap, true), ['ɾ'] = new(Place.Alveolar, Manner.TapFlap, true),
        ['ɽ'] = new(Place.Retroflex, Manner.TapFlap, true),
        // Fricatives
        ['ɸ'] = new(Place.Bilabial, Manner.Fricative, false), ['β'] = new(Place.Bilabial, Manner.Fricative, true),
        ['f'] = new(Place.Labiodental, Manner.Fricative, false), ['v'] = new(Place.Labiodental, Manner.Fricative, true),
        ['θ'] = new(Place.Dental, Manner.Fricative, false), ['ð'] = new(Place.Dental, Manner.Fricative, true),
        ['s'] = new(Place.Alveolar, Manner.Fricative, false), ['z'] = new(Place.Alveolar, Manner.Fricative, true),
        ['ʃ'] = new(Place.Postalveolar, Manner.Fricative, false), ['ʒ'] = new(Place.Postalveolar, Manner.Fricative, true),
        ['ɕ'] = new(Place.Postalveolar, Manner.Fricative, false), ['ʑ'] = new(Place.Postalveolar, Manner.Fricative, true), // alveolo-palatal (ru щ)
        ['ʂ'] = new(Place.Retroflex, Manner.Fricative, false), ['ʐ'] = new(Place.Retroflex, Manner.Fricative, true),
        ['ç'] = new(Place.Palatal, Manner.Fricative, false), ['ʝ'] = new(Place.Palatal, Manner.Fricative, true),
        ['x'] = new(Place.Velar, Manner.Fricative, false), ['ɣ'] = new(Place.Velar, Manner.Fricative, true),
        ['χ'] = new(Place.Uvular, Manner.Fricative, false), ['ʁ'] = new(Place.Uvular, Manner.Fricative, true),
        ['ħ'] = new(Place.Pharyngeal, Manner.Fricative, false), ['ʕ'] = new(Place.Pharyngeal, Manner.Fricative, true),
        ['h'] = new(Place.Glottal, Manner.Fricative, false), ['ɦ'] = new(Place.Glottal, Manner.Fricative, true),
        ['ɬ'] = new(Place.Alveolar, Manner.LateralFricative, false), ['ɮ'] = new(Place.Alveolar, Manner.LateralFricative, true),
        // Approximants
        ['ʋ'] = new(Place.Labiodental, Manner.Approximant, true), ['ɹ'] = new(Place.Alveolar, Manner.Approximant, true),
        ['ɻ'] = new(Place.Retroflex, Manner.Approximant, true), ['j'] = new(Place.Palatal, Manner.Approximant, true),
        ['ɥ'] = new(Place.Palatal, Manner.Approximant, true), // labial-palatal (fr huit): labialized, below
        ['ɰ'] = new(Place.Velar, Manner.Approximant, true),
        ['w'] = new(Place.Velar, Manner.Approximant, true), // labial-velar: labialized, below
        ['l'] = new(Place.Alveolar, Manner.LateralApproximant, true),
        ['ɫ'] = new(Place.Alveolar, Manner.LateralApproximant, true), // velarized l (ru л, en dark l)
        ['ɭ'] = new(Place.Retroflex, Manner.LateralApproximant, true), ['ʎ'] = new(Place.Palatal, Manner.LateralApproximant, true),
        ['ʟ'] = new(Place.Velar, Manner.LateralApproximant, true),
    };

    /// <summary>The affricates, written as two letters.</summary>
    private static readonly Dictionary<string, Consonant> Affricates = new()
    {
        ["tʃ"] = new(Place.Postalveolar, Manner.Affricate, false), ["dʒ"] = new(Place.Postalveolar, Manner.Affricate, true),
        ["ts"] = new(Place.Alveolar, Manner.Affricate, false), ["dz"] = new(Place.Alveolar, Manner.Affricate, true),
        ["pf"] = new(Place.Labiodental, Manner.Affricate, false),
        ["tɕ"] = new(Place.Postalveolar, Manner.Affricate, false), ["dʑ"] = new(Place.Postalveolar, Manner.Affricate, true),
    };

    private static readonly Dictionary<char, Vowel> Vowels = new()
    {
        // close
        ['i'] = new(0, 0, false), ['y'] = new(0, 0, true), ['ɨ'] = new(0, 2, false), ['ʉ'] = new(0, 2, true),
        ['ɯ'] = new(0, 4, false), ['u'] = new(0, 4, true),
        // near-close
        ['ɪ'] = new(1, 0.5f, false), ['ʏ'] = new(1, 0.5f, true), ['ʊ'] = new(1, 3.5f, true),
        // close-mid
        ['e'] = new(2, 0, false), ['ø'] = new(2, 0, true), ['ɘ'] = new(2, 2, false), ['ɵ'] = new(2, 2, true),
        ['ɤ'] = new(2, 4, false), ['o'] = new(2, 4, true),
        // mid
        ['ə'] = new(3, 2, false), ['ɚ'] = new(3, 2, false), ['ɝ'] = new(4, 2, false), // r-colored: below
        // open-mid
        ['ɛ'] = new(4, 0, false), ['œ'] = new(4, 0, true), ['ɜ'] = new(4, 2, false), ['ɞ'] = new(4, 2, true),
        ['ʌ'] = new(4, 4, false), ['ɔ'] = new(4, 4, true),
        // near-open
        ['æ'] = new(5, 0, false), ['ɐ'] = new(5, 2, false),
        // open
        ['a'] = new(6, 0, false), ['ɶ'] = new(6, 0, true), ['ä'] = new(6, 2, false), ['ɑ'] = new(6, 4, false), ['ɒ'] = new(6, 4, true),
    };

    // Vowels some sources write as one precomposed letter with a nasal tilde (pt ẽ ĩ ũ):
    // read as the vowel plus the combining tilde, like every other nasal vowel.
    private static readonly Dictionary<char, string> PrecomposedNasals = new()
    {
        ['ã'] = "a\u0303", ['ẽ'] = "e\u0303", ['ĩ'] = "i\u0303", ['õ'] = "o\u0303", ['ũ'] = "u\u0303", ['ỹ'] = "y\u0303",
    };

    // Marks that only separate or annotate (stress, syllable breaks, linking, tone letters).
    private static bool IsIgnored(char c)
        => char.IsWhiteSpace(c) || c is 'ˈ' or 'ˌ' or '.' or '‿' or '/' || (c >= '\u02E5' && c <= '\u02E9');

    // Diacritics and modifier letters that belong to the phoneme before them.
    private static bool IsDiacritic(char c)
        => (c >= '\u0300' && c <= '\u036F')                                  // combining marks
        || (c >= '\u02B0' && c <= '\u02FF' && c != 'ˈ' && c != 'ˌ' && !(c >= '\u02E5' && c <= '\u02E9'))
        || c == 'ʼ';                                                          // ejective

    // Every phoneme is described once and shared: a loaded language holds hundreds of thousands
    // of phonemes, but only a few hundred different ones.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Phoneme> Described = new(StringComparer.Ordinal);

    /// <summary>Splits a transcription into its phonemes.</summary>
    public static Phoneme[] Split(string ipa)
    {
        if (string.IsNullOrEmpty(ipa)) return Array.Empty<Phoneme>();
        var phonemes = new List<Phoneme>(ipa.Length);

        var text = Expand(ipa);
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (IsIgnored(c) || IsDiacritic(c)) { i++; continue; }

            int start = i;
            Consonant? consonant = null;
            if (i + 1 < text.Length && Affricates.TryGetValue(text.Substring(i, 2), out var affricate))
            {
                consonant = affricate;
                i += 2;
            }
            else
            {
                Consonants.TryGetValue(c, out consonant);
                i++;
            }
            while (i < text.Length && IsDiacritic(text[i])) i++;

            var written = text.Substring(start, i - start);
            phonemes.Add(Described.TryGetValue(written, out var known) ? known : Described.GetOrAdd(written, Describe(written, c, consonant)));
        }
        return phonemes.ToArray();
    }

    private static string Expand(string ipa)
    {
        foreach (char c in ipa)
            if (PrecomposedNasals.ContainsKey(c))
            {
                var expanded = new System.Text.StringBuilder(ipa.Length + 4);
                foreach (char d in ipa)
                    expanded.Append(PrecomposedNasals.TryGetValue(d, out var vowel) ? vowel : d.ToString());
                return expanded.ToString();
            }
        return ipa;
    }

    private static Phoneme Describe(string text, char letter, Consonant? consonant)
    {
        Vowel? vowel = consonant is null && Vowels.TryGetValue(letter, out var v) ? v : null;
        bool palatalized = false, labialized = letter is 'w' or 'ɥ', nasal = false, @long = false;
        bool rColored = letter is 'ɝ' or 'ɚ', syllabic = vowel is not null, voiceless = false;
        foreach (char mark in text.AsSpan(1))
            switch (mark)
            {
                case 'ʲ': palatalized = true; break;
                case 'ʷ': labialized = true; break;
                case '\u0303': nasal = true; break;            // combining tilde: nasal
                case 'ː': case 'ˑ': @long = true; break;
                case '˞': rColored = true; break;
                case '\u032F': syllabic = false; break;        // non-syllabic mark: a diphthong's glide
                case '\u0329': case '\u030D': syllabic = true; break; // syllabic mark: a syllabic consonant
                case '\u0325': case '\u030A': voiceless = true; break; // ring below: devoiced
            }
        if (consonant is not null && voiceless && consonant.Voiced)
            consonant = consonant with { Voiced = false };
        return new Phoneme(text, letter, consonant, vowel, palatalized, labialized, nasal, @long, rColored, syllabic);
    }

    /// <summary>
    /// Every sound the tables describe: each consonant and affricate, plain, palatalized and
    /// labialized; each vowel, plain, nasal and long. The coordinates' scale is fitted over it.
    /// </summary>
    public static IReadOnlyList<Phoneme> Inventory { get; } = BuildInventory();

    private static Phoneme[] BuildInventory()
    {
        var written = new List<string>();
        foreach (var consonant in Consonants.Keys.Select(c => c.ToString()).Concat(Affricates.Keys))
            written.AddRange(new[] { consonant, consonant + "ʲ", consonant + "ʷ" });
        foreach (var vowel in Vowels.Keys)
            written.AddRange(new[] { vowel.ToString(), vowel + "\u0303", vowel + "ː" });
        return written.Select(w => Split(w).Single()).Distinct().ToArray();
    }

    // ── Features: one number per articulatory property, for the coordinates ──

    /// <summary>How many numbers <see cref="WriteFeatures"/> writes per phoneme.</summary>
    public const int FeatureCount = 22;

    /// <summary>
    /// Writes a phoneme's articulatory features (each 0..1) into <paramref name="features"/>:
    /// vowel and consonant classes; a consonant's major place, its place along the mouth, its
    /// manner (stop, continuant, nasal, lateral, rhotic, sibilant, glide) and voicing; a vowel's
    /// height, backness and rounding; and the secondary marks. An unknown symbol writes zeros.
    /// </summary>
    public static void WriteFeatures(Phoneme phoneme, Span<float> features)
    {
        features[..FeatureCount].Clear();
        if (phoneme.Consonant is { } c)
        {
            features[0] = 0f;                                                      // vowel
            features[1] = 1f;                                                      // consonant
            features[2] = c.Place is Place.Bilabial or Place.Labiodental || phoneme.Labialized ? 1f : 0f; // labial
            features[3] = c.Place is Place.Dental or Place.Alveolar or Place.Postalveolar or Place.Retroflex ? 1f : 0f; // coronal
            features[4] = c.Place is Place.Palatal or Place.Velar or Place.Uvular ? 1f : 0f;    // dorsal
            features[5] = c.Place is Place.Pharyngeal or Place.Glottal ? 1f : 0f;              // laryngeal
            features[6] = (int)c.Place / 10f;                                      // place along the mouth
            features[7] = c.Manner is Manner.Plosive or Manner.Nasal or Manner.Affricate ? 1f : 0f; // closure
            features[8] = c.Manner switch                                          // continuant
            {
                Manner.Fricative or Manner.LateralFricative or Manner.Approximant or Manner.LateralApproximant or Manner.Trill or Manner.TapFlap => 1f,
                Manner.Affricate => 0.5f,
                _ => 0f,
            };
            features[9] = c.Manner == Manner.Nasal ? 1f : 0f;                      // nasal
            features[10] = c.Manner is Manner.LateralApproximant or Manner.LateralFricative ? 1f : 0f; // lateral
            features[11] = IsRhotic(phoneme.Base, c) ? 1f : 0f;                   // rhotic
            features[12] = IsSibilant(phoneme, c) ? 1f : 0f;                       // sibilant
            features[13] = c.Manner == Manner.Approximant && !IsRhotic(phoneme.Base, c) ? 1f : 0f; // glide
            features[14] = c.Voiced ? 1f : 0f;                                     // voiced
        }
        else if (phoneme.Vowel is { } v)
        {
            features[0] = phoneme.Syllabic ? 1f : 0.5f;                            // vowel (a glide when non-syllabic)
            features[11] = phoneme.RColored ? 1f : 0f;                             // rhotic
            features[13] = phoneme.Syllabic ? 0f : 1f;                             // glide
            features[14] = 1f;                                                     // voiced
            features[17] = 1f - v.Height / 6f;                                     // height: close = 1
            features[18] = v.Backness / 4f;                                        // backness: back = 1
            features[19] = v.Rounded ? 1f : 0f;                                    // rounded
        }
        else
        {
            return;
        }
        features[15] = phoneme.Palatalized ? 1f : 0f;                              // palatalized
        features[16] = phoneme.Labialized && phoneme.Consonant is not null ? 1f : 0f; // labialized consonant
        features[20] = phoneme.Nasal ? 1f : 0f;                                    // nasalized (nasal vowel)
        features[21] = phoneme.Long ? 1f : 0f;                                     // long
    }

    private static bool IsRhotic(char letter, Consonant c)
        => c.Manner is Manner.Trill or Manner.TapFlap || letter is 'ɹ' or 'ɻ' or 'ʁ' or 'ʀ';

    private static bool IsSibilant(Phoneme phoneme, Consonant c)
        => c.Place is Place.Alveolar or Place.Postalveolar or Place.Retroflex
           && (c.Manner == Manner.Affricate || (c.Manner == Manner.Fricative && phoneme.Base is 's' or 'z' or 'ʃ' or 'ʒ' or 'ɕ' or 'ʑ' or 'ʂ' or 'ʐ'));
}
