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
        // Over-fetch, then keep only ONE word per stem, so a meaning-journey doesn't dawdle on
        // inflections (yell/yells/yelled/yelling, kitty/kitties collapse to one). The words all
        // stay in the space — only redundant *forms* are dropped from the step choices, so a
        // plural input like 'cats' is still fully usable as a source/target.
        var near = _index is not null ? _index.Nearest(word, count * 4) : _vectors.Nearest(word, count * 4);

        var seenStems = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Stem(word) };
        var picked = new List<string>(count);
        foreach (var n in near)
        {
            if (seenStems.Add(Stem(n.Word)))
            {
                picked.Add(n.Word);
                if (picked.Count == count) break;
            }
        }
        return picked;
    }

    /// <summary>
    /// A semantic journey from <paramref name="from"/> to <paramref name="to"/> as a straight line
    /// through meaning-space: it samples points on the line between the two word vectors and snaps
    /// each to the nearest real word, so the path is the actual *gradient* between the two meanings
    /// (not a walk through local neighbours, which can take odd shortcuts). <paramref name="steps"/>
    /// sets the resolution — more = finer/longer. Falls back to [from, to] if either has no vector.
    /// </summary>
    public IReadOnlyList<string> Journey(string from, string to, int steps = 20)
    {
        from = (from ?? string.Empty).Trim();
        to = (to ?? string.Empty).Trim();

        int rf = _vectors.Row(from), rt = _vectors.Row(to);
        if (rf < 0 || rt < 0) return new[] { from, to };

        var vf = _vectors.RawVector(rf);
        var vt = _vectors.RawVector(rt);
        int dim = vf.Length;
        int n = Math.Max(2, steps);

        var path = new List<string> { from };
        var endpoints = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from, to };
        var seenStems = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Stem(from), Stem(to) };

        var point = new float[dim];
        for (int i = 1; i < n; i++) // interior points only; the endpoints are fixed at the ends
        {
            float t = (float)i / n;
            for (int d = 0; d < dim; d++) point[d] = (1f - t) * vf[d] + t * vt[d];

            // Nearest word to this point, EXCLUDING the endpoints — otherwise every interior point
            // snaps back to A or B (which dominate their own neighbourhoods) and you get just [A, B].
            string w = _vectors.NearestWord(point, endpoints);
            if (w.Length == 0) continue;
            if (seenStems.Add(Stem(w))) path.Add(w);
        }

        path.Add(to);
        return path;
    }

    /// <summary>
    /// A crude English stemmer: strips the common inflection suffixes so different forms of one
    /// word share a stem (yelling/yelled/yells → yell, kitties → kitty). Good enough to collapse
    /// conjugations in a journey; a full lemma list would also handle irregulars (ran→run, mice→mouse).
    /// </summary>
    private static string Stem(string word)
    {
        string w = word.ToLowerInvariant();
        if (w.Length <= 3) return w;
        if (w.EndsWith("ies") && w.Length > 4) return string.Concat(w.AsSpan(0, w.Length - 3), "y");
        if (w.EndsWith("ing") && w.Length > 5) return w[..^3];
        if (w.EndsWith("ed") && w.Length > 4) return w[..^2];
        if (w.EndsWith("es") && w.Length > 4) return w[..^2];
        if (w.EndsWith("ly") && w.Length > 4) return w[..^2];
        if (w.EndsWith("s") && !w.EndsWith("ss") && w.Length > 3) return w[..^1];
        return w;
    }
}
