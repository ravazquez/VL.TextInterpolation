using System.Formats.Tar;
using System.IO.Compression;

/// <summary>
/// How running text writes each word, read from a Leipzig Corpora Collection corpus (see
/// docs/DATA.md): its word list keeps letter case, so for each candidate word it tells how often
/// the word is written in lowercase and how often capitalized. Names are written capitalized
/// almost always (John, London); words are not (bill, rose — whatever names they also are).
/// The archive is read as published, without unpacking; only its word list is used.
/// </summary>
static class Capitalization
{
    /// <param name="path">A corpus archive as published (<c>&lt;corpus&gt;.tar.gz</c>).</param>
    /// <param name="candidates">The words to count (lowercase).</param>
    public static Dictionary<string, (long Lowercase, long Capitalized)> Read(string path, IReadOnlySet<string> candidates)
    {
        var counts = new Dictionary<string, (long Lowercase, long Capitalized)>(StringComparer.Ordinal);
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var archive = new TarReader(gzip);
        while (archive.GetNextEntry() is { } entry)
        {
            if (!entry.Name.EndsWith("-words.txt", StringComparison.Ordinal) || entry.DataStream is null)
                continue;

            using var reader = new StreamReader(entry.DataStream);
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                // id <TAB> word <TAB> count
                var parts = line.Split('\t');
                if (parts.Length < 3 || !long.TryParse(parts[2], out var count)) continue;
                var written = parts[1];
                if (written.Length < 2) continue;
                var lower = written.ToLowerInvariant();
                if (!candidates.Contains(lower)) continue;

                bool lowercase = written == lower;
                bool capitalized = char.IsUpper(written[0]) && written[1..] == lower[1..];
                if (!lowercase && !capitalized) continue; // ALL CAPITALS, or mixed case
                var (l, c) = counts.GetValueOrDefault(lower);
                counts[lower] = lowercase ? (l + count, c) : (l, c + count);
            }
            return counts;
        }
        throw new InvalidDataException($"{path} holds no word list (<corpus>-words.txt) — is it a Leipzig corpus archive as published?");
    }
}
