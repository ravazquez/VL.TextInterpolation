namespace VL.TextInterpolation.Navigation;

// ─────────────────────────────────────────────────────────────────────────────
// The navigation model (docs/DESIGN.md): interpolation as walking a graph of real
// words from a start toward a target, where what you plug in controls how each next
// step is chosen.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// A space in the navigation model: the <i>landscape</i> the navigator moves across
/// (docs/DESIGN.md §3). A space measures how far apart two words are, and proposes
/// candidate neighbours to step to. It does <b>not</b> decide the step-vs-progress
/// balance — that is the <see cref="Navigator"/>'s job.
/// </summary>
public interface IWordSpace
{
    /// <summary>Display name for UI / debugging.</summary>
    string Name { get; }

    /// <summary>
    /// Normalised distance between any two words: 0 = identical, 1 = maximally
    /// different. Must work for <i>any</i> pair, including candidates this space did
    /// not propose — in a mix, every space scores every candidate (docs/DESIGN.md §3).
    /// </summary>
    float Distance(string a, string b);

    /// <summary>
    /// Candidate next-words near <paramref name="word"/>, best-first, up to
    /// <paramref name="count"/>. May return empty if this space only scores and does
    /// not propose; at least one space in a navigation must propose.
    /// </summary>
    IEnumerable<string> Propose(string word, int count);
}
