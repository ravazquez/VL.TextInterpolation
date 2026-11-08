namespace VL.TextInterpolation.Spaces;

/// <summary>A preprocessed semantic dataset: the word vectors plus their built nearest-neighbor index.</summary>
internal sealed record SemanticData(WordVectors Vectors, IvfIndex Index);
