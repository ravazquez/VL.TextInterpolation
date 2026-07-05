namespace VL.TextInterpolation.Semantic;

/// <summary>
/// Post-processing for word-embedding stores, applied at pack-build time (docs/DATA.md).
/// <see cref="AllButTheTop"/> implements Mu &amp; Viswanath, "All-but-the-Top: Simple and
/// Effective Postprocessing for Word Representations" (ICLR 2018): word vectors share a
/// large common mean and a few dominant directions; because of them, the straight line
/// between two words bends toward the frequent/generic middle of the vocabulary. Removing
/// the mean and the top principal components spreads the space out — nearest neighbours
/// sharpen and mid-path picks in Gradient travel stop collapsing onto hub words.
/// </summary>
public static class EmbeddingPostProcess
{
    /// <summary>
    /// Mean-centers the store and removes its top <paramref name="components"/> principal
    /// components, in place, then re-normalises (the paper suggests ~dim/100, i.e. 3 for
    /// 300-dim vectors). Deterministic. Apply BEFORE building the index; distances measured
    /// after the transform live in a sharper space and are not comparable to raw ones.
    /// </summary>
    public static void AllButTheTop(WordVectors vectors, int components = 3)
    {
        ArgumentNullException.ThrowIfNull(vectors);
        int n = vectors.Count;
        if (n == 0) return;
        int dim = vectors.Dim;
        components = Math.Clamp(components, 0, dim);

        // 1. Subtract the common mean.
        var mean = new double[dim];
        for (int i = 0; i < n; i++)
        {
            var row = vectors.RawVector(i);
            for (int d = 0; d < dim; d++) mean[d] += row[d];
        }
        for (int d = 0; d < dim; d++) mean[d] /= n;
        for (int i = 0; i < n; i++)
        {
            var row = vectors.RawVector(i);
            for (int d = 0; d < dim; d++) row[d] -= (float)mean[d];
        }

        // 2. Find and remove the top principal components, one at a time: power iteration
        //    finds the dominant direction of the (already centered/deflated) data, then that
        //    direction is projected out of every row before looking for the next.
        for (int c = 0; c < components; c++)
        {
            var pc = DominantDirection(vectors, n, dim, seed: c + 1);
            if (pc is null) break; // degenerate data: nothing left to remove

            for (int i = 0; i < n; i++)
            {
                var row = vectors.RawVector(i);
                float proj = 0f;
                for (int d = 0; d < dim; d++) proj += row[d] * pc[d];
                for (int d = 0; d < dim; d++) row[d] -= proj * pc[d];
            }
        }

        // 3. Re-normalise (cosine assumes unit rows). Rows that collapsed to ~zero stay zero.
        for (int i = 0; i < n; i++)
        {
            var row = vectors.RawVector(i);
            double sumSq = 0;
            for (int d = 0; d < dim; d++) sumSq += (double)row[d] * row[d];
            if (sumSq <= 1e-12) continue;
            float inv = (float)(1.0 / Math.Sqrt(sumSq));
            for (int d = 0; d < dim; d++) row[d] *= inv;
        }
    }

    // Power iteration for the dominant principal direction of the current rows.
    private static float[]? DominantDirection(WordVectors vectors, int n, int dim, int seed)
    {
        var rng = new Random(seed);
        var v = new float[dim];
        for (int d = 0; d < dim; d++) v[d] = (float)(rng.NextDouble() * 2 - 1);
        if (!NormalizeInPlace(v)) return null;

        var next = new float[dim];
        for (int iter = 0; iter < 50; iter++)
        {
            Array.Clear(next);
            for (int i = 0; i < n; i++)
            {
                var row = vectors.RawVector(i);
                float s = 0f;
                for (int d = 0; d < dim; d++) s += row[d] * v[d];
                for (int d = 0; d < dim; d++) next[d] += s * row[d];
            }
            if (!NormalizeInPlace(next)) return null;

            float agreement = 0f;
            for (int d = 0; d < dim; d++) agreement += next[d] * v[d];
            (v, next) = (next, v);
            if (Math.Abs(agreement) > 1f - 1e-9f) break; // converged
        }
        return v;
    }

    private static bool NormalizeInPlace(float[] v)
    {
        double sumSq = 0;
        foreach (var x in v) sumSq += (double)x * x;
        if (sumSq <= 1e-12) return false;
        float inv = (float)(1.0 / Math.Sqrt(sumSq));
        for (int i = 0; i < v.Length; i++) v[i] *= inv;
        return true;
    }
}
