using static VL.TextInterpolation.Spaces.Phonemes;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// The phonetic distance between two IPA transcriptions: an edit distance over their phonemes
/// (<see cref="Phonemes"/>) in which replacing one sound with another costs what their
/// articulatory difference says — a consonant by place, manner and voicing, a vowel by height,
/// backness, rounding, nasality and length. 0 = identical, 1 = nothing in common. This is the
/// sound space's authority on distance; walks, proposals and the gradient's advancing chain use
/// it, and the coordinates are scaled to agree with it (<see cref="PhoneticCoordinate"/>).
/// </summary>
internal static class PhoneticDistance
{
    private const float InsertionCost = 1.0f;
    private const float DeletionCost = 1.0f;

    /// <summary>The distance from 0 (identical) to 1 (nothing in common).</summary>
    public static float Between(string ipa1, string ipa2)
    {
        if (string.IsNullOrEmpty(ipa1) && string.IsNullOrEmpty(ipa2)) return 0;
        if (string.IsNullOrEmpty(ipa1) || string.IsNullOrEmpty(ipa2)) return 1;
        return Between(Split(ipa1), Split(ipa2));
    }

    /// <summary>The distance between two transcriptions already split into phonemes.</summary>
    public static float Between(ReadOnlySpan<Phoneme> a, ReadOnlySpan<Phoneme> b)
    {
        if (a.Length == 0 && b.Length == 0) return 0;
        if (a.Length == 0 || b.Length == 0) return 1;

        // One row of the edit-distance table at a time.
        int n = b.Length;
        Span<float> previous = n < 128 ? stackalloc float[n + 1] : new float[n + 1];
        Span<float> current = n < 128 ? stackalloc float[n + 1] : new float[n + 1];
        for (int j = 0; j <= n; j++) previous[j] = j * InsertionCost;
        for (int i = 1; i <= a.Length; i++)
        {
            current[0] = i * DeletionCost;
            for (int j = 1; j <= n; j++)
                current[j] = Math.Min(
                    Math.Min(previous[j] + DeletionCost, current[j - 1] + InsertionCost),
                    previous[j - 1] + SubstitutionCost(a[i - 1], b[j - 1]));
            var swap = previous; previous = current; current = swap;
        }
        return previous[n] / (Math.Max(a.Length, n) * InsertionCost);
    }

    /// <summary>What replacing one phoneme with the other costs: 0 = the same sound, 1 = unrelated.</summary>
    public static float SubstitutionCost(Phoneme a, Phoneme b)
    {
        if (ReferenceEquals(a, b) || a.Text == b.Text) return 0;
        if (a.IsConsonant && b.IsConsonant) return ConsonantCost(a, b);
        if (a.IsVowel && b.IsVowel) return VowelCost(a.Vowel!, a, b.Vowel!, b);
        return 1.0f; // a consonant for a vowel, or a symbol the inventory does not know
    }

    private static float ConsonantCost(Phoneme a, Phoneme b)
    {
        // The same sound with a different secondary articulation or length (s vs sʲ, t vs tː): a
        // real but small difference — palatalization is how Russian minimal pairs work.
        if (a.Base == b.Base && a.Consonant!.Manner == b.Consonant!.Manner) return 0.1f;

        var f1 = a.Consonant!;
        var f2 = b.Consonant!;
        float cost = Math.Abs((int)f1.Place - (int)f2.Place) * 0.1f; // adjacent places are cheap

        if (f1.Manner != f2.Manner)
            cost += (f1.Manner, f2.Manner) switch
            {
                (Manner.Plosive, Manner.Affricate) or (Manner.Affricate, Manner.Plosive) => 0.2f,
                (Manner.Fricative, Manner.Affricate) or (Manner.Affricate, Manner.Fricative) => 0.2f,
                (Manner.Trill, Manner.TapFlap) or (Manner.TapFlap, Manner.Trill) => 0.1f,
                (Manner.Approximant, Manner.LateralApproximant) or (Manner.LateralApproximant, Manner.Approximant) => 0.15f,
                (Manner.Fricative, Manner.LateralFricative) or (Manner.LateralFricative, Manner.Fricative) => 0.15f,
                _ => 0.35f,
            };

        if (f1.Voiced != f2.Voiced) cost += 0.15f;
        return Math.Min(cost, 1.0f);
    }

    private static float VowelCost(Vowel v1, Phoneme a, Vowel v2, Phoneme b)
    {
        float height = Math.Abs(v1.Height - v2.Height) / 6f;
        float backness = Math.Abs(v1.Backness - v2.Backness) / 4f;
        float distance = MathF.Sqrt(height * height + backness * backness);
        if (v1.Rounded != v2.Rounded) distance += 0.3f;
        if (a.Nasal != b.Nasal) distance += 0.25f;
        if (a.RColored != b.RColored) distance += 0.2f;
        if (a.Long != b.Long) distance += 0.1f; // de Staat /ʃtaːt/ vs Stadt /ʃtat/: the same small step as t vs tː
        return Math.Min(distance, 1.0f);
    }
}
