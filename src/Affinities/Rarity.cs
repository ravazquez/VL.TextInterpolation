using VL.TextInterpolation.Packs;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Affinities;

/// <summary>
/// Rarity: prefers words of a certain rarity — the register dial (docs/DESIGN.md §4).
/// <see cref="Value"/> is the rarity it likes best: 0 = everyday words, 1 = the rarest. A word's
/// rarity comes from its language's rarity pack (most common word first), log-scaled by rank so
/// it spreads usefully across a Zipf distribution: 0 = the most common word, 1 = the rarest; a
/// word in no loaded pack counts as rarest. The penalty is how far a word's rarity is from the
/// Value. Packs — one per language — combine symmetrically: a spelling ranked in several
/// languages is judged by whichever of its rarities fits best, so load order never matters.
/// </summary>
public sealed class Rarity : IAffinity
{
    private readonly Dictionary<string, List<float>> _rarities; // spelling → its rarity in each language

    private Rarity(IReadOnlyDictionary<string, List<string>> wordsByLanguage, float value)
    {
        Value = Math.Clamp(value, 0f, 1f);
        _rarities = new Dictionary<string, List<float>>(StringComparer.OrdinalIgnoreCase);
        foreach (var words in wordsByLanguage.Values)
        {
            double logCount = Math.Log(1.0 + Math.Max(1, words.Count));
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int rank = 0; rank < words.Count; rank++)
            {
                if (!seen.Add(words[rank])) continue; // a language ranks each word once
                if (!_rarities.TryGetValue(words[rank], out var rarities))
                    _rarities[words[rank]] = rarities = new List<float>(1);
                rarities.Add((float)(Math.Log(1.0 + rank) / logCount));
            }
        }
    }

    /// <summary>
    /// THE one Load: one or more rarity packs (one per language — e.g. <c>en.txt</c>,
    /// <c>es.txt</c>, built by PackBuilder; see docs/DATA.md) combined symmetrically into one
    /// affinity. A folder stands for every pack in it. The optional <paramref name="languages"/>
    /// selection narrows what was loaded; empty = all. A language loaded twice is refused.
    /// </summary>
    /// <param name="paths">The rarity packs, one per language (e.g. en.txt, es.txt), or a folder holding them.</param>
    /// <param name="value">The rarity it likes best: 0 = everyday words, 1 = the rarest.</param>
    /// <param name="languages">Which of the loaded languages to keep; empty = all.</param>
    public static Rarity Load(IReadOnlyList<VLPath> paths, float value = 0f, IReadOnlyList<string>? languages = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (paths.Count == 0)
            throw new ArgumentException("At least one rarity pack is required.", nameof(paths));

        paths = PackFiles.Expand(paths, ".txt");
        var allowed = languages is { Count: > 0 } ? new HashSet<string>(languages, StringComparer.OrdinalIgnoreCase) : null;
        var wordsByLanguage = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var packOf = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); // language → the pack that ranks it
        for (int pack = 0; pack < paths.Count; pack++)
        {
            var path = paths[pack].ToString();
            if (!File.Exists(path))
                throw new FileNotFoundException($"Rarity pack not found: {path} (see docs/DATA.md).", path);
            foreach (var (word, language) in RarityPack.Load(path))
            {
                if (allowed is not null && !allowed.Contains(language)) continue;
                if (packOf.TryGetValue(language, out var first) && first != pack)
                    throw new InvalidDataException($"'{language}' is ranked in more than one of the loaded rarity packs — load each language once.");
                packOf[language] = pack;
                if (!wordsByLanguage.TryGetValue(language, out var words))
                    wordsByLanguage[language] = words = new List<string>();
                words.Add(word);
            }
        }
        return new Rarity(wordsByLanguage, value);
    }

    /// <summary>The preferred rarity: 0 = everyday words … 1 = the rarest.</summary>
    public float Value { get; }

    /// <inheritdoc />
    public string Name => $"Rarity ({Value:0.##})";

    /// <inheritdoc />
    public float Penalty(string candidate, IReadOnlyList<string> languages)
    {
        if (!_rarities.TryGetValue(candidate ?? string.Empty, out var rarities))
            return 1f - Value; // in no loaded pack: as rare as it gets
        float best = float.PositiveInfinity;
        foreach (var rarity in rarities)
            best = Math.Min(best, Math.Abs(rarity - Value));
        return best;
    }
}
