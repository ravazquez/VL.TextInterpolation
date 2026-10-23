using System.Collections.Concurrent;
using VL.TextInterpolation.Navigation;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Semantic: closeness by meaning — semantic similarity via cross-lingual word embeddings
/// (docs/DESIGN.md §11). <see cref="Distance"/> is cosine distance between word vectors and
/// <see cref="Propose"/> returns the nearest words by meaning — so a journey can cross languages
/// by meaning when the embeddings share one space, while a word and its translation are one
/// concept (<see cref="Translates"/>) that a journey never passes twice. Loaded from
/// semantic packs (<see cref="Load"/>; ConceptNet Numberbatch, one pack per language). Siblings:
/// <see cref="Orthographic"/> (spelling), <see cref="Visual"/> (look), <see cref="Phonetic"/> (sound);
/// mixable with all of them. A coordinate space (<see cref="ICoordinateSpace"/>): every word has a
/// coordinate, which is what lets a navigator in <see cref="TravelMode.Gradient"/> follow the
/// straight meaning-line A → B.
/// </summary>
public sealed class Semantic : ICoordinateSpace, ILanguageAware
{
    private const int IndexThreshold = 10_000;

    private readonly WordVectors _vectors;
    private readonly IvfIndex? _index;
    private readonly ConcurrentDictionary<(int Row, string Language), int> _closestIn = new(); // a reading's closest reading in a language
    private Dictionary<string, int[]>? _readingsByLanguage;

    /// <summary>
    /// Creates the space over a word-embedding store. For large vocabularies it builds an
    /// approximate nearest-neighbor index ("preprocess the vocabulary") so per-query Propose stays
    /// fast (interactive); small stores use exact search.
    /// </summary>
    internal Semantic(WordVectors vectors, bool buildIndex = true)
    {
        _vectors = vectors ?? throw new ArgumentNullException(nameof(vectors));
        _index = buildIndex && vectors.Count >= IndexThreshold ? new IvfIndex(vectors) : null;
    }

    /// <summary>Creates the space from a preprocessed pack (vectors + prebuilt index, e.g. from <see cref="SemanticPack.Load(string)"/>).</summary>
    internal Semantic(WordVectors vectors, IvfIndex index)
    {
        _vectors = vectors ?? throw new ArgumentNullException(nameof(vectors));
        _index = index ?? throw new ArgumentNullException(nameof(index));
    }

    /// <summary>
    /// THE one Load: one or more pack files into ONE combined space — one pack per language,
    /// you reference exactly the languages you want, they combine symmetrically (order means
    /// nothing, shared spellings keep every language's reading). The optional
    /// <paramref name="languages"/> selection narrows the loaded set further; null = all.
    /// </summary>
    public static Semantic Load(IReadOnlyList<VLPath> paths, IReadOnlyList<string>? languages = null)
    {
        var data = SemanticPack.Load(paths.Select(p => p.ToString()).ToArray());
        var space = new Semantic(data.Vectors, data.Index);
        return languages is { Count: > 0 } ? space.ForLanguages(languages.ToArray()) : space;
    }

    /// <summary>The underlying embedding store (build time and tests).</summary>
    internal WordVectors Vectors => _vectors;

    /// <summary>
    /// The same meaning-space restricted to the given languages: a new space whose store
    /// contains only those languages' words (same vectors, same quality — a selection, not a
    /// different vocabulary). Selecting which languages a journey engages with is fundamental:
    /// an ["en"] selection gives monolingual journeys, ["es","en"] a two-language crossing —
    /// from one multilingual pack. Journeys cannot leak into unselected languages, because
    /// their words are simply not in the space. Reached through <see cref="Load"/>'s languages.
    /// </summary>
    internal Semantic ForLanguages(params string[] languages)
    {
        ArgumentNullException.ThrowIfNull(languages);
        var allowed = new HashSet<string>(languages, StringComparer.OrdinalIgnoreCase);

        var subset = new WordVectors();
        for (int row = 0; row < _vectors.Count; row++)
        {
            string language = _vectors.LanguageAt(row);
            if (allowed.Contains(language))
                subset.Add(_vectors.WordAt(row), language, (float[])_vectors.RawVector(row).Clone());
        }
        return new Semantic(subset);
    }

    /// <inheritdoc />
    public string Name => "Semantic";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    public float Distance(string a, string b) => _vectors.Distance(a, b);

    /// <inheritdoc />
    /// <remarks>
    /// Word quality (no inflection clutter, no junk) is a DATA property: build the pack with a
    /// lemma-filtered vocabulary (see the PackBuilder tool) rather than filtering here.
    /// </remarks>
    public IEnumerable<string> Propose(string element, int count)
        => (_index is not null ? _index.Nearest(element, count) : _vectors.Nearest(element, count))
            .Select(n => n.Word);

    // ── ICoordinateSpace: the coordinates that enable TravelMode.Gradient ──

    /// <inheritdoc />
    public int Dimensions => _vectors.Dim;

    /// <inheritdoc />
    public IReadOnlyList<string> Elements => _vectors.Words;

    /// <inheritdoc />
    public IReadOnlyList<float[]> CoordinatesOf(string element)
    {
        var rows = _vectors.Rows((element ?? string.Empty).Trim());
        return rows is null ? Array.Empty<float[]>() : rows.Select(_vectors.RawVector).ToArray();
    }

    /// <inheritdoc />
    public float[] CoordinateAt(int index) => _vectors.RawVector(index);

    /// <inheritdoc />
    public IReadOnlyList<string> LanguagesOf(string element)
        => _vectors.LanguagesOf((element ?? string.Empty).Trim());

    // ── Translations: one concept in two languages ──

    // Translations sit closer than this (perro ~ dog 0.02; the farthest measured, burro ~ donkey,
    // 0.12); closeness alone is not enough, though: reina sits 0.06 from king, yet its translation
    // is queen.
    private const float TranslationDistance = 0.13f;

    /// <summary>
    /// Whether two words are one concept in two languages: a reading of each, in different
    /// languages, close together (under 0.13), one being the other's closest word in its language — perro and
    /// dog, burro and donkey, but not reina and king (reina's closest English word is queen).
    /// Synonyms within one language (cat, kitten) never count, however close.
    /// </summary>
    internal bool Translates(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return false;
        var readingsA = _vectors.Rows(a);
        var readingsB = _vectors.Rows(b);
        if (readingsA is null || readingsB is null) return false;
        foreach (int ra in readingsA)
            foreach (int rb in readingsB)
            {
                string languageA = _vectors.LanguageAt(ra), languageB = _vectors.LanguageAt(rb);
                if (string.Equals(languageA, languageB, StringComparison.OrdinalIgnoreCase)) continue;
                float distance = WordVectors.CosineToDistance(WordVectors.Dot(_vectors.RawVector(ra), _vectors.RawVector(rb)));
                if (distance >= TranslationDistance) continue;
                if (ClosestIn(ra, languageB) == rb || ClosestIn(rb, languageA) == ra) return true;
            }
        return false;
    }

    // The reading of the language closest to this reading (exact; computed once per pair asked).
    private int ClosestIn(int reading, string language)
        => _closestIn.GetOrAdd((reading, language), key =>
        {
            var vector = _vectors.RawVector(key.Row);
            int best = -1;
            float bestCosine = float.NegativeInfinity;
            foreach (int row in ReadingsIn(key.Language))
            {
                if (row == key.Row) continue;
                float cosine = WordVectors.Dot(vector, _vectors.RawVector(row));
                if (cosine > bestCosine) { bestCosine = cosine; best = row; }
            }
            return best;
        });

    private int[] ReadingsIn(string language)
    {
        var byLanguage = _readingsByLanguage ??= Enumerable.Range(0, _vectors.Count)
            .GroupBy(_vectors.LanguageAt, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.OrdinalIgnoreCase);
        return byLanguage.TryGetValue(language, out var rows) ? rows : Array.Empty<int>();
    }
}
