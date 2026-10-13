using VL.TextInterpolation.Phonetics;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The sound sense: closeness is phonetic similarity via IPA (docs/DESIGN.md §2). Backed by
/// one phonetic graph per instance — <see cref="Distance"/> and <see cref="Propose"/> read the
/// SAME data, so a proposed neighbour is always scored by the transcriptions that proposed it.
/// The default constructor shares the auto-detected data set (see docs/DATA.md);
/// <see cref="Load"/> builds a space over a specific ipa-dict directory, so spaces over
/// different data coexist. Without data the space still scores (verified-table + letter-to-
/// sound fallback) but proposes nothing — same honest-absence rule as <see cref="SemanticSpace"/>.
/// A charted space (<see cref="ICoordinateSpace"/>): every word has a phonetic-feature
/// coordinate, so <see cref="TravelMode.Gradient"/> can follow the straight line through
/// SOUND — the sonic sibling of the meaning-gradient. The chart is total (unknown words are
/// charted by the same fallback transcription that scores them).
/// Sibling to Orthographic (spelling), Glyph (appearance), and Semantic (meaning).
/// </summary>
public sealed class PhoneticSpace : ISpace, ICoordinateSpace
{
    private PhoneticGraph? _graph; // null = the shared default, resolved lazily on first use

    /// <summary>Creates the space over the shared default IPA data (auto-detected; docs/DATA.md).</summary>
    public PhoneticSpace() { }

    private PhoneticSpace(PhoneticGraph graph) => _graph = graph;

    /// <summary>
    /// Creates the space over a specific ipa-dict data directory — the phonetic sibling of
    /// <see cref="SemanticSpace.Load"/>. Graphs are cached per directory + file selection, so
    /// loading the same data twice is free; different selections give independent spaces.
    /// An optional <paramref name="vocabulary"/> restricts the space to those words — the
    /// curation seam: raw ipa-dict files carry names/fragments, so pass a curated wordlist
    /// (e.g. a semantic pack's <c>Vectors.Words</c>) for performance-grade journeys.
    /// An optional <paramref name="files"/> selection restricts WHICH language files load
    /// (they are per-language: <c>["en_US.txt", "es_ES.txt"]</c> = an English+Spanish sound
    /// space); null = every file in the directory.
    /// </summary>
    public static PhoneticSpace Load(VLPath dataDirectory,
        IReadOnlyCollection<string>? vocabulary = null,
        IReadOnlyList<string>? files = null)
        => new(PhoneticGraphProvider.LoadDirectory(dataDirectory.ToString(), vocabulary, files));

    /// <summary>
    /// Points the DEFAULT data set (used by the parameterless constructor) at an ipa-dict
    /// directory. Must run before the first default space is used. For instance-specific
    /// data prefer <see cref="Load"/>.
    /// </summary>
    public static void SetDataPath(VLPath path) => PhoneticGraphProvider.SetDefaultDataPath(path.ToString());

    private PhoneticGraph Graph => _graph ??= PhoneticGraphProvider.Default;

    /// <inheritdoc />
    public string Name => "Phonetic";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    public float Distance(string a, string b) => Graph.Distance(a, b);

    /// <inheritdoc />
    public IEnumerable<string> Propose(string word, int count)
        => Graph.FindNeighbors(word, count).Select(n => n.Word);

    // ── ICoordinateSpace: the chart that enables TravelMode.Gradient through sound ──

    /// <inheritdoc />
    public int Dimensions => PhoneticCoordinate.Dimensions;

    /// <inheritdoc />
    public IReadOnlyList<string> Elements => Graph.Words;

    /// <inheritdoc />
    public IReadOnlyList<float[]> CoordinatesOf(string element)
        => Graph.CoordinateOf(element) is { } coordinate ? new[] { coordinate } : Array.Empty<float[]>();

    /// <inheritdoc />
    public float[] CoordinateAt(int index) => Graph.CoordinateAt(index);
}
