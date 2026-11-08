using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Packs;

/// <summary>
/// What a Load's Paths name: a file stands for itself, a folder for every pack directly in it (each
/// language's pack, not the credits files beside them). So <c>...\packs\semantic</c> loads every
/// language built there, and a Load's Languages narrow them; a missing file is left for the Load
/// to report. A folder with no packs, or that isn't there yet, says how to get them.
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
                // Packs are files with an extension: without one, this is a folder not built yet.
                if (!Path.HasExtension(name))
                    throw NoPacks(name, extension);
                files.Add(path);
                continue;
            }
            var packs = PacksIn(name, extension).Order(StringComparer.Ordinal).ToArray();
            if (packs.Length == 0)
                throw NoPacks(name, extension);
            files.AddRange(packs.Select(file => new VLPath(file)));
        }
        return files;
    }

    /// <summary>Whether a folder exists and holds at least one pack of this kind.</summary>
    public static bool Holds(string folder, string extension) => Directory.Exists(folder) && PacksIn(folder, extension).Any();

    private static IEnumerable<string> PacksIn(string folder, string extension)
        => Directory.EnumerateFiles(folder, "*" + extension).Where(file => !file.EndsWith(CreditsSuffix, StringComparison.OrdinalIgnoreCase));

    private static FileNotFoundException NoPacks(string folder, string extension)
        => new($"No packs in the folder {folder}: it should hold {extension} files. Build them with the PackBuilder node; its help patch shows how.", folder);
}
