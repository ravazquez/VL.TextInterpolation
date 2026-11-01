using static VL.TextInterpolation.Spaces.Phonemes;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// The sound coordinates (docs/DESIGN.md §2): where a pronunciation sits in sound, so
/// <see cref="Navigation.Gradient"/> can draw a straight line from one word to another
/// and find the words along it. A word is heard as a <b>feature track</b>: its phonemes laid out
/// along the word, read at <see cref="Slots"/> evenly spaced points — each point blends the
/// phonemes around it — and every point described by the articulatory features of
/// <see cref="Phonemes"/>. Then the word's <b>shape</b>: its length, its share of vowels, its
/// syllables. Order is kept (/naɪt/ and /taɪn/ sit apart), and the point halfway between two
/// words has sounds halfway between theirs, point by point — though no word may sit there.
/// <para>
/// The features are scaled so that the straight line between two sounds is as long as replacing
/// one with the other costs in <see cref="PhoneticDistance"/> — fitted once, by least squares, over
/// every pair of sounds in <see cref="Phonemes.Inventory"/>. So the coordinates and the distance
/// agree on what is near, and the coordinates also find the candidates the distance ranks
/// (<see cref="PhoneticGraph.FindNeighbors"/>).
/// </para>
/// </summary>
internal static class PhoneticCoordinate
{
    /// <summary>How many points along the word the track reads.</summary>
    public const int Slots = 6;

    private const int ShapeCount = 3;     // length, share of vowels, syllables
    private const float ShapeWeight = 0.5f;

    public const int Dimensions = Slots * FeatureCount + ShapeCount;

    // Per feature: the factor that makes feature distance match substitution cost.
    private static readonly float[] Scale = FitScale();

    public static float[] Of(string ipa) => Of(Split(ipa));

    public static float[] Of(ReadOnlySpan<Phoneme> phonemes)
    {
        var coordinate = new float[Dimensions];
        int n = phonemes.Length;
        if (n == 0) return coordinate;

        Span<float> features = stackalloc float[FeatureCount];
        Span<float> weights = n <= 64 ? stackalloc float[n] : new float[n];
        float slotScale = 1f / MathF.Sqrt(Slots); // the track's distance is the average over its points
        float width = Math.Max(1f / Slots, 1f / n);
        for (int slot = 0; slot < Slots; slot++)
        {
            // Each point blends the phonemes around it: a phoneme counts the more, the nearer its
            // middle lies to the point (a short word's few phonemes spread over several points).
            float at = (slot + 0.5f) / Slots, total = 0f;
            for (int i = 0; i < n; i++)
            {
                weights[i] = Math.Max(0f, 1f - Math.Abs(at - (i + 0.5f) / n) / width);
                total += weights[i];
            }
            var point = coordinate.AsSpan(slot * FeatureCount, FeatureCount);
            for (int i = 0; i < n; i++)
            {
                if (weights[i] <= 0f) continue;
                WriteFeatures(phonemes[i], features);
                float w = weights[i] / total * slotScale;
                for (int f = 0; f < FeatureCount; f++) point[f] += w * Scale[f] * features[f];
            }
        }

        int vowels = 0, syllables = 0;
        foreach (var phoneme in phonemes)
        {
            if (phoneme.IsVowel) vowels++;
            if (phoneme.Syllabic) syllables++;
        }
        int shape = Slots * FeatureCount;
        coordinate[shape] = ShapeWeight * Math.Min(n / 12f, 1f);        // length: ~12 phonemes = long
        coordinate[shape + 1] = ShapeWeight * vowels / n;                // share of vowels
        coordinate[shape + 2] = ShapeWeight * Math.Min(syllables / 5f, 1f); // syllables: 5 = many
        return coordinate;
    }

    /// <summary>
    /// The per-feature scale: weights w ≥ 0 such that, for every pair of sounds a, b in the
    /// inventory, Σ w·(a − b)² comes as close as least squares can to the square of their
    /// substitution cost. Solved by coordinate descent (a few hundred sounds, one pass at startup).
    /// </summary>
    private static float[] FitScale()
    {
        var sounds = Inventory;
        var features = new float[sounds.Count][];
        for (int i = 0; i < sounds.Count; i++)
        {
            features[i] = new float[FeatureCount];
            WriteFeatures(sounds[i], features[i]);
        }

        // Normal equations of the least-squares problem: gram · w = target.
        var gram = new double[FeatureCount, FeatureCount];
        var target = new double[FeatureCount];
        var difference = new double[FeatureCount];
        for (int i = 0; i < sounds.Count; i++)
            for (int j = i + 1; j < sounds.Count; j++)
            {
                double cost = PhoneticDistance.SubstitutionCost(sounds[i], sounds[j]);
                for (int f = 0; f < FeatureCount; f++)
                {
                    double d = features[i][f] - features[j][f];
                    difference[f] = d * d;
                }
                for (int f = 0; f < FeatureCount; f++)
                {
                    if (difference[f] == 0) continue;
                    target[f] += difference[f] * cost * cost;
                    for (int g = 0; g < FeatureCount; g++) gram[f, g] += difference[f] * difference[g];
                }
            }

        var weight = new double[FeatureCount];
        Array.Fill(weight, 0.1);
        for (int pass = 0; pass < 2000; pass++)
            for (int f = 0; f < FeatureCount; f++)
            {
                if (gram[f, f] <= 0) { weight[f] = 0; continue; }
                double slope = -target[f];
                for (int g = 0; g < FeatureCount; g++) slope += gram[f, g] * weight[g];
                weight[f] = Math.Max(0, weight[f] - slope / gram[f, f]);
            }

        return weight.Select(w => (float)Math.Sqrt(w)).ToArray();
    }
}
