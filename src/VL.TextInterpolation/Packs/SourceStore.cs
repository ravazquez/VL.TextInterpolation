using System.Globalization;

namespace VL.TextInterpolation.Packs;

/// <summary>What a host says about a file now.</summary>
internal sealed record RemoteFile(long? Size, string? ETag, DateTimeOffset? Modified);

/// <summary>The note beside a downloaded file: where it came from, when, and under what license.</summary>
internal sealed record SourceNote(string From, DateTimeOffset Downloaded, long? Size, string? ETag, DateTimeOffset? Modified);

/// <summary>
/// The sources in a folder: each file where the catalog says, with a small text note beside it
/// (<c>&lt;file&gt;.source.txt</c>) saying where it came from, when and under what license. The note
/// is also how a later Check knows whether the host has something newer.
/// </summary>
internal sealed class SourceStore
{
    private const string NoteSuffix = ".source.txt";
    private const string PartSuffix = ".part";

    public SourceStore(string folder) => Folder = folder;

    public string Folder { get; }

    public string PathOf(Source source) => Path.Combine(Folder, source.File.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Where a download in progress is kept until it is whole.</summary>
    public string PartOf(Source source) => PathOf(source) + PartSuffix;

    /// <summary>The version tag of the download kept in <see cref="PartOf"/>, which it can only resume against.</summary>
    public string PartTagOf(Source source) => PartOf(source) + ".etag";

    public bool OnDisk(Source source) => File.Exists(PathOf(source));

    /// <summary>The date of the file on disk, as the note has it, or else as the file has it.</summary>
    public DateTimeOffset? DateOf(Source source)
    {
        if (!OnDisk(source)) return null;
        return ReadNote(source)?.Downloaded ?? File.GetLastWriteTimeUtc(PathOf(source));
    }

    /// <summary>The note beside a file; null when there is none or it can't be read.</summary>
    public SourceNote? ReadNote(Source source)
    {
        var path = PathOf(source) + NoteSuffix;
        if (!File.Exists(path)) return null;
        try
        {
            var values = File.ReadLines(path)
                .Select(line => line.Split(": ", 2))
                .Where(parts => parts.Length == 2)
                .ToDictionary(parts => parts[0], parts => parts[1]);
            return new SourceNote(
                values.GetValueOrDefault("from", source.Url),
                DateTimeOffset.TryParse(values.GetValueOrDefault("downloaded"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var downloaded) ? downloaded : File.GetLastWriteTimeUtc(PathOf(source)),
                long.TryParse(values.GetValueOrDefault("size"), CultureInfo.InvariantCulture, out var size) ? size : null,
                values.GetValueOrDefault("etag"),
                DateTimeOffset.TryParse(values.GetValueOrDefault("modified"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var modified) ? modified : null);
        }
        catch (IOException)
        {
            return null;
        }
    }

    public void WriteNote(Source source, RemoteFile remote, long size)
    {
        var lines = new List<string>
        {
            $"source: {source.Name}",
            $"from: {source.Url}",
            $"about: {source.Page}",
            $"license: {source.License} ({source.LicenseUrl})",
            $"downloaded: {DateTimeOffset.UtcNow:yyyy-MM-ddTHH:mm:ssZ}",
            $"size: {size.ToString(CultureInfo.InvariantCulture)}",
        };
        if (remote.ETag is not null) lines.Add($"etag: {remote.ETag}");
        if (remote.Modified is { } modified) lines.Add($"modified: {modified.UtcDateTime:yyyy-MM-ddTHH:mm:ssZ}");
        File.WriteAllLines(PathOf(source) + NoteSuffix, lines);
    }

    /// <summary>
    /// Whether the file on disk is what the host has now. By the version tag when the note has one;
    /// a file with no note (put there by hand) counts when its size matches, so a copy of a source
    /// you already have needn't be downloaded again.
    /// </summary>
    public bool IsCurrent(Source source, RemoteFile remote)
    {
        if (!OnDisk(source)) return false;
        var note = ReadNote(source);
        if (note?.ETag is { } tag && remote.ETag is not null) return tag == remote.ETag;
        if (note?.Modified is { } modified && remote.Modified is { } now && modified != now) return false;
        return remote.Size is null || new FileInfo(PathOf(source)).Length == remote.Size;
    }

    /// <summary>The bytes of a download already kept, which a Download would resume from.</summary>
    public long PartSize(Source source) => File.Exists(PartOf(source)) ? new FileInfo(PartOf(source)).Length : 0;

    /// <summary>Removes a source from the disk: the file, its note and any download in progress.</summary>
    public void Delete(Source source)
    {
        foreach (var path in new[] { PathOf(source), PathOf(source) + NoteSuffix, PartOf(source), PartTagOf(source) })
            if (File.Exists(path))
                File.Delete(path);
        // The folder the file was in, if that was its last file, and those above it inside sources.
        var sources = Path.GetFullPath(Path.Combine(Folder, "sources"));
        for (var folder = Path.GetDirectoryName(Path.GetFullPath(PathOf(source)));
             folder is not null && folder.StartsWith(sources, StringComparison.OrdinalIgnoreCase) && Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any();
             folder = Path.GetDirectoryName(folder))
            Directory.Delete(folder);
    }
}
