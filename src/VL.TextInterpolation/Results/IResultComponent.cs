namespace VL.TextInterpolation.Results;

// ─────────────────────────────────────────────────────────────────────────────
// The result-component model (docs/DESIGN.md §10). A result is Text + Progress plus
// a type-keyed bundle of components, each injected only by whatever produced it.
// Absent components are simply not in the bundle (no fake defaults). Each component
// is a flat list at its native granularity, with an index map back to characters.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// A piece of result metadata injected by whatever produced it (a space or the navigator). Components
/// are retrieved by their concrete type from a <see cref="TextResult"/>.
/// </summary>
public interface IResultComponent
{
    /// <summary>The granularity this component's data is aligned to (character, word, …).</summary>
    Granularity Granularity { get; }
}
