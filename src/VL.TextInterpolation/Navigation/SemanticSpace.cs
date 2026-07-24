using VL.TextInterpolation.Semantic;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The meaning sense: closeness is semantic similarity via cross-lingual word embeddings
/// (docs/DESIGN.md §11). <see cref="Distance"/> is cosine distance between word vectors and
/// <see cref="Propose"/> returns the nearest words by meaning — so a journey crosses languages
/// by meaning (e.g. amor → amour → amore → love) when the embeddings share one space. Backed by
/// a <see cref="WordVectors"/> store (e.g. a ConceptNet Numberbatch subset). Sibling to Phonetic
/// (sound), Orthographic (spelling), and Glyph (appearance); deep-mixable with all of them.
/// A charted space (<see cref="ICoordinateSpace"/>): every word has a coordinate, which is what
/// lets a navigator in <see cref="TravelMode.Gradient"/> follow the straight meaning-line A → B.
/// </summary>
public sealed class SemanticSpace : ICoordinateSpace, ILanguageAware
{
    private const int IndexThreshold = 10_000;

    private readonly WordVectors _vectors;
    private readonly IvfIndex? _index;

    /// <summary>
    /// Creates the space over a word-embedding store. For large vocabularies it builds an
    /// approximate nearest-neighbour index ("preprocess the dictionary") so per-query Propose stays
    /// fast (interactive); small stores use exact search.
    /// </summary>
    public SemanticSpace(WordVectors vectors, bool buildIndex = true)
    {
        _vectors = vectors ?? throw new ArgumentNullException(nameof(vectors));
        _index = buildIndex && vectors.Count >= IndexThreshold ? new IvfIndex(vectors) : null;
    }

    /// <summary>Creates the space from a preprocessed pack (vectors + prebuilt index, e.g. from <see cref="SemanticPack.Load"/>).</summary>
    public SemanticSpace(WordVectors vectors, IvfIndex index)
    {
        _vectors = vectors ?? throw new ArgumentNullException(nameof(vectors));
        _index = index ?? throw new ArgumentNullException(nameof(index));
    }

    /// <summary>
    /// Loads a preprocessed pack and builds the space in one step — the common case for a patch
    /// (no need to touch <see cref="WordVectors"/> or <see cref="IvfIndex"/> directly).
    /// An optional <paramref name="languages"/> selection restricts the space to those
    /// languages (see <see cref="ForLanguages"/>) — the semantic mirror of
    /// <see cref="PhoneticSpace.Load"/>'s per-language file selection; null = every language
    /// in the pack.
    /// </summary>
    public static SemanticSpace Load(string path, IReadOnlyList<string>? languages = null)
        => Load(new[] { path }, languages);

    /// <summary>
    /// Loads one or more packs into ONE combined space — the modular form: one pack per
    /// language, you reference exactly the languages you want, they combine symmetrically
    /// (order means nothing, homograph spellings keep every language's reading), and an
    /// optional <paramref name="languages"/> selection narrows further.
    /// </summary>
    public static SemanticSpace Load(IReadOnlyList<string> paths, IReadOnlyList<string>? languages = null)
    {
        var data = SemanticPack.Load(paths);
        var space = new SemanticSpace(data.Vectors, data.Index);
        return languages is { Count: > 0 } ? space.ForLanguages(languages.ToArray()) : space;
    }

    /// <summary>The underlying embedding store. Its <see cref="WordVectors.Words"/> feed the orthographic/glyph spaces when blending senses.</summary>
    public WordVectors Vectors => _vectors;

    /// <summary>
    /// The same meaning-space restricted to the given languages: a new space whose store
    /// contains only those languages' words (same vectors, same quality — a selection, not a
    /// different dictionary). Selecting which languages a journey engages with is fundamental:
    /// an ["en"] selection gives monolingual journeys, ["es","en"] a two-language crossing —
    /// from one multilingual pack. Journeys cannot leak into unselected languages, because
    /// their words are simply not in the space.
    /// </summary>
    public SemanticSpace ForLanguages(params string[] languages)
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
        return new SemanticSpace(subset);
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
    public IEnumerable<string> Propose(string word, int count)
        => (_index is not null ? _index.Nearest(word, count) : _vectors.Nearest(word, count))
            .Select(n => n.Word);

    // ── ICoordinateSpace: the chart that enables TravelMode.Gradient ──

    /// <inheritdoc />
    public int Dimensions => _vectors.Dim;

    /// <inheritdoc />
    public IReadOnlyList<string> Elements => _vectors.Words;

    /// <inheritdoc />
    public float[]? CoordinateOf(string element)
    {
        int row = _vectors.Row((element ?? string.Empty).Trim());
        return row < 0 ? null : _vectors.RawVector(row);
    }

    /// <inheritdoc />
    public float[] CoordinateAt(int index) => _vectors.RawVector(index);

    /// <inheritdoc />
    public IReadOnlyList<string> LanguagesOf(string element)
        => _vectors.LanguagesOf((element ?? string.Empty).Trim());
}
