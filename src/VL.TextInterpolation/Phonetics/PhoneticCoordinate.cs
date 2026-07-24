namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// The sequence-aware phonetic coordinate (docs/DESIGN.md §2, §15): each adjacent phoneme
/// pair becomes an interleaved feature bigram — the first phoneme's features land in the
/// even slots, the second's in the odd slots — summed over the word and normalised. Order
/// lives in the interleaving (/naɪt/ and /daɪn/ share sounds but not bigrams), rhyme and
/// alliteration surface as shared boundary bigrams (weighted up: first and last sounds
/// carry the most perceptual salience). After Parrish, "Poetic Sound Similarity Vectors
/// Using Phonetic Features" (AIIDE 2017). This is the CHART (what Gradient travels);
/// the compact <see cref="PhoneticVector"/> stays as the neighbour-search prefilter.
/// </summary>
internal static class PhoneticCoordinate
{
    private const int F = 13;              // per-phoneme features
    public const int Dimensions = 2 * F + 2; // interleaved bigram features + length + vowel ratio

    private const float BoundaryWeight = 1.5f; // first/last bigrams count extra

    public static float[] Of(string ipa)
    {
        var coordinate = new float[Dimensions];
        if (string.IsNullOrEmpty(ipa)) return coordinate;

        var phonemes = ParsePhonemes(ipa, out int vowels);
        int n = phonemes.Count;
        if (n == 0) return coordinate;

        float totalWeight = 0f;
        if (n == 1)
        {
            // A single sound is its own bigram — it is both the start and the end.
            Accumulate(coordinate, phonemes[0], phonemes[0], BoundaryWeight);
            totalWeight = BoundaryWeight;
        }
        else
        {
            for (int i = 0; i + 1 < n; i++)
            {
                float weight = (i == 0 || i + 2 == n) ? BoundaryWeight : 1f;
                Accumulate(coordinate, phonemes[i], phonemes[i + 1], weight);
                totalWeight += weight;
            }
        }

        for (int d = 0; d < 2 * F; d++)
            coordinate[d] /= totalWeight;

        coordinate[2 * F] = Math.Min(n / 12f, 1f); // word length, ~12 phonemes = long
        coordinate[2 * F + 1] = vowels / (float)n; // vowel ratio
        return coordinate;
    }

    private static void Accumulate(float[] coordinate, float[] a, float[] b, float weight)
    {
        for (int f = 0; f < F; f++)
        {
            coordinate[2 * f] += weight * a[f];
            coordinate[2 * f + 1] += weight * b[f];
        }
    }

    // Feature order: plosive, fricative, nasal, liquid, glide, affricate,
    //                vowel, high, mid, low, front, back, rounded
    private static List<float[]> ParsePhonemes(string ipa, out int vowels)
    {
        vowels = 0;
        var phonemes = new List<float[]>(ipa.Length);
        var clean = ipa.Replace("ˈ", "").Replace("ˌ", "").Replace("ː", "").Replace(".", "");

        for (int i = 0; i < clean.Length; i++)
        {
            // Affricate digraphs first (tʃ, dʒ, ts, dz), matching PhoneticVector's reading.
            if (i < clean.Length - 1)
            {
                var digraph = clean.Substring(i, 2);
                if (digraph is "tʃ" or "dʒ" or "ts" or "dz" or "tɕ" or "dʑ")
                {
                    var affricate = new float[F];
                    affricate[5] = 1f;
                    phonemes.Add(affricate);
                    i++;
                    continue;
                }
            }

            char c = clean[i];
            var features = new float[F];

            if ("pbtdkgɡʔ".Contains(c)) features[0] = 1f;
            else if ("fvszʃʒɕʑʂʐθðxhçʁχβɣ".Contains(c)) features[1] = 1f;
            else if ("mnŋɲ".Contains(c)) features[2] = 1f;
            else if ("lrɹɾʎɫ".Contains(c)) features[3] = 1f;
            else if ("wjɥ".Contains(c)) features[4] = 1f;
            else if ("iuɪʊyʉɨɯeoəɛɔœøɘɵɤaæɑʌɐ".Contains(c))
            {
                features[6] = 1f;
                vowels++;
                if ("iuɪʊyʉɨɯ".Contains(c)) features[7] = 1f;
                else if ("eoəɛɔœøɘɵɤ".Contains(c)) features[8] = 1f;
                else features[9] = 1f;                    // aæɑʌɐ
                if ("iɪyeɛæœø".Contains(c)) features[10] = 1f;
                if ("uʊoɔɑɯɤ".Contains(c)) features[11] = 1f;
                if ("uoʊɔyøœɵʉ".Contains(c)) features[12] = 1f;
            }
            else
            {
                continue; // unknown mark — contributes nothing
            }

            phonemes.Add(features);
        }

        return phonemes;
    }
}
