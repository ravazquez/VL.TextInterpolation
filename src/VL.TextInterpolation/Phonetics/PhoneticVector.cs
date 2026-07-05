using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// A compact phonetic feature vector for fast distance computation.
/// Pre-computed from IPA at load time, enables O(1) distance instead of O(n*m) Levenshtein.
/// 16 floats = 64 bytes, cache-line friendly for batch operations.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly struct PhoneticVector
{
    // Phoneme class counts (normalized to 0-1 range)
    
    /// <summary>Count of plosive consonants (p, b, t, d, k, g), normalized.</summary>
    public readonly float Plosives;
    /// <summary>Count of fricative consonants (f, v, s, z, ʃ, ʒ, θ, ð, x, h), normalized.</summary>
    public readonly float Fricatives;
    /// <summary>Count of nasal consonants (m, n, ŋ), normalized.</summary>
    public readonly float Nasals;
    /// <summary>Count of liquid consonants (l, r, ɹ, ɾ), normalized.</summary>
    public readonly float Liquids;
    /// <summary>Count of glide consonants (w, j), normalized.</summary>
    public readonly float Glides;
    /// <summary>Count of affricate consonants (tʃ, dʒ, ts), normalized.</summary>
    public readonly float Affricates;
    
    /// <summary>Count of high vowels (i, u, ɪ, ʊ), normalized.</summary>
    public readonly float HighVowels;
    /// <summary>Count of mid vowels (e, o, ə, ɛ, ɔ), normalized.</summary>
    public readonly float MidVowels;
    /// <summary>Count of low vowels (a, æ, ɑ, ʌ), normalized.</summary>
    public readonly float LowVowels;
    /// <summary>Count of front vowels (i, e, æ, ɪ, ɛ), normalized.</summary>
    public readonly float FrontVowels;
    /// <summary>Count of back vowels (u, o, ɑ, ʊ, ɔ), normalized.</summary>
    public readonly float BackVowels;
    /// <summary>Count of rounded vowels (u, o, ʊ, ɔ, y, ø), normalized.</summary>
    public readonly float RoundedVowels;
    
    // Structural features
    
    /// <summary>Normalized phoneme count (total / 20 to keep in 0-1ish range).</summary>
    public readonly float Length;
    /// <summary>Ratio of vowels to total phonemes.</summary>
    public readonly float VowelRatio;
    /// <summary>Feature encoding of first consonant (0-1 place encoding).</summary>
    public readonly float FirstConsonant;
    /// <summary>Feature encoding of last sound.</summary>
    public readonly float LastSound;

    /// <summary>
    /// Creates a phonetic feature vector from an IPA transcription.
    /// </summary>
    /// <param name="ipa">IPA phonetic transcription.</param>
    public PhoneticVector(string ipa)
    {
        if (string.IsNullOrEmpty(ipa))
        {
            this = default;
            return;
        }
        
        // Count phoneme classes
        int plosives = 0, fricatives = 0, nasals = 0, liquids = 0, glides = 0, affricates = 0;
        int highV = 0, midV = 0, lowV = 0, frontV = 0, backV = 0, roundV = 0;
        int totalConsonants = 0, totalVowels = 0;
        float firstCons = 0.5f, lastSound = 0.5f;
        bool foundFirstCons = false;
        
        // Remove stress markers and length marks for counting
        var clean = ipa.Replace("ˈ", "").Replace("ˌ", "").Replace("ː", "").Replace(".", "");
        
        for (int i = 0; i < clean.Length; i++)
        {
            char c = clean[i];
            
            // Check for digraphs first
            if (i < clean.Length - 1)
            {
                var digraph = clean.Substring(i, 2);
                if (digraph is "tʃ" or "dʒ" or "ts" or "dz")
                {
                    affricates++;
                    totalConsonants++;
                    if (!foundFirstCons) { firstCons = 0.6f; foundFirstCons = true; }
                    lastSound = 0.6f;
                    i++; // Skip next char
                    continue;
                }
            }
            
            // Plosives
            if ("pbtdkgʔ".Contains(c))
            {
                plosives++;
                totalConsonants++;
                if (!foundFirstCons) 
                { 
                    firstCons = c switch { 'p' or 'b' => 0.1f, 't' or 'd' => 0.3f, 'k' or 'g' => 0.7f, _ => 0.5f };
                    foundFirstCons = true; 
                }
                lastSound = c switch { 'p' or 'b' => 0.1f, 't' or 'd' => 0.3f, 'k' or 'g' => 0.7f, _ => 0.5f };
            }
            // Fricatives  
            else if ("fvszʃʒθðxhçʁχ".Contains(c))
            {
                fricatives++;
                totalConsonants++;
                if (!foundFirstCons) { firstCons = 0.4f; foundFirstCons = true; }
                lastSound = 0.4f;
            }
            // Nasals
            else if ("mnŋɲ".Contains(c))
            {
                nasals++;
                totalConsonants++;
                if (!foundFirstCons) { firstCons = 0.2f; foundFirstCons = true; }
                lastSound = 0.2f;
            }
            // Liquids
            else if ("lrɹɾʎɫ".Contains(c))
            {
                liquids++;
                totalConsonants++;
                if (!foundFirstCons) { firstCons = 0.3f; foundFirstCons = true; }
                lastSound = 0.3f;
            }
            // Glides
            else if ("wjɥ".Contains(c))
            {
                glides++;
                totalConsonants++;
                if (!foundFirstCons) { firstCons = 0.15f; foundFirstCons = true; }
                lastSound = 0.15f;
            }
            // High vowels
            else if ("iuɪʊyʉ".Contains(c))
            {
                highV++;
                totalVowels++;
                if ("iɪyeɛæ".Contains(c)) frontV++;
                if ("uʊoɔɑ".Contains(c)) backV++;
                if ("uoʊɔyø".Contains(c)) roundV++;
                lastSound = 0.9f;
            }
            // Mid vowels
            else if ("eoəɛɔœøɘ".Contains(c))
            {
                midV++;
                totalVowels++;
                if ("eɛœø".Contains(c)) frontV++;
                if ("oɔ".Contains(c)) backV++;
                if ("oɔøœ".Contains(c)) roundV++;
                lastSound = 0.85f;
            }
            // Low vowels
            else if ("aæɑʌɐ".Contains(c))
            {
                lowV++;
                totalVowels++;
                if ("æ".Contains(c)) frontV++;
                if ("ɑ".Contains(c)) backV++;
                lastSound = 0.8f;
            }
        }
        
        int total = totalConsonants + totalVowels;
        if (total == 0) total = 1; // Avoid division by zero
        
        // Normalize counts
        float norm = 1f / Math.Max(total, 1);
        Plosives = plosives * norm;
        Fricatives = fricatives * norm;
        Nasals = nasals * norm;
        Liquids = liquids * norm;
        Glides = glides * norm;
        Affricates = affricates * norm;
        
        float vNorm = 1f / Math.Max(totalVowels, 1);
        HighVowels = highV * vNorm * (totalVowels > 0 ? 1 : 0);
        MidVowels = midV * vNorm * (totalVowels > 0 ? 1 : 0);
        LowVowels = lowV * vNorm * (totalVowels > 0 ? 1 : 0);
        FrontVowels = frontV * vNorm * (totalVowels > 0 ? 1 : 0);
        BackVowels = backV * vNorm * (totalVowels > 0 ? 1 : 0);
        RoundedVowels = roundV * vNorm * (totalVowels > 0 ? 1 : 0);
        
        // Structural features
        Length = Math.Min(total / 12f, 1f); // Normalize to ~12 phonemes max
        VowelRatio = totalVowels / (float)total;
        FirstConsonant = firstCons;
        LastSound = lastSound;
    }
    
    /// <summary>Number of coordinate dimensions produced by <see cref="ToCoordinate"/>.</summary>
    public const int CoordinateDimensions = 16;

    // sqrt of each feature's weight in Distance/DistanceSquared, so plain Euclidean geometry
    // over ToCoordinate() output equals the weighted feature distance — this is what makes the
    // vector usable as a CHART (straight-line Gradient travel) and as a distance, coherently.
    private static readonly float[] s_sqrtWeights =
    {
        1.2247449f, 1.2247449f, 1.0954452f, 1.0954452f, 1f, 1.2247449f, // consonant classes
        1.1401754f, 1.1401754f, 1.1401754f, 1f, 1f, 1f,                 // vowel classes
        1.7320508f, 1.4142135f, 1.4142135f, 1.2247449f,                 // structural
    };

    /// <summary>
    /// The vector as a weight-scaled coordinate: Euclidean distance between two coordinates
    /// equals <see cref="Distance"/> between the vectors, so the same geometry serves scoring
    /// and Gradient travel.
    /// </summary>
    public float[] ToCoordinate()
    {
        var w = s_sqrtWeights;
        return new[]
        {
            Plosives * w[0], Fricatives * w[1], Nasals * w[2], Liquids * w[3],
            Glides * w[4], Affricates * w[5],
            HighVowels * w[6], MidVowels * w[7], LowVowels * w[8], FrontVowels * w[9],
            BackVowels * w[10], RoundedVowels * w[11],
            Length * w[12], VowelRatio * w[13], FirstConsonant * w[14], LastSound * w[15],
        };
    }

    /// <summary>
    /// Fast Euclidean distance between two phonetic vectors.
    /// O(1) operation - no string parsing, no dictionary lookups.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Distance(in PhoneticVector a, in PhoneticVector b)
    {
        float sum = 0;
        
        // Consonant features (weighted)
        float d = a.Plosives - b.Plosives; sum += d * d * 1.5f;
        d = a.Fricatives - b.Fricatives; sum += d * d * 1.5f;
        d = a.Nasals - b.Nasals; sum += d * d * 1.2f;
        d = a.Liquids - b.Liquids; sum += d * d * 1.2f;
        d = a.Glides - b.Glides; sum += d * d;
        d = a.Affricates - b.Affricates; sum += d * d * 1.5f;
        
        // Vowel features (weighted)
        d = a.HighVowels - b.HighVowels; sum += d * d * 1.3f;
        d = a.MidVowels - b.MidVowels; sum += d * d * 1.3f;
        d = a.LowVowels - b.LowVowels; sum += d * d * 1.3f;
        d = a.FrontVowels - b.FrontVowels; sum += d * d;
        d = a.BackVowels - b.BackVowels; sum += d * d;
        d = a.RoundedVowels - b.RoundedVowels; sum += d * d;
        
        // Structural features (higher weight - very important for similarity)
        d = a.Length - b.Length; sum += d * d * 3f;
        d = a.VowelRatio - b.VowelRatio; sum += d * d * 2f;
        d = a.FirstConsonant - b.FirstConsonant; sum += d * d * 2f;
        d = a.LastSound - b.LastSound; sum += d * d * 1.5f;
        
        return MathF.Sqrt(sum);
    }
    
    /// <summary>
    /// Squared distance (avoids sqrt for comparison purposes).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float DistanceSquared(in PhoneticVector a, in PhoneticVector b)
    {
        float sum = 0;
        
        float d = a.Plosives - b.Plosives; sum += d * d * 1.5f;
        d = a.Fricatives - b.Fricatives; sum += d * d * 1.5f;
        d = a.Nasals - b.Nasals; sum += d * d * 1.2f;
        d = a.Liquids - b.Liquids; sum += d * d * 1.2f;
        d = a.Glides - b.Glides; sum += d * d;
        d = a.Affricates - b.Affricates; sum += d * d * 1.5f;
        
        d = a.HighVowels - b.HighVowels; sum += d * d * 1.3f;
        d = a.MidVowels - b.MidVowels; sum += d * d * 1.3f;
        d = a.LowVowels - b.LowVowels; sum += d * d * 1.3f;
        d = a.FrontVowels - b.FrontVowels; sum += d * d;
        d = a.BackVowels - b.BackVowels; sum += d * d;
        d = a.RoundedVowels - b.RoundedVowels; sum += d * d;
        
        d = a.Length - b.Length; sum += d * d * 3f;
        d = a.VowelRatio - b.VowelRatio; sum += d * d * 2f;
        d = a.FirstConsonant - b.FirstConsonant; sum += d * d * 2f;
        d = a.LastSound - b.LastSound; sum += d * d * 1.5f;
        
        return sum;
    }
}
