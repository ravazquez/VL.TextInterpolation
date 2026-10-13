using System.Globalization;

namespace VL.TextInterpolation.Pairings;

/// <summary>
/// The structural side of pairing (docs/DESIGN.md §7): text is a unit hierarchy —
/// blocks (paragraphs separated by blank lines) → lines → elements. Structure is
/// pairing's job, not the spaces': no space lays out paragraphs, so granularity stays
/// at the element level and the levels above are parsed, paired, and reassembled here.
/// </summary>
internal static class TextStructure
{
    /// <summary>
    /// Parses text into blocks of lines. Line endings are normalized (CRLF/CR → LF);
    /// whitespace-only lines separate blocks and are not themselves content.
    /// </summary>
    public static List<List<string>> Parse(string text)
    {
        var blocks = new List<List<string>>();
        if (string.IsNullOrEmpty(text)) return blocks;

        var current = new List<string>();
        foreach (var line in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                if (current.Count > 0) { blocks.Add(current); current = new List<string>(); }
            }
            else
            {
                current.Add(line);
            }
        }
        if (current.Count > 0) blocks.Add(current);
        return blocks;
    }

    /// <summary>
    /// Similarity cost for pairing structural units (blocks, lines): normalized edit
    /// distance over the first <paramref name="cap"/> characters — cheap, and plenty to
    /// decide which lines correspond. 0 = identical, 1 = unrelated.
    /// </summary>
    public static float NormalizedEditDistance(string a, string b, int cap = 256)
    {
        if (a.Length > cap) a = a[..cap];
        if (b.Length > cap) b = b[..cap];
        int m = a.Length, n = b.Length;
        if (m == 0 || n == 0) return m == n ? 0f : 1f;

        var prev = new int[n + 1];
        var row = new int[n + 1];
        for (int j = 0; j <= n; j++) prev[j] = j;
        for (int i = 1; i <= m; i++)
        {
            row[0] = i;
            for (int j = 1; j <= n; j++)
            {
                int sub = prev[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                row[j] = Math.Min(sub, Math.Min(prev[j] + 1, row[j - 1] + 1));
            }
            (prev, row) = (row, prev);
        }
        return prev[n] / (float)Math.Max(m, n);
    }

    /// <summary>
    /// Splits a token into its element and the decoration around it (leading, trailing)
    /// (docs/DESIGN.md §7): punctuation is not an element — no space can lay it out — it is
    /// typography riding on a unit. The element is what journeys; word-internal marks
    /// (apostrophes, hyphens, combining marks) stay inside the element. A token that is all
    /// decoration (an em-dash, an emoji) is its own element.
    /// </summary>
    public static (string Prefix, string Element, string Suffix) SplitDecoration(string token)
    {
        int start = 0;
        while (start < token.Length && !IsElement(token, start))
            start += char.IsSurrogatePair(token, start) ? 2 : 1;

        if (start >= token.Length)
            return (string.Empty, token, string.Empty); // all decoration → journeys whole

        int end = token.Length;
        while (end > start)
        {
            int at = end - 1 > start && char.IsSurrogatePair(token, end - 2) ? end - 2 : end - 1;
            if (IsElement(token, at)) break;
            end = at;
        }

        return (token[..start], token[start..end], token[end..]);
    }

    private static bool IsElement(string s, int index)
    {
        if (char.IsLetterOrDigit(s, index)) return true;
        // Combining marks belong to the letter before them, never to the decoration.
        var category = CharUnicodeInfo.GetUnicodeCategory(s, index);
        return category is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
    }
}
