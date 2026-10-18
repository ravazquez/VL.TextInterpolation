using VL.Core.Import;
using VL.TextInterpolation;
using VL.TextInterpolation.Spaces;

// How vvvv sees this library. Every public type stays available exactly as before
// (IncludeForeign); the (Async) nodes are process nodes, each placed next to the node it is the
// background version of: Load (Async) beside Phonetic's and Semantic's Load, TextLerp (Async)
// beside TextLerp.
[assembly: IncludeForeign]
[assembly: ImportType(typeof(PhoneticLoadAsync), Name = "Load (Async)", Category = "VL.TextInterpolation.Spaces.Phonetic")]
[assembly: ImportType(typeof(SemanticLoadAsync), Name = "Load (Async)", Category = "VL.TextInterpolation.Spaces.Semantic")]
[assembly: ImportType(typeof(TextLerpAsync), Name = "TextLerp (Async)", Category = "VL.TextInterpolation")]
