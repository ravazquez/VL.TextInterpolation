namespace VL.TextInterpolation.Spaces;

/// <summary>A preprocessed semantic dataset: the word vectors plus their built nearest-neighbour index.</summary>
public sealed record SemanticData(WordVectors Vectors, IvfIndex Index);
