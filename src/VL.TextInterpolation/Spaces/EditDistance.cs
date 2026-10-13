namespace VL.TextInterpolation.Spaces;

/// <summary>
/// The distance shared by <see cref="Orthographic"/> and <see cref="Visual"/>: how many letter
/// edits (replace, insert, delete) turn one word into another — a weighted Levenshtein distance.
/// Inserting or deleting a letter always costs 1; what replacing one letter with another costs
/// is the space's own rule (always 1 for spelling, cheap for look-alike letters). Normalized by
/// the longer word: 0 = identical, 1 = nothing in common.
/// </summary>
internal sealed class EditDistance
{
    private readonly Func<char, char, float> _substitutionCost;

    /// <param name="substitutionCost">Cost of replacing one letter with another: 0 = same, 1 = unrelated.</param>
    public EditDistance(Func<char, char, float> substitutionCost) => _substitutionCost = substitutionCost;

    public float Between(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return 0f;
        int max = Math.Max(a.Length, b.Length);
        return max == 0 ? 0f : Edits(a, b) / max;
    }

    private float Edits(string a, string b)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;

        var previous = new float[b.Length + 1];
        var current = new float[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) previous[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                float substitute = previous[j - 1] + _substitutionCost(a[i - 1], b[j - 1]);
                float delete = previous[j] + 1f;
                float insert = current[j - 1] + 1f;
                current[j] = Math.Min(substitute, Math.Min(delete, insert));
            }
            (previous, current) = (current, previous);
        }
        return previous[b.Length];
    }
}
