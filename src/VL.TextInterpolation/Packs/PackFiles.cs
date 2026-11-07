using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Packs;

/// <summary>
/// What a Load's Paths name: a file stands for itself, a folder for every pack directly in it (each
/// language's pack, not the credits files beside them). So <c>...\packs\semantic</c> loads every
/// language built there, and a Load's Languages narrow them; a missing file is left for the Load
/// to report.
/// </summary>
internal static class PackFiles
{
    private const string CreditsSuffix = ".credits.txt";

    /// <param name="paths">The paths given to a Load: pack files, folders holding packs, or both.</param>
    /// <param name="extension">The extension of this kind of pack, with its dot.</param>
    public static IReadOnlyList<VLPath> Expand(IReadOnlyList<VLPath> paths, string extension)
    {
        var files = new List<VLPath>();
        foreach (var path in paths)
        {
            var name = path.ToString();
            if (!Directory.Exists(name))
            {
                files.Add(path);
                continue;
            }
            var packs = Directory.EnumerateFiles(name, "*" + extension)
                .Where(file => !file.EndsWith(CreditsSuffix, StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal)
                .ToArray();
            if (packs.Length == 0)
                throw new FileNotFoundException($"No packs in the folder {name}: it should hold {extension} files, which the PackBuilder node builds (see docs/DATA.md).", name);
            files.AddRange(packs.Select(file => new VLPath(file)));
        }
        return files;
    }
}
