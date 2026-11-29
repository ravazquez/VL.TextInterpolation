using System.Globalization;
using System.Text;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Ordinal: closeness by position in an order of characters (docs/DESIGN.md §2) — how far apart
/// two characters sit in a language's alphabet, the ASCII table, the Unicode table, or any
/// sequence you give. Every character's position along its order is its coordinate, so a journey
/// runs along the order (c → d → e …) and MaxSteps says how many steps it takes, evenly spaced:
/// one per character (a → b → c … → z), or five of five letters (a → f → k → p → u → z). Created
/// by naming the order: <see cref="Alphabet"/>, <see cref="Ascii"/>, <see cref="Unicode"/>,
/// <see cref="Sequence"/>. A character outside the order has no position: it does not travel
/// along the order but turns into its target in one jump, and is only ever identical to itself
/// or far from everything else.
/// <para>
/// An order that wraps is a wheel, like a split-flap drum or a clock face: a journey only goes
/// forward, past the order's end and round to its start, one character a step. Along the drum
/// " ABC…XYZ0123456789:", T → B goes T, U, …, Z, 0, …, 9, :, space, A, B, and 1 → 0 takes nearly
/// a full turn. Distance is then how far ahead the other character lies, so B is one step from A
/// and A is all the way round from B.
/// </para>
/// </summary>
public sealed class Ordinal : ICoordinateSpace
{
    private readonly string[] _order;                  // position → character
    private readonly Dictionary<string, int> _positions; // character → position
    private readonly bool _caseless;                   // alphabets: upper and lower case share a position
    private readonly bool _wraps;                      // a wheel: journeys only go forward, round past the end
    private readonly string[] _elements;               // every character with a position, both cases for an alphabet
    private readonly float[][] _coordinates;           // parallel to _elements

    // An alphabet's capitals sit at their letter's position, a hair to one side: a journey that
    // starts and ends in capitals runs along the capitals, one that changes case changes it halfway.
    private const float CapitalSide = 0.01f;

    private Ordinal(string name, IReadOnlyList<string> order, bool caseless, bool wraps)
    {
        Name = wraps ? name.TrimEnd(')') + ", wraps)" : name;
        _caseless = caseless;
        _wraps = wraps;
        _order = order.ToArray();
        _positions = new Dictionary<string, int>(_order.Length, StringComparer.Ordinal);
        for (int i = 0; i < _order.Length; i++)
            if (!_positions.TryAdd(_order[i], i))
                throw new ArgumentException($"'{_order[i]}' appears twice in the order.");

        var elements = new List<string>(_order);
        if (caseless)
            elements.AddRange(_order.Select(c => c.ToUpperInvariant()).Where(c => !_positions.ContainsKey(c)).Distinct());
        _elements = elements.ToArray();
        _coordinates = _elements.Select(e => Coordinate(PositionOf(e), Capital(e))).ToArray();
    }

    /// <summary>
    /// A language's alphabet (en, es, de, fr, it, ru, pt): its own letters in alphabetical order,
    /// each marked letter right after the letter it marks (ñ after n, ä after a). Upper and lower
    /// case share a position: a journey keeps the case it starts and ends with, and one that changes
    /// case changes it halfway (c → d → e → f → g → H → I → J → K).
    /// </summary>
    /// <param name="language">The language whose alphabet it is.</param>
    /// <param name="wraps">Whether the alphabet is a wheel: journeys only go forward, from z round to a.</param>
    public static Ordinal Alphabet(string language, bool wraps = false)
        => new($"Ordinal (alphabet: {language})", TextElements(Alphabets.Of(language)), caseless: true, wraps);

    /// <summary>The printable ASCII table, space to tilde — the classic character-cycling effect.</summary>
    /// <param name="wraps">Whether the table is a wheel: journeys only go forward, from ~ round to space.</param>
    public static Ordinal Ascii(bool wraps = false) => new("Ordinal (ASCII)", Range(' ', '~'), caseless: false, wraps);

    /// <summary>The Unicode table from <paramref name="from"/> to <paramref name="to"/> (inclusive), in code order.</summary>
    /// <param name="from">The first character.</param>
    /// <param name="to">The last character.</param>
    /// <param name="wraps">Whether the range is a wheel: journeys only go forward, from its last character round to its first.</param>
    public static Ordinal Unicode(char from, char to, bool wraps = false)
    {
        if (to < from) (from, to) = (to, from);
        return new($"Ordinal (Unicode U+{(int)from:X4}–U+{(int)to:X4})", Range(from, to), caseless: false, wraps);
    }

    /// <summary>Any order you give, as the characters of one string (e.g. a split-flap drum: " ABC…XYZ0123456789").</summary>
    /// <param name="characters">The characters, in their order.</param>
    /// <param name="wraps">Whether the order is a wheel, like a split-flap drum: journeys only go forward, from its last character round to its first.</param>
    public static Ordinal Sequence(string characters, bool wraps = false)
    {
        var order = TextElements(characters ?? string.Empty);
        if (order.Count == 0)
            throw new ArgumentException("A sequence needs at least one character.", nameof(characters));
        return new("Ordinal (sequence)", order, caseless: false, wraps);
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <summary>Whether the order is a wheel: journeys only go forward, round past its end.</summary>
    public bool Wraps => _wraps;

    /// <summary>How many characters the order holds.</summary>
    internal int Count => _order.Length;

    /// <summary>The distance between two neighboring characters of the order.</summary>
    internal float OneCharacter => _order.Length < 2 ? 1f : 1f / (_order.Length - 1);

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Character;

    // ── ICoordinateSpace: a character's coordinate is its position along the order ──

    /// <inheritdoc />
    public int Dimensions => _caseless ? 2 : 1;

    /// <inheritdoc />
    public IReadOnlyList<string> Elements => _elements;

    /// <inheritdoc />
    public IReadOnlyList<float[]> CoordinatesOf(string element)
    {
        // A wheel has no straight line from one character to another that only goes forward:
        // its journeys walk, one character ahead at a time.
        int position = PositionOf(element);
        return position < 0 || _wraps ? Array.Empty<float[]>() : new[] { Coordinate(position, Capital(element)) };
    }

    /// <inheritdoc />
    public float[] CoordinateAt(int index) => _coordinates[index];

    private float[] Coordinate(int position, bool capital)
    {
        float along = _order.Length < 2 ? 0f : position / (float)(_order.Length - 1);
        return _caseless ? new[] { along, capital ? CapitalSide : 0f } : new[] { along };
    }

    private bool Capital(string element) => _caseless && element != element.ToLowerInvariant();

    /// <inheritdoc />
    public float Distance(string a, string b)
    {
        int positionA = PositionOf(a), positionB = PositionOf(b);
        if (positionA < 0 || positionB < 0)
            return string.Equals(a, b, _caseless ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) ? 0f : 1f;
        if (_order.Length < 2) return 0f;
        int apart = _wraps
            ? (positionB - positionA + _order.Length) % _order.Length // how far ahead b lies, round the wheel
            : Math.Abs(positionA - positionB);
        return apart / (float)(_order.Length - 1);
    }

    /// <inheritdoc />
    public IEnumerable<string> Propose(string element, int count)
    {
        int position = PositionOf(element);
        if (position < 0) yield break;

        bool upper = Capital(element);
        if (_wraps)
        {
            // Only the characters ahead, round past the end.
            for (int step = 1; step <= Math.Min(count, _order.Length - 1); step++)
                yield return Cased(_order[(position + step) % _order.Length], upper);
            yield break;
        }

        int proposed = 0;
        for (int step = 1; proposed < count && (position - step >= 0 || position + step < _order.Length); step++)
        {
            if (position + step < _order.Length) { yield return Cased(_order[position + step], upper); proposed++; }
            if (proposed < count && position - step >= 0) { yield return Cased(_order[position - step], upper); proposed++; }
        }
    }

    private int PositionOf(string element)
    {
        if (string.IsNullOrEmpty(element)) return -1;
        var key = element.Normalize(NormalizationForm.FormC);
        if (_caseless) key = key.ToLowerInvariant();
        return _positions.TryGetValue(key, out var position) ? position : -1;
    }

    private static string Cased(string character, bool upper) => upper ? character.ToUpperInvariant() : character;

    private static List<string> Range(char from, char to)
        => Enumerable.Range(from, to - from + 1)
            .Where(code => !char.IsSurrogate((char)code)) // half a character is not a character
            .Select(code => ((char)code).ToString())
            .ToList();

    private static List<string> TextElements(string text)
    {
        var elements = new List<string>(text.Length);
        var enumerator = StringInfo.GetTextElementEnumerator(text.Normalize(NormalizationForm.FormC));
        while (enumerator.MoveNext())
            elements.Add((string)enumerator.Current);
        return elements;
    }
}
