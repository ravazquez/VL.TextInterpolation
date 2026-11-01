using VL.Core.Import;

// How vvvv sees this library, the way the Gray Book's "Writing nodes in C#" sets it up: every
// public type and member is a node, in the category of its namespace without the leading "VL"
// (VL.TextInterpolation.Spaces.Semantic → Semantic, in TextInterpolation.Spaces; its Load is a node
// there). The (Async) nodes are process nodes ([ProcessNode] on their classes), each placed next
// to the node it is the background version of.
[assembly: ImportAsIs(Namespace = "VL")]
