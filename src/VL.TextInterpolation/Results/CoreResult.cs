namespace VL.TextInterpolation.Results;

/// <summary>
/// The always-present component: the output's characters, one per visible character, flat
/// (docs/DESIGN.md §10). Coarser-grained data (words, languages) indexes into this list.
/// </summary>
public sealed class CoreResult : IResultComponent
{
    /// <summary>Creates the core per-character result.</summary>
    public CoreResult(IReadOnlyList<Character> characters) => Characters = characters;

    /// <summary>One entry per visible character of the output, in text order.</summary>
    public IReadOnlyList<Character> Characters { get; }

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Character;
}
