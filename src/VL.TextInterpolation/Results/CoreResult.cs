namespace VL.TextInterpolation.Results;

/// <summary>
/// The always-present component: per-character cells for the whole output, flat
/// (docs/DESIGN.md §10). Coarser-grained decisions are projected down onto these cells.
/// </summary>
public sealed class CoreResult : IResultComponent
{
    /// <summary>Creates the core per-character result.</summary>
    public CoreResult(IReadOnlyList<CharacterCell> cells) => Cells = cells;

    /// <summary>One cell per output character, in text order.</summary>
    public IReadOnlyList<CharacterCell> Cells { get; }

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Character;
}
