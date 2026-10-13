namespace VL.TextInterpolation.Spaces;

/// <summary>A word and its distance from a query — one result of nearest-neighbor search.</summary>
public readonly record struct Neighbor(string Word, float Distance);
