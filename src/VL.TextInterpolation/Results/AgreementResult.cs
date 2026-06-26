namespace VL.TextInterpolation.Results;

/// <summary>
/// Per-word agreement between the mixed spaces, with its character range
/// (docs/DESIGN.md §10).
/// </summary>
/// <param name="Word">The word as currently rendered.</param>
/// <param name="Agreement">How strongly the spaces concur on this step: 0 = conflict, 1 = full agreement (a cognate-like moment).</param>
/// <param name="DominantSpace">Name of the space that most influenced this choice.</param>
/// <param name="CharStart">Index of this word's first character in the output text.</param>
/// <param name="CharLength">Number of characters this word spans.</param>
public readonly record struct WordAgreement(string Word, float Agreement, string DominantSpace, int CharStart, int CharLength);

/// <summary>
/// Injected by a mixer: how strongly the mixed spaces agreed at each step
/// (docs/DESIGN.md §10). High agreement marks cognate-like moments worth surfacing.
/// Absent when no mixing occurred.
/// </summary>
public sealed class AgreementResult : IResultComponent
{
    /// <summary>Creates a per-word agreement result.</summary>
    public AgreementResult(IReadOnlyList<WordAgreement> words) => Words = words;

    /// <summary>One entry per word, in text order.</summary>
    public IReadOnlyList<WordAgreement> Words { get; }

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;
}
