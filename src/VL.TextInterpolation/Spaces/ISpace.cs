using VL.TextInterpolation.Navigation;

namespace VL.TextInterpolation.Spaces;

// ─────────────────────────────────────────────────────────────────────────────
// The navigation model (docs/DESIGN.md): interpolation as walking a graph of real
// words from a start toward a target, where what you plug in controls how each next
// step is chosen.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// A space: how elements (characters or words) are laid out in relation to each other
/// (docs/DESIGN.md §2) — the layout the navigator moves across. A space measures how far
/// apart two elements are and proposes neighbors to step to. It does <b>not</b> decide
/// the step-vs-progress balance — that is the <see cref="Navigator"/>'s job. A lerp plans its
/// tracks in parallel, so a space is asked from several threads at once: it must be safe to
/// read concurrently (the built-in spaces are — they do not change once built).
/// </summary>
public interface ISpace
{
    /// <summary>Display name for UI / debugging.</summary>
    string Name { get; }

    /// <summary>The granularity of this space's elements (characters or words).</summary>
    Granularity Granularity { get; }

    /// <summary>
    /// Normalized distance between any two elements: 0 = identical, 1 = maximally
    /// different. Must work for <i>any</i> pair, including candidates this space did
    /// not propose — in a mix, every space scores every candidate (docs/DESIGN.md §6).
    /// </summary>
    float Distance(string a, string b);

    /// <summary>
    /// Candidate next elements near <paramref name="element"/>, best-first, up to
    /// <paramref name="count"/>. May return empty if this space only scores and does
    /// not propose; at least one space in a navigation must propose.
    /// </summary>
    IEnumerable<string> Propose(string element, int count);
}
