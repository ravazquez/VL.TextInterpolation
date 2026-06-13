namespace VL.TextInterpolation.Navigation;

/// <summary>
/// A character space laid out in alphabet order a–z (docs/DESIGN.md §2): adjacent letters
/// are neighbours, and distance grows with alphabetic separation. Navigating it walks a
/// letter through the alphabet. Non-letters have no neighbours, so they stay put.
/// </summary>
public sealed class AlphabetSpace : ISpace
{
    /// <inheritdoc />
    public string Name => "Alphabet";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Character;

    /// <inheritdoc />
    public float Distance(string a, string b)
    {
        int pa = Position(a), pb = Position(b);
        if (pa < 0 || pb < 0) return string.Equals(a, b, StringComparison.OrdinalIgnoreCase) ? 0f : 1f;
        return Math.Abs(pa - pb) / 25f;
    }

    /// <inheritdoc />
    public IEnumerable<string> Propose(string element, int count)
    {
        int p = Position(element);
        if (p < 0) yield break;

        bool upper = element.Length > 0 && char.IsUpper(element[0]);
        int yielded = 0;
        for (int d = 1; yielded < count && (p - d >= 0 || p + d <= 25); d++)
        {
            if (p + d <= 25) { yield return Letter(p + d, upper); yielded++; }
            if (yielded < count && p - d >= 0) { yield return Letter(p - d, upper); yielded++; }
        }
    }

    private static int Position(string s)
    {
        if (s.Length == 0) return -1;
        char c = char.ToLowerInvariant(s[0]);
        return c >= 'a' && c <= 'z' ? c - 'a' : -1;
    }

    private static string Letter(int position, bool upper)
        => ((char)((upper ? 'A' : 'a') + position)).ToString();
}
