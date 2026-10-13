namespace VL.TextInterpolation.Pairings;

/// <summary>
/// Ordered pairing: keeps sequence order (a Needleman–Wunsch alignment), turning count
/// mismatches into appear/disappear tracks (docs/DESIGN.md §7). The default strategy
/// for characters and same-language text. Equal units match for free; differing units
/// in corresponding positions prefer to pair over disappear+appear, unless the
/// substitution cost says otherwise — pass a space's distance to pair by similarity.
/// </summary>
public sealed class Ordered : IPairing
{
    private readonly Func<string, string, float> _substitutionCost;
    private readonly float _gapCost;

    /// <summary>Creates an ordered pairing.</summary>
    /// <param name="substitutionCost">
    /// Cost of pairing two differing units (a substitution). Default: 0 if equal, else 0.8.
    /// Pass a space's <c>Distance</c> to pair by similarity (by sound / meaning / spelling).
    /// </param>
    /// <param name="gapCost">Cost of an appear or a disappear. Default 1.0.</param>
    public Ordered(Func<string, string, float>? substitutionCost = null, float gapCost = 1.0f)
    {
        _substitutionCost = substitutionCost ?? DefaultSubstitutionCost;
        _gapCost = gapCost;
    }

    private static float DefaultSubstitutionCost(string a, string b)
        => string.Equals(a, b, StringComparison.Ordinal) ? 0f : 0.8f;

    /// <inheritdoc />
    public IReadOnlyList<Track> Pair(IReadOnlyList<string> source, IReadOnlyList<string> target)
    {
        int m = source.Count, n = target.Count;
        var cost = new float[m + 1, n + 1];
        for (int i = 1; i <= m; i++) cost[i, 0] = i * _gapCost;
        for (int j = 1; j <= n; j++) cost[0, j] = j * _gapCost;

        for (int i = 1; i <= m; i++)
            for (int j = 1; j <= n; j++)
            {
                float diag = cost[i - 1, j - 1] + _substitutionCost(source[i - 1], target[j - 1]);
                float del = cost[i - 1, j] + _gapCost;   // source unit disappears
                float ins = cost[i, j - 1] + _gapCost;   // target unit appears
                cost[i, j] = Math.Min(diag, Math.Min(del, ins));
            }

        // Traceback, preferring the diagonal (pair) so equal/similar units pair up
        // rather than disappear+appear.
        var tracks = new List<Track>();
        int x = m, y = n;
        while (x > 0 || y > 0)
        {
            if (x > 0 && y > 0 &&
                Approximately(cost[x, y], cost[x - 1, y - 1] + _substitutionCost(source[x - 1], target[y - 1])))
            {
                tracks.Add(new Track(source[x - 1], target[y - 1], x - 1, y - 1));
                x--; y--;
            }
            else if (x > 0 && Approximately(cost[x, y], cost[x - 1, y] + _gapCost))
            {
                tracks.Add(new Track(source[x - 1], null, x - 1, -1)); // disappear
                x--;
            }
            else
            {
                tracks.Add(new Track(null, target[y - 1], -1, y - 1)); // appear
                y--;
            }
        }

        tracks.Reverse();
        return tracks;
    }

    private static bool Approximately(float a, float b) => Math.Abs(a - b) < 1e-5f;
}
