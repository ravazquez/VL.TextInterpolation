using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Tests;

/// <summary>String → VL Path bridges for test call sites (the API speaks Path).</summary>
internal static class VLPaths
{
    public static VLPath P(this string path) => new(path);
    public static IReadOnlyList<VLPath> P1(this string path) => new VLPath[] { new(path) };
    public static IReadOnlyList<VLPath> Ps(this string[] paths) => paths.Select(p => new VLPath(p)).ToArray();
}
