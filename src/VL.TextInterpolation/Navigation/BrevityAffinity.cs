namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Prefers shorter words: the penalty grows with length. A demonstration affinity
/// (docs/DESIGN.md §4) showing how a preference re-ranks candidates without proposing.
/// </summary>
public sealed class BrevityAffinity : IAffinity
{
    private readonly float _scale;

    /// <summary>Creates a brevity affinity.</summary>
    /// <param name="scale">Word length that maps to a full penalty of 1. Default 12.</param>
    public BrevityAffinity(float scale = 12f) => _scale = scale <= 0f ? 12f : scale;

    /// <inheritdoc />
    public string Name => "Brevity";

    /// <inheritdoc />
    public float Penalty(string candidate) => Math.Min(1f, candidate.Length / _scale);
}
