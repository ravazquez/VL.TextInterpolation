using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Packs;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Semantic: closeness by meaning — semantic similarity via cross-lingual word embeddings
/// (docs/DESIGN.md §2, §6). <see cref="Distance"/> is cosine distance between word vectors and
/// <see cref="Propose"/> returns the nearest words by meaning. Every language's words are points
/// in one shared space, so a journey crosses languages freely. A word and its translations are at
/// distance 0 (perro, chien and dog, from the dictionary's translation tables), and so is the same
/// word in another form or language (triste and tristeza, silence and silent, plantar and planta) —
/// closer than any MinGap, so a journey never holds two of them. Loaded from
/// semantic packs (<see cref="Load"/>; ConceptNet Numberbatch, one pack per language). Siblings:
/// <see cref="Orthographic"/> (spelling), <see cref="Visual"/> (look), <see cref="Phonetic"/> (sound);
/// mixable with all of them. A coordinate space (<see cref="ICoordinateSpace"/>): every word has a
/// coordinate, which is what lets a navigator in <see cref="Navigation.Gradient"/> follow the
/// straight meaning-line A → B.
/// </summary>
public sealed class Semantic : ICoordinateSpace, ILanguageAware
{
    private const int IndexThreshold = 10_000;

    // The same word in another form or language: close in meaning while sharing most of its
    // beginning, accents and case aside — at least 3 first letters and 55% of the longer word,
    // within 0.35 (triste ~ tristeza 0.13, silence ~ silent, plantar ~ planta 0.19). Measured on
    // journeys people judged: this catches half the repeats they marked, and rarely a word they
    // judged a good step of its own (prisoner after prison).
    private const int SharedLetters = 3;
    private const float SharedShare = 0.55f;
    private const float SameWordReach = 0.35f;

    private readonly WordVectors _vectors;
    private readonly IvfIndex? _index;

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
    /// nothing, shared spellings keep every language's reading). A folder stands for every pack
    /// in it. The optional <paramref name="languages"/> selection narrows the loaded set further;
    /// empty = all.
    /// </summary>
    /// <param name="paths">The semantic packs, one per language (e.g. en.sempack, es.sempack), or a folder holding them.</param>
    /// <param name="languages">Which of the loaded languages to keep; empty = all.</param>
    public static Semantic Load(IReadOnlyList<VLPath> paths, IReadOnlyList<string>? languages = null)
    {
        var data = SemanticPack.Load(PackFiles.Expand(paths, ".sempack").Select(p => p.ToString()).ToArray());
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
                subset.Add(_vectors.WordAt(row), language, (float[])_vectors.RawVector(row).Clone(), _vectors.PointAt(row));
        }
        return new Semantic(subset);
    }

    /// <inheritdoc />
    public string Name => "Semantic";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    /// <remarks>0 for translations of one another, and for the same word in another form or language.</remarks>
    public float Distance(string a, string b)
    {
        float distance = _vectors.Distance(a, b);
        return distance > 0f && distance < SameWordReach && SharesItsBeginning(a, b) ? 0f : distance;
    }

    private static bool SharesItsBeginning(string a, string b)
    {
        string x = Folded(a), y = Folded(b);
        int shared = 0;
        while (shared < x.Length && shared < y.Length && x[shared] == y[shared]) shared++;
        return shared >= SharedLetters && shared >= SharedShare * Math.Max(x.Length, y.Length);
    }

    // Lowercase, without accents (é, ü, й count as e, u, и), ß as ss and ё as е.
    private static string Folded(string word)
    {
        var decomposed = word.Trim().ToLowerInvariant().Replace("ß", "ss").Replace('ё', 'е').Normalize(System.Text.NormalizationForm.FormD);
        var letters = new System.Text.StringBuilder(decomposed.Length);
        foreach (char c in decomposed)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                letters.Append(c);
        return letters.ToString();
    }

    /// <inheritdoc />
    /// <remarks>
    /// Word quality (no inflection clutter, no junk) is a DATA property: build the pack with a
    /// lemma-filtered vocabulary (see the PackBuilder tool) rather than filtering here.
    /// </remarks>
    public IEnumerable<string> Propose(string element, int count)
        => (_index is not null ? _index.Nearest(element, count) : _vectors.Nearest(element, count))
            .Select(n => n.Word);

    // ── ICoordinateSpace: the coordinates that let a journey follow the line (Gradient) ──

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
}
