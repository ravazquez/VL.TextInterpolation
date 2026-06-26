namespace VL.TextInterpolation.Semantic;

/// <summary>A word and its distance from a query — one result of nearest-neighbour search.</summary>
public readonly record struct Neighbor(string Word, float Distance);
