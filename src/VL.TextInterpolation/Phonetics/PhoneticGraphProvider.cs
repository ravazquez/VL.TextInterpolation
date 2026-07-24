namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Caches built <see cref="PhoneticGraph"/>s so the expensive build (IPA parse + vectors +
/// bigram index) happens once per data set: one lazily-built <b>default</b> graph
/// (auto-detected data, redirectable via <see cref="SetDefaultDataPath"/> before first use)
/// plus one graph per explicitly loaded directory — so spaces over different data coexist.
/// </summary>
internal static class PhoneticGraphProvider
{
    private static readonly object s_lock = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, PhoneticGraph> s_byPath =
        new(StringComparer.OrdinalIgnoreCase);
    private static PhoneticGraph? s_default;
    private static string? s_defaultDataPath;

    /// <summary>
    /// Redirects where the default graph looks for its data. Must be called before the
    /// default graph is first used; a graph already built would silently ignore it.
    /// </summary>
    public static void SetDefaultDataPath(string path)
    {
        lock (s_lock)
        {
            if (s_default is not null)
                throw new InvalidOperationException(
                    "The default phonetic data is already loaded; set the data path before the first PhoneticSpace is used, " +
                    "or load specific data with PhoneticSpace.Load(path).");
            s_defaultDataPath = path;
        }
    }

    /// <summary>
    /// The shared default graph: the configured path, else auto-detected data, else an empty
    /// graph (distance still works via the fallback transcription; no proposals).
    /// </summary>
    public static PhoneticGraph Default
    {
        get
        {
            if (s_default is { } ready) return ready;
            lock (s_lock)
            {
                if (s_default is not null) return s_default;
                var dir = s_defaultDataPath ?? AutoDetectDataPath();
                s_default = dir is not null && Directory.Exists(dir)
                    ? BuildFromFiles(Directory.GetFiles(dir, "*.txt"), null)
                    : new PhoneticGraph(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
                return s_default;
            }
        }
    }

    /// <summary>
    /// A graph over a specific ipa-dict directory (cached per full path + file selection).
    /// Unlike the default, an explicit request fails loudly when the directory or a named
    /// file is missing. An optional <paramref name="files"/> selection restricts WHICH
    /// language files load (the files are per-language; null = every *.txt); an optional
    /// <paramref name="vocabulary"/> restricts the graph to those words — the curation seam
    /// (raw ipa-dict files are full of names and fragments; word quality is a DATA decision,
    /// same rule as the semantic pack pipeline). Curated graphs are not cached.
    /// </summary>
    public static PhoneticGraph LoadDirectory(string path,
        IReadOnlyCollection<string>? vocabulary = null,
        IReadOnlyList<string>? files = null)
    {
        string full = Path.GetFullPath(path);
        if (!Directory.Exists(full))
            throw new DirectoryNotFoundException($"IPA data directory not found: {full} (see docs/DATA.md).");

        string[] selected;
        if (files is { Count: > 0 })
        {
            selected = files.Select(f => Path.Combine(full, f)).ToArray();
            foreach (var file in selected)
                if (!File.Exists(file))
                    throw new FileNotFoundException($"IPA data file not found: {file} (see docs/DATA.md).");
        }
        else
        {
            selected = Directory.GetFiles(full, "*.txt");
        }

        if (vocabulary is not null)
        {
            var allow = vocabulary as ISet<string>
                ?? new HashSet<string>(vocabulary, StringComparer.OrdinalIgnoreCase);
            return BuildFromFiles(selected, allow);
        }

        string cacheKey = files is { Count: > 0 } ? $"{full}|{string.Join(";", files)}" : full;
        return s_byPath.GetOrAdd(cacheKey, _ => BuildFromFiles(selected, null));
    }

    private static PhoneticGraph BuildFromFiles(IReadOnlyList<string> files, ISet<string>? allow)
    {
        var wordToIpa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            try
            {
                foreach (var (word, ipa) in IpaDataLoader.LoadIpaDictFile(file))
                    if (allow is null || allow.Contains(word))
                        wordToIpa.TryAdd(word, ipa); // first file (language) wins for a spelling
            }
            catch
            {
                // Skip unreadable/malformed files; the rest of the selection still loads.
            }
        }
        return new PhoneticGraph(wordToIpa);
    }

    // Walk up from the assembly (then the working directory) looking for Data/ipa-dict —
    // the documented drop-in location (docs/DATA.md). Requires actual .txt files so an empty
    // build-output Data/ folder doesn't shadow the real one further up.
    private static string? AutoDetectDataPath()
    {
        var candidates = new List<string>();
        var assemblyDir = Path.GetDirectoryName(typeof(PhoneticGraphProvider).Assembly.Location);
        if (assemblyDir is not null)
        {
            var dir = assemblyDir;
            for (int i = 0; i < 10 && dir is not null; i++)
            {
                candidates.Add(Path.Combine(dir, "Data", "processed", "ipa-dict"));
                candidates.Add(Path.Combine(dir, "src", "Data", "processed", "ipa-dict"));
                dir = Path.GetDirectoryName(dir);
            }
        }
        candidates.Add(Path.Combine(Directory.GetCurrentDirectory(), "Data", "processed", "ipa-dict"));
        candidates.Add(Path.Combine(Directory.GetCurrentDirectory(), "src", "Data", "processed", "ipa-dict"));

        foreach (var candidate in candidates)
        {
            var full = Path.GetFullPath(candidate);
            if (Directory.Exists(full) && Directory.EnumerateFiles(full, "*.txt").Any())
                return full;
        }
        return null;
    }
}
