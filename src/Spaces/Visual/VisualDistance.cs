using System.Globalization;
using System.Text;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// How alike two characters LOOK: the letter-level rule behind <see cref="Visual"/>, for every
/// supported language. Three layers, case-insensitive and symmetric (0 = look identical … 1 =
/// unrelated shapes):
/// <list type="bullet">
/// <item>a letter with a mark looks almost like its base letter (é ≈ e, ñ ≈ n, ё ≈ е, й ≈ и);</item>
/// <item>script twins look the same (Cyrillic а е о р с у х к ≈ Latin a e o p c y x k);</item>
/// <item>a curated table of look-alike shapes (o↔0, l↔1, b↔d, ш↔щ, п↔n, з↔3…), inspired by
/// Unicode's confusables list.</item>
/// </list>
/// Comparing letters rendered in a font is a possible later upgrade.
/// </summary>
internal static class VisualDistance
{
    private const float Twin = 0.05f;   // different characters drawn alike (Cyrillic а / Latin a)
    private const float Marked = 0.15f; // the same letter with a different mark (é / e, ё / е)

    // Cyrillic letters that are drawn exactly like a Latin letter.
    private static readonly Dictionary<char, char> LatinTwin = new()
    {
        ['а'] = 'a', ['е'] = 'e', ['о'] = 'o', ['р'] = 'p', ['с'] = 'c',
        ['у'] = 'y', ['х'] = 'x', ['к'] = 'k', ['і'] = 'i', ['ј'] = 'j',
    };

    private static readonly Dictionary<(char, char), float> Pairs = Build();

    /// <summary>Visual distance between two characters: 0 = look identical, 1 = unrelated shapes.</summary>
    public static float Between(char a, char b)
    {
        char la = char.ToLowerInvariant(a), lb = char.ToLowerInvariant(b);
        if (la == lb) return 0f;

        char baseA = BaseLetter(la), baseB = BaseLetter(lb);
        bool marksDiffer = baseA != la || baseB != lb;
        char shapeA = Shape(baseA), shapeB = Shape(baseB);

        if (shapeA == shapeB)
            return marksDiffer ? Marked : Twin;

        var key = shapeA < shapeB ? (shapeA, shapeB) : (shapeB, shapeA);
        return Pairs.TryGetValue(key, out var distance) ? distance : 1f;
    }

    // é → e, ñ → n, ё → е, й → и: the letter without its marks (letters that are not a base plus
    // marks, such as ß, æ and œ, stay themselves).
    private static char BaseLetter(char c)
    {
        var decomposed = c.ToString().Normalize(NormalizationForm.FormD);
        if (decomposed.Length < 2) return c;
        for (int i = 1; i < decomposed.Length; i++)
            if (CharUnicodeInfo.GetUnicodeCategory(decomposed[i]) != UnicodeCategory.NonSpacingMark)
                return c;
        return decomposed[0];
    }

    private static char Shape(char c) => LatinTwin.TryGetValue(c, out var twin) ? twin : c;

    private static Dictionary<(char, char), float> Build()
    {
        var pairs = new Dictionary<(char, char), float>();
        void Add(char x, char y, float d)
        {
            x = Shape(x); y = Shape(y); // pairs are kept between shapes, so twins share them
            pairs[x < y ? (x, y) : (y, x)] = d;
        }

        // round / oval
        Add('o', '0', 0.10f); Add('o', 'c', 0.30f); Add('o', 'e', 0.30f);
        Add('o', 'a', 0.40f); Add('c', 'e', 0.25f); Add('o', 'q', 0.35f); Add('a', 'e', 0.40f);
        // vertical strokes
        Add('l', '1', 0.10f); Add('l', 'i', 0.25f); Add('i', '1', 0.30f);
        Add('l', 'j', 0.35f); Add('i', 'j', 0.20f); Add('l', 't', 0.40f); Add('l', '|', 0.10f);
        // bowls + stems (rotations / reflections)
        Add('b', 'd', 0.30f); Add('b', 'p', 0.30f); Add('d', 'q', 0.30f); Add('p', 'q', 0.20f);
        Add('b', 'q', 0.40f); Add('d', 'p', 0.40f); Add('b', 'h', 0.35f); Add('g', 'q', 0.35f); Add('g', '9', 0.30f);
        // arches / humps
        Add('n', 'm', 0.30f); Add('n', 'h', 0.30f); Add('n', 'r', 0.35f);
        Add('m', 'w', 0.40f); Add('u', 'n', 0.30f);
        // open bottoms
        Add('u', 'v', 0.25f); Add('v', 'w', 0.30f); Add('v', 'y', 0.30f); Add('u', 'w', 0.40f); Add('y', 'g', 0.40f);
        // zigzag / digit look-alikes
        Add('s', '5', 0.30f); Add('s', 'z', 0.35f); Add('z', '2', 0.30f); Add('g', '6', 0.40f); Add('t', '7', 0.45f);
        // misc
        Add('f', 't', 0.35f); Add('k', 'x', 0.45f);
        // letters that are not a base plus marks
        Add('ß', 'b', 0.40f); Add('æ', 'a', 0.40f); Add('œ', 'o', 0.40f);

        // Cyrillic shapes without a Latin twin, against each other and against Latin
        Add('ш', 'щ', 0.20f); Add('ц', 'щ', 0.35f); Add('ц', 'u', 0.35f); Add('ш', 'w', 0.35f);
        Add('и', 'н', 0.35f); Add('п', 'н', 0.35f); Add('п', 'л', 0.40f); Add('п', 'n', 0.25f);
        Add('и', 'u', 0.40f); Add('н', 'h', 0.40f); Add('г', 'r', 0.30f); Add('т', 't', 0.40f);
        Add('м', 'm', 0.35f); Add('в', 'b', 0.40f); Add('б', 'в', 0.40f); Add('б', '6', 0.20f);
        Add('ь', 'ъ', 0.25f); Add('ь', 'ы', 0.35f); Add('ъ', 'ы', 0.40f); Add('ь', 'b', 0.35f);
        Add('з', '3', 0.20f); Add('з', 'э', 0.40f); Add('э', 'е', 0.40f); Add('ч', '4', 0.35f);
        Add('ж', 'х', 0.40f); Add('я', 'r', 0.45f); Add('л', 'n', 0.45f);

        return pairs;
    }
}
