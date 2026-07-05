namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Last-resort transcription for words the loaded IPA data doesn't cover: a small table of
/// verified transcriptions for high-frequency words, then a neutral letter-to-sound
/// approximation (transparent-orthography rules — each letter maps to its most common
/// IPA value; approximate for opaque orthographies like English or French). Real quality
/// comes from DATA (docs/DATA.md); this only keeps distance working without it.
/// </summary>
internal static class FallbackTranscription
{
    /// <summary>Transcribes without any loaded data: verified table first, then letter-to-sound rules.</summary>
    public static string Transcribe(string word)
    {
        if (string.IsNullOrEmpty(word))
            return "";

        word = word.ToLowerInvariant().Trim();
        return s_verified.TryGetValue(word, out var ipa) ? ipa : LetterToSound(word);
    }

    // A neutral grapheme-to-phoneme approximation. The rules follow the most transparent
    // Latin-alphabet orthographies (each letter ≈ one sound), so they are exact for none
    // and serviceable for all — the honest floor under the data.
    private static string LetterToSound(string word)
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
                        result.Append('θ');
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
                        result.Append('x');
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
                        result.Append('ʎ'); // ll → palatal lateral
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
                case 'z': result.Append('θ'); break;

                default:
                    result.Append(c);
                    break;
            }
            i++;
        }

        return result.ToString();
    }

    private static bool IsVowel(char c)
        => "aeiouàáâãäåæèéêëìíîïòóôõöùúûüýÿœ".Contains(char.ToLowerInvariant(c));

    // Verified transcriptions for high-frequency words where the letter-to-sound rules are
    // furthest off. Consulted only when the loaded data has no entry — data always wins.
    private static readonly Dictionary<string, string> s_verified = new(StringComparer.OrdinalIgnoreCase)
    {
        // Nature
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
    };
}
