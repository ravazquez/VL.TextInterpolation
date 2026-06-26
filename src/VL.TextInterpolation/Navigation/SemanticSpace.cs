using VL.TextInterpolation.Semantic;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The meaning sense: closeness is semantic similarity via cross-lingual word embeddings
/// (docs/DESIGN.md §11). <see cref="Distance"/> is cosine distance between word vectors and
/// <see cref="Propose"/> returns the nearest words by meaning — so a journey crosses languages
/// by meaning (e.g. amor → amour → amore → love) when the embeddings share one space. Backed by
/// a <see cref="WordVectors"/> store (e.g. a ConceptNet Numberbatch subset). Sibling to Phonetic
/// (sound), Orthographic (spelling), and Glyph (appearance); deep-mixable with all of them.
/// </summary>
public sealed class SemanticSpace : ISpace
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
    /// </summary>
    public static SemanticSpace Load(string path)
    {
        var data = SemanticPack.Load(path);
        return new SemanticSpace(data.Vectors, data.Index);
    }

    /// <summary>The underlying embedding store. Its <see cref="WordVectors.Words"/> feed the orthographic/glyph spaces when blending senses.</summary>
    public WordVectors Vectors => _vectors;

    /// <inheritdoc />
    public string Name => "Semantic";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    public float Distance(string a, string b) => _vectors.Distance(a, b);

    /// <inheritdoc />
    public IEnumerable<string> Propose(string word, int count)
    {
        // Over-fetch, then drop trivial form-variants of the current word (cat→cats, kitten→kittens)
        // so a meaning-journey steps between distinct words instead of dawdling on inflections. The
        // word itself stays in the space — only the *step to its own plural* is suppressed.
        var near = _index is not null ? _index.Nearest(word, count * 3) : _vectors.Nearest(word, count * 3);
        return near.Select(n => n.Word).Where(w => !IsFormVariant(word, w)).Take(count);
    }

    /// <summary>
    /// A trivial inflection of <paramref name="a"/>: one word is the other plus a short suffix
    /// (-s, -es, -ed, -ly). Catches plurals robustly; a lemma list would also cover -ing and
    /// irregulars (ran→run, mice→mouse).
    /// </summary>
    private static bool IsFormVariant(string a, string b)
    {
        string shorter = a.Length <= b.Length ? a : b;
        string longer = a.Length <= b.Length ? b : a;
        if (shorter.Length < 3 || shorter.Length == longer.Length) return false;
        return longer.StartsWith(shorter, StringComparison.OrdinalIgnoreCase)
            && longer.Length - shorter.Length <= 2;
    }
}
