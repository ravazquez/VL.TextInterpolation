namespace VL.TextInterpolation.Semantic;

/// <summary>A preprocessed semantic dataset: the word vectors plus their built nearest-neighbour index.</summary>
public sealed record SemanticData(WordVectors Vectors, IvfIndex Index);

/// <summary>
/// Reads/writes a preprocessed semantic dataset — the word vectors plus a built <see cref="IvfIndex"/>
/// — as a single binary file. The workflow (docs/DESIGN.md §13): preprocess ONCE (parse the
/// Numberbatch text, build the index, <see cref="Save"/>), then at runtime <see cref="Load(string)"/> the
/// pack, which is a fast binary read instead of re-parsing megabytes of text and re-clustering.
/// </summary>
public static class SemanticPack
{
    private const uint Magic = 0x564C5350; // "VLSP"
    private const int Version = 2;         // v2: each word carries a language code

    /// <summary>Writes the vectors and their index to <paramref name="path"/>.</summary>
    public static void Save(string path, WordVectors vectors, IvfIndex index)
    {
        ArgumentNullException.ThrowIfNull(vectors);
        ArgumentNullException.ThrowIfNull(index);

        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream);
        writer.Write(Magic);
        writer.Write(Version);
        vectors.WriteTo(writer);
        index.WriteTo(writer);
    }

    /// <summary>
    /// Reads several packs into ONE combined store — the modular form: one pack per language,
    /// you load exactly the languages you reference, and they combine symmetrically (order
    /// means nothing; a spelling present in several languages keeps every reading). The
    /// combined nearest-neighbour index is rebuilt over the union (seconds per 100k words).
    /// </summary>
    public static SemanticData Load(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (paths.Count == 0) throw new ArgumentException("At least one pack path is required.", nameof(paths));
        if (paths.Count == 1) return Load(paths[0]);

        // Combine symmetrically: gather every reading from every pack, then add them in ONE
        // canonical order (spelling, then language). The combined store, its rows, and its
        // index are then identical whatever order the packs were listed in.
        var readings = new List<(string Word, string Language, float[] Vector)>();
        foreach (var path in paths)
        {
            var data = Load(path);
            for (int row = 0; row < data.Vectors.Count; row++)
                readings.Add((data.Vectors.WordAt(row), data.Vectors.LanguageAt(row), data.Vectors.RawVector(row)));
        }
        readings.Sort((a, b) =>
        {
            int c = StringComparer.OrdinalIgnoreCase.Compare(a.Word, b.Word);
            if (c == 0) c = string.CompareOrdinal(a.Language, b.Language);
            if (c == 0) c = string.CompareOrdinal(a.Word, b.Word);
            return c;
        });

        var merged = new WordVectors();
        for (int i = 0; i < readings.Count; i++)
        {
            var r = readings[i];
            if (i > 0 &&
                StringComparer.OrdinalIgnoreCase.Equals(readings[i - 1].Word, r.Word) &&
                string.Equals(readings[i - 1].Language, r.Language, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(
                    $"'{r.Word}' ({r.Language}) is in more than one of the loaded packs — load each language once.");
            merged.Add(r.Word, r.Language, r.Vector);
        }
        return new SemanticData(merged, new IvfIndex(merged));
    }

    /// <summary>Reads a pack written by <see cref="Save"/>. The index is bound to the loaded vectors.</summary>
    public static SemanticData Load(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream);

        if (reader.ReadUInt32() != Magic)
            throw new InvalidDataException("Not a semantic pack file.");
        int version = reader.ReadInt32();
        if (version != Version)
            throw new InvalidDataException(
                $"Unsupported semantic pack version {version} (expected {Version}). Rebuild the pack with the PackBuilder tool (tools/PackBuilder).");

        try
        {
            var vectors = WordVectors.ReadFrom(reader);
            var index = IvfIndex.ReadFrom(reader, vectors);
            return new SemanticData(vectors, index);
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException(
                $"Semantic pack is truncated or corrupt: {path}. Rebuild it with the PackBuilder tool (tools/PackBuilder).", e);
        }
    }
}
