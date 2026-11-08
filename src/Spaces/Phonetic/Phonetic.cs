using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Packs;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Phonetic: closeness by sound — phonetic similarity via IPA (docs/DESIGN.md §2). The exact
/// mirror of <see cref="Semantic"/>: one <see cref="Load"/> over a spread of per-language
/// phonetic packs (built by PackBuilder with the same curation as the semantic packs),
/// combined symmetrically — a spelling shared by several languages keeps every reading, load
/// order means nothing, and <see cref="LanguagesOf"/> reports each word's full set of
/// languages. <see cref="Distance"/>, <see cref="Propose"/> and the coordinates read the same
/// readings, so a proposed neighbor is always scored by the pronunciations that proposed it.
/// A coordinate space (<see cref="ICoordinateSpace"/>): every reading has coordinates — its
/// sounds' features along the word, scaled to agree with the distance. Sound walks by default:
/// halfway between two words' sounds lies no word, so a <see cref="Navigation.Gradient"/> through
/// sound is a sound texture rather than a morph. Words the
/// data lacks are scored and placed by a letter-to-sound fallback (every word has coordinates),
/// but only loaded words are ever proposed. Siblings: <see cref="Orthographic"/> (spelling),
/// <see cref="Visual"/> (look), <see cref="Semantic"/> (meaning).
/// </summary>
public sealed class Phonetic : ICoordinateSpace, ILanguageAware
{
    private readonly PhoneticGraph _graph;

    private Phonetic(PhoneticGraph graph) => _graph = graph;

    /// <summary>
    /// THE one Load: one or more phonetic packs (one per language — e.g.
    /// <c>en.txt</c>, <c>es.txt</c>) combined into ONE space — you reference exactly the
    /// languages you want, order never matters. A folder stands for every pack in it. The optional
    /// <paramref name="languages"/> selection narrows what was loaded; empty = all.
    /// </summary>
    /// <param name="paths">The phonetic packs, one per language (e.g. en.txt, es.txt), or a folder holding them.</param>
    /// <param name="languages">Which of the loaded languages to keep; empty = all.</param>
    public static Phonetic Load(IReadOnlyList<VLPath> paths, IReadOnlyList<string>? languages = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (paths.Count == 0)
            throw new ArgumentException("At least one phonetic pack is required.", nameof(paths));

        var allowed = languages is { Count: > 0 }
            ? new HashSet<string>(languages, StringComparer.OrdinalIgnoreCase)
            : null;

        var readings = new List<(string Word, string Ipa, string Language)>();
        foreach (var file in PackFiles.Expand(paths, ".txt"))
        {
            var path = file.ToString();
            if (!File.Exists(path))
                throw new FileNotFoundException($"Phonetic pack not found: {path} (see docs/DATA.md).", path);
            foreach (var reading in PhoneticPack.Load(path))
                if (allowed is null || allowed.Contains(reading.Language))
                    readings.Add(reading);
        }
        return new Phonetic(new PhoneticGraph(readings));
    }

    /// <inheritdoc />
    public string Name => "Phonetic";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    public float Distance(string a, string b) => _graph.Distance(a, b);

    /// <inheritdoc />
    public IEnumerable<string> Propose(string element, int count)
        => _graph.FindNeighbors(element, count).Select(n => n.Word);

    /// <inheritdoc />
    public IReadOnlyList<string> LanguagesOf(string element) => _graph.LanguagesOf((element ?? string.Empty).Trim());

    // ── ICoordinateSpace: the coordinates that let a journey follow the line (Gradient) through sound ──

    /// <inheritdoc />
    public int Dimensions => PhoneticCoordinate.Dimensions;

    /// <inheritdoc />
    public IReadOnlyList<string> Elements => _graph.Words;

    /// <inheritdoc />
    public IReadOnlyList<float[]> CoordinatesOf(string element) => _graph.CoordinatesOf((element ?? string.Empty).Trim());

    /// <inheritdoc />
    public float[] CoordinateAt(int index) => _graph.CoordinateAt(index);
}
