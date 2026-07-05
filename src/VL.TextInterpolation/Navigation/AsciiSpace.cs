namespace VL.TextInterpolation.Navigation;

/// <summary>
/// A character space laid out by ASCII codepoint (docs/DESIGN.md §2): characters are
/// neighbours when their codes are adjacent, and distance grows with code separation.
/// Navigating it cycles a character through the code range — the classic ASCII effect.
/// </summary>
public sealed class AsciiSpace : ISpace
{
    private readonly int _start;
    private readonly int _end;

    /// <summary>Creates an ASCII space over a code range (default printable ASCII, space..tilde).</summary>
    public AsciiSpace(char rangeStart = ' ', char rangeEnd = '~')
    {
        _start = Math.Min(rangeStart, rangeEnd);
        _end = Math.Max(rangeStart, rangeEnd);
    }

    /// <inheritdoc />
    public string Name => "Ascii";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Character;

    /// <inheritdoc />
    public float Distance(string a, string b)
    {
        int range = _end - _start;
        if (range <= 0) return string.Equals(a, b, StringComparison.Ordinal) ? 0f : 1f;

        // Characters outside the range have no position in this layout: identical reads 0,
        // anything else is far — never "same" just because both clamp to the same boundary.
        int ca = CodeOf(a), cb = CodeOf(b);
        if (ca < _start || ca > _end || cb < _start || cb > _end)
            return string.Equals(a, b, StringComparison.Ordinal) ? 0f : 1f;

        return Math.Abs(ca - cb) / (float)range;
    }

    /// <inheritdoc />
    public IEnumerable<string> Propose(string element, int count)
    {
        int v = Clamp(element);
        int yielded = 0;
        for (int d = 1; yielded < count && (v - d >= _start || v + d <= _end); d++)
        {
            if (v + d <= _end) { yield return ((char)(v + d)).ToString(); yielded++; }
            if (yielded < count && v - d >= _start) { yield return ((char)(v - d)).ToString(); yielded++; }
        }
    }

    private int Clamp(string s) => Math.Clamp(CodeOf(s), _start, _end);

    private int CodeOf(string s) => s.Length > 0 ? s[0] : _start;
}
