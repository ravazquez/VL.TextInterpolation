using VL.TextInterpolation.Phonetics;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The sound sense: closeness is phonetic similarity via IPA (docs/DESIGN.md §3).
/// <see cref="Distance"/> compares IPA transcriptions (database when available, rule-based
/// otherwise) and is cheap; <see cref="Propose"/> draws phonetic neighbours from the IPA
/// graph (which needs the bundled data — see docs/DATA.md — and proposes nothing without it).
/// Sibling to <see cref="OrthographicSpace"/> (spelling) and the future Semantic (meaning).
/// </summary>
public sealed class PhoneticSpace : ISpace
{
    private readonly IpaTranscriber _transcriber = new();

    /// <inheritdoc />
    public string Name => "Phonetic";

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;

    /// <inheritdoc />
    public float Distance(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            return 0f;
        return PhoneticDistance.Calculate(_transcriber.Transcribe(a), _transcriber.Transcribe(b));
    }

    /// <inheritdoc />
    public IEnumerable<string> Propose(string word, int count)
        => PhoneticGraphProvider.FindNeighbors(word, count).Select(n => n.word);

    /// <summary>
    /// Points the phonetic engine at an ipa-dict data directory, before first use
    /// (docs/DATA.md). Global: the IPA graph is a process-wide resource shared by
    /// every <see cref="PhoneticSpace"/>.
    /// </summary>
    public static void SetDataPath(string path) => PhoneticGraphProvider.SetDataPath(path);
}
