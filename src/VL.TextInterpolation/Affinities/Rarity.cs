using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Affinities;

/// <summary>
/// Rarity: prefers words of a certain rarity — the register dial (docs/DESIGN.md §4).
/// <see cref="Value"/> is the rarity it likes best: 0 = everyday words, 1 = the rarest. A word's
/// rarity comes from frequency lists (most common word first), log-scaled by rank so it spreads
/// usefully across a Zipf distribution: 0 = the most common word, 1 = the rarest; a word on no
/// list counts as rarest. The penalty is how far a word's rarity is from the Value.
/// Several lists — one per language — combine symmetrically: a spelling that appears in several
/// languages is judged by whichever of its rarities fits best, so list order never matters.
/// </summary>
public sealed class Rarity : IAffinity
{
    private readonly Dictionary<string, List<float>> _rarities; // spelling → its rarity in each list

    /// <summary>Creates the affinity from one frequency-ordered word list.</summary>
    /// <param name="wordsByRank">Words, most common first.</param>
    /// <param name="value">The preferred rarity: 0 = everyday words … 1 = the rarest.</param>
    public Rarity(IReadOnlyList<string> wordsByRank, float value = 0f)
        : this(new[] { wordsByRank ?? throw new ArgumentNullException(nameof(wordsByRank)) }, value) { }

    private Rarity(IEnumerable<IReadOnlyList<string>> lists, float value)
    {
        Value = Math.Clamp(value, 0f, 1f);
        _rarities = new Dictionary<string, List<float>>(StringComparer.OrdinalIgnoreCase);
        foreach (var words in lists)
        {
            double logCount = Math.Log(1.0 + Math.Max(1, words.Count));
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int rank = 0; rank < words.Count; rank++)
            {
                if (!seen.Add(words[rank])) continue; // a list ranks each word once
                if (!_rarities.TryGetValue(words[rank], out var rarities))
                    _rarities[words[rank]] = rarities = new List<float>(1);
                rarities.Add((float)(Math.Log(1.0 + rank) / logCount));
            }
        }
    }

    /// <summary>
    /// Loads frequency lists — one per language, each a text file of <c>word count</c> lines,
    /// most common first (the hermitdave/FrequencyWords format; see docs/DATA.md) — combined
    /// symmetrically into one affinity.
    /// </summary>
    public static Rarity Load(IReadOnlyList<VLPath> files, float value = 0f)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0)
            throw new ArgumentException("At least one frequency list is required.", nameof(files));

        var lists = new List<IReadOnlyList<string>>(files.Count);
        foreach (var file in files)
        {
            var path = file.ToString();
            if (!File.Exists(path))
                throw new FileNotFoundException($"Frequency list not found: {path} (see docs/DATA.md).", path);
            var words = new List<string>();
            foreach (var line in File.ReadLines(path))
            {
                var end = line.IndexOf(' ');
                var word = (end > 0 ? line[..end] : line).Trim();
                if (word.Length > 0) words.Add(word);
            }
            lists.Add(words);
        }
        return new Rarity(lists, value);
    }

    /// <summary>The preferred rarity: 0 = everyday words … 1 = the rarest.</summary>
    public float Value { get; }

    /// <inheritdoc />
    public string Name => $"Rarity ({Value:0.##})";

    /// <inheritdoc />
    public float Penalty(string candidate)
    {
        if (!_rarities.TryGetValue(candidate ?? string.Empty, out var rarities))
            return 1f - Value; // on no list: as rare as it gets
        float best = float.PositiveInfinity;
        foreach (var rarity in rarities)
            best = Math.Min(best, Math.Abs(rarity - Value));
        return best;
    }
}
