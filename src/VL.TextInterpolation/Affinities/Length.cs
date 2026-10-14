using System.Globalization;

namespace VL.TextInterpolation.Affinities;

/// <summary>
/// Length: prefers words of a certain length (docs/DESIGN.md §4). <see cref="Value"/> is the
/// length it likes best, in letters; a word's penalty is how far its length is from it,
/// relative to the longer of the two (0 = exactly that long, toward 1 = far off). A small Value
/// keeps journeys to short words; a large one favors long words.
/// </summary>
public sealed class Length : IAffinity
{
    /// <summary>Creates the affinity.</summary>
    /// <param name="value">The preferred length in letters (at least 1).</param>
    public Length(int value = 4) => Value = Math.Max(1, value);

    /// <summary>The preferred length, in letters (visible characters).</summary>
    public int Value { get; }

    /// <inheritdoc />
    public string Name => $"Length ({Value})";

    /// <inheritdoc />
    public float Penalty(string candidate, IReadOnlyList<string> languages)
    {
        int length = new StringInfo(candidate ?? string.Empty).LengthInTextElements;
        return Math.Abs(length - Value) / (float)Math.Max(length, Value);
    }
}
