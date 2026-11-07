using System.Formats.Tar;
using System.IO.Compression;
using System.Text;

namespace VL.TextInterpolation.Tests.Packs;

/// <summary>
/// Tiny sources for English and German in the real formats, for running the real build program in
/// seconds: made up, because the point is the node's handling of them, not what they contain.
/// </summary>
internal static class TinySources
{
    private static readonly (string English, string German)[] Words =
    {
        ("dog", "Hund"), ("cat", "Katze"), ("house", "Haus"), ("tree", "Baum"), ("water", "Wasser"), ("night", "Nacht"),
    };

    // Made once: an archive holds the time it was made, so a second one would differ.
    private static readonly Lazy<Dictionary<string, byte[]>> Files = new(Make);

    /// <summary>Every file the two languages need, by the name the catalog gives it.</summary>
    public static Dictionary<string, byte[]> All() => Files.Value;

    private static Dictionary<string, byte[]> Make()
    {
        var files = new Dictionary<string, byte[]>
        {
            ["sources/numberbatch/numberbatch-19.08.txt.gz"] = Numberbatch(includeGerman: true),
            ["sources/wiktionary/en/raw-wiktextract-data.jsonl.gz"] = Gzip(Text(Words.SelectMany(w => new[] { Entry(w.English, "en"), Entry(w.German, "de") }))),
            ["sources/wiktionary/de/raw-wiktextract-data.jsonl.gz"] = Gzip(Text(Words.Select(w => Entry(w.German, "de")))),
            ["sources/wordlists/en_50k.txt"] = Text(Words.Select((w, i) => $"{w.English} {1000 - i}")),
            ["sources/wordlists/de_50k.txt"] = Text(Words.Select((w, i) => $"{w.German.ToLowerInvariant()} {1000 - i}")),
            ["sources/lemmas/lemmatization-en.txt"] = Text(Words.Select(w => $"{w.English}\t{w.English}s")),
            ["sources/lemmas/lemmatization-de.txt"] = Text(Words.Select(w => $"{w.German}\t{w.German}en")),
            ["sources/ipa-dict/en_US.txt"] = Text(Words.Select(w => $"{w.English}\t/{w.English}/")),
            ["sources/ipa-dict/de.txt"] = Text(Words.Select(w => $"{w.German}\t/{w.German.ToLowerInvariant()}/")),
            ["sources/leipzig/eng_news_2023_1M.tar.gz"] = Corpus(),
        };
        return files;
    }

    /// <summary>Numberbatch as published, or one with no German: then the build must fail.</summary>
    public static byte[] Numberbatch(bool includeGerman)
    {
        var lines = new List<string>();
        for (int i = 0; i < Words.Length; i++)
        {
            var vector = string.Join(' ', Enumerable.Range(0, 4).Select(d => d == i % 4 ? "0.9" : "0.1"));
            lines.Add($"/c/en/{Words[i].English} {vector}");
            if (includeGerman) lines.Add($"/c/de/{Words[i].German.ToLowerInvariant()} {vector}");
        }
        return Gzip(Text(lines));
    }

    private static string Entry(string word, string language)
        => $"{{\"word\":\"{word}\",\"lang_code\":\"{language}\",\"pos\":\"noun\",\"senses\":[{{\"glosses\":[\"Something called {word}.\"]}}]}}";

    private static byte[] Text(IEnumerable<string> lines) => new UTF8Encoding(false).GetBytes(string.Join('\n', lines) + "\n");

    private static byte[] Gzip(byte[] content)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest))
            gzip.Write(content);
        return output.ToArray();
    }

    private static byte[] Corpus()
    {
        using var tar = new MemoryStream();
        using (var writer = new TarWriter(tar, leaveOpen: true))
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "eng_news_2023_1M/eng_news_2023_1M-words.txt")
            {
                DataStream = new MemoryStream(Text(Words.Select((w, i) => $"{i}\t{w.English}\t500"))),
            });
        return Gzip(tar.ToArray());
    }
}
