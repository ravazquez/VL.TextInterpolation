namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The register dial: prefers common words (plain register) or, flipped, rare words (arcane
/// register) — DESIGN §4's "prefer-common" affinity, built on a frequency-ranked word list.
/// Rarity is log-scaled rank (0 = the most common word, 1 = the rarest / unknown), so the
/// penalty spreads usefully across a Zipf distribution instead of crushing everything past
/// the first few hundred words. Stack it weighted like any affinity; the weight is how hard
/// the register pulls. Words not on the list count as maximally rare.
/// </summary>
public sealed class FrequencyAffinity : IAffinity
{
    private readonly Dictionary<string, float> _rarity;
    private readonly bool _preferRare;

    /// <summary>
    /// Creates the affinity from words in frequency order (most common first).
    /// </summary>
    /// <param name="wordsByRank">Words ordered by descending frequency (e.g. a hermitdave list's words).</param>
    /// <param name="preferRare">False (default) = penalise rare words (plain register); true = penalise common ones (arcane register).</param>
    public FrequencyAffinity(IReadOnlyList<string> wordsByRank, bool preferRare = false)
    {
        ArgumentNullException.ThrowIfNull(wordsByRank);
        _preferRare = preferRare;
        _rarity = new Dictionary<string, float>(wordsByRank.Count, StringComparer.OrdinalIgnoreCase);

        double logCount = Math.Log(1.0 + Math.Max(1, wordsByRank.Count));
        for (int rank = 0; rank < wordsByRank.Count; rank++)
            _rarity.TryAdd(wordsByRank[rank], (float)(Math.Log(1.0 + rank) / logCount));
    }

    /// <summary>
    /// Loads a frequency-ranked list in the hermitdave/FrequencyWords format
    /// (<c>word count</c> per line, most frequent first — the same files PackBuilder curates
    /// with; see docs/DATA.md).
    /// </summary>
    public static FrequencyAffinity Load(string path, bool preferRare = false)
    {
        var words = new List<string>();
        foreach (var line in File.ReadLines(path))
        {
            var end = line.IndexOf(' ');
            var word = (end > 0 ? line[..end] : line).Trim();
            if (word.Length > 0) words.Add(word);
        }
        return new FrequencyAffinity(words, preferRare);
    }

    /// <inheritdoc />
    public string Name => _preferRare ? "Frequency (prefer rare)" : "Frequency (prefer common)";

    /// <inheritdoc />
    public float Penalty(string candidate)
    {
        float rarity = _rarity.TryGetValue(candidate, out var r) ? r : 1f;
        return _preferRare ? 1f - rarity : rarity;
    }
}
