namespace VL.TextInterpolation.Pairings;

/// <summary>
/// The ordered alignment every built-in pairing runs on (a Needleman–Wunsch alignment): units
/// keep their order; each source unit either pairs with a target unit or is left unpaired (it
/// disappears), each target unit likewise (it appears) — whichever costs least in total.
/// </summary>
internal static class Alignment
{
    /// <param name="source">The source units, in order.</param>
    /// <param name="target">The target units, in order.</param>
    /// <param name="pairCost">Cost of pairing two units: 0 = identical.</param>
    /// <param name="unpairedCost">Cost of leaving one unit unpaired.</param>
    public static IReadOnlyList<Pair> Pair(IReadOnlyList<string> source, IReadOnlyList<string> target,
        Func<string, string, double> pairCost, double unpairedCost)
    {
        int m = source.Count, n = target.Count;
        var pairCosts = new double[m, n];
        for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
                pairCosts[i, j] = pairCost(source[i], target[j]);

        var cost = new double[m + 1, n + 1];
        for (int i = 1; i <= m; i++) cost[i, 0] = i * unpairedCost;
        for (int j = 1; j <= n; j++) cost[0, j] = j * unpairedCost;
        for (int i = 1; i <= m; i++)
            for (int j = 1; j <= n; j++)
                cost[i, j] = Math.Min(cost[i - 1, j - 1] + pairCosts[i - 1, j - 1],
                             Math.Min(cost[i - 1, j], cost[i, j - 1]) + unpairedCost);

        // Traceback, preferring to pair: units pair up rather than disappear and appear
        // whenever that costs the same.
        var pairs = new List<Pair>(Math.Max(m, n));
        int x = m, y = n;
        while (x > 0 || y > 0)
        {
            if (x > 0 && y > 0 && Same(cost[x, y], cost[x - 1, y - 1] + pairCosts[x - 1, y - 1]))
            {
                pairs.Add(new Pair(source[x - 1], target[y - 1], x - 1, y - 1));
                x--; y--;
            }
            else if (x > 0 && Same(cost[x, y], cost[x - 1, y] + unpairedCost))
            {
                pairs.Add(new Pair(source[x - 1], null, x - 1, -1)); // disappears
                x--;
            }
            else
            {
                pairs.Add(new Pair(null, target[y - 1], -1, y - 1)); // appears
                y--;
            }
        }
        pairs.Reverse();
        return pairs;
    }

    /// <summary>The cost of pairing two units when only identical units match: 0 if identical, else 0.8.</summary>
    public static double Identity(string a, string b) => string.Equals(a, b, StringComparison.Ordinal) ? 0 : 0.8;

    private static bool Same(double a, double b) => Math.Abs(a - b) <= 1e-9 * Math.Max(1, Math.Abs(a));
}
