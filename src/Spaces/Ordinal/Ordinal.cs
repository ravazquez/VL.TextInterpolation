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
/// </summary>
public sealed class Ordinal : ICoordinateSpace
{
    private readonly string[] _order;                  // position → character
    private readonly Dictionary<string, int> _positions; // character → position
    private readonly bool _caseless;                   // alphabets: upper and lower case share a position
    private readonly string[] _elements;               // every character with a position, both cases for an alphabet
    private readonly float[][] _coordinates;           // parallel to _elements

    // An alphabet's capitals sit at their letter's position, a hair to one side: a journey that
    // starts and ends in capitals runs along the capitals, one that changes case changes it halfway.
    private const float CapitalSide = 0.01f;

    private Ordinal(string name, IReadOnlyList<string> order, bool caseless)
    {
        Name = name;
        _caseless = caseless;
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
    public static Ordinal Alphabet(string language)
        => new($"Ordinal (alphabet: {language})", TextElements(Alphabets.Of(language)), caseless: true);

    /// <summary>The printable ASCII table, space to tilde — the classic character-cycling effect.</summary>
    public static Ordinal Ascii() => new("Ordinal (ASCII)", Range(' ', '~'), caseless: false);

    /// <summary>The Unicode table from <paramref name="from"/> to <paramref name="to"/> (inclusive), in code order.</summary>
    public static Ordinal Unicode(char from, char to)
    {
        if (to < from) (from, to) = (to, from);
        return new($"Ordinal (Unicode U+{(int)from:X4}–U+{(int)to:X4})", Range(from, to), caseless: false);
    }

    /// <summary>Any order you give, as the characters of one string (e.g. a split-flap drum: " ABC…XYZ0123456789").</summary>
    public static Ordinal Sequence(string characters)
    {
        var order = TextElements(characters ?? string.Empty);
        if (order.Count == 0)
            throw new ArgumentException("A sequence needs at least one character.", nameof(characters));
        return new("Ordinal (sequence)", order, caseless: false);
    }

    /// <inheritdoc />
    public string Name { get; }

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
        int position = PositionOf(element);
        return position < 0 ? Array.Empty<float[]>() : new[] { Coordinate(position, Capital(element)) };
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
        return _order.Length < 2 ? 0f : Math.Abs(positionA - positionB) / (float)(_order.Length - 1);
    }

    /// <inheritdoc />
    public IEnumerable<string> Propose(string element, int count)
    {
        int position = PositionOf(element);
        if (position < 0) yield break;

        bool upper = Capital(element);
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
