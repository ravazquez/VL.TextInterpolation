using VL.TextInterpolation.Packs;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// Profanity: each language's vulgar words and slurs (docs/DATA.md), for a navigator to avoid
/// (<see cref="Navigator"/>'s Avoid): a journey never passes one on the way, though it may start
/// or end on one. PackBuilder takes them from Wiktionary — a word whose main sense, or every
/// sense, is tagged vulgar, offensive or a slur (merde, cazzo, follar; not cock or bitch, whose
/// main senses are a bird and a dog). A word is profane in its own language only, as the mix
/// knows its languages: French con is, Spanish con ("with") is not. With no language-aware space
/// in the mix (spelling, look), a word profane in any loaded language is avoided. Packs — one per
/// language — combine symmetrically.
/// </summary>
public sealed class Profanity
{
    private readonly Dictionary<string, HashSet<string>> _languagesOf; // word → the languages it is profane in

    private Profanity(Dictionary<string, HashSet<string>> languagesOf) => _languagesOf = languagesOf;

    /// <summary>
    /// THE one Load: one or more profanity packs (one per language — e.g. <c>fr.txt</c>,
    /// <c>es.txt</c>, built by PackBuilder; see docs/DATA.md) combined into one list. A folder stands
    /// for every pack in it. The optional <paramref name="languages"/> selection narrows what was
    /// loaded; empty = all. A language loaded twice is refused.
    /// </summary>
    /// <param name="paths">The profanity packs, one per language (e.g. fr.txt, es.txt), or a folder holding them.</param>
    /// <param name="languages">Which of the loaded languages to keep; empty = all.</param>
    public static Profanity Load(IReadOnlyList<VLPath> paths, IReadOnlyList<string>? languages = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (paths.Count == 0)
            throw new ArgumentException("At least one profanity pack is required.", nameof(paths));

        paths = PackFiles.Expand(paths, ".txt");
        var allowed = languages is { Count: > 0 } ? new HashSet<string>(languages, StringComparer.OrdinalIgnoreCase) : null;
        var languagesOf = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var packOf = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); // language → the pack that holds it
        for (int pack = 0; pack < paths.Count; pack++)
        {
            var path = paths[pack].ToString();
            if (!File.Exists(path))
                throw new FileNotFoundException($"Profanity pack not found: {path} (see docs/DATA.md).", path);
            foreach (var (word, language) in ProfanityPack.Load(path))
            {
                if (allowed is not null && !allowed.Contains(language)) continue;
                if (packOf.TryGetValue(language, out var first) && first != pack)
                    throw new InvalidDataException($"'{language}' is in more than one of the loaded profanity packs — load each language once.");
                packOf[language] = pack;
                if (!languagesOf.TryGetValue(word, out var profaneIn))
                    languagesOf[word] = profaneIn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                profaneIn.Add(language);
            }
        }
        return new Profanity(languagesOf);
    }

    /// <summary>Whether a word is profane in some language — cheap; <see cref="IsProfane"/> says whether in its own.</summary>
    internal bool Holds(string word) => _languagesOf.ContainsKey(word ?? string.Empty);

    /// <summary>
    /// Whether a word is profane in one of its languages (as the navigator knows them). A word
    /// whose languages no space knows is judged by every loaded language.
    /// </summary>
    internal bool IsProfane(string word, IReadOnlyList<string> languages)
    {
        if (!_languagesOf.TryGetValue(word ?? string.Empty, out var profaneIn)) return false;
        if (languages.Count == 0) return true;
        foreach (var language in languages)
            if (profaneIn.Contains(language)) return true;
        return false;
    }
}

/// <summary>
/// Reads and writes profanity packs — the built, per-language lists of profane words
/// <see cref="Profanity"/> loads (docs/DATA.md): text, one word per line, <c>word&lt;TAB&gt;language</c>.
/// Every line carries its language, so a pack declares what it contains. PackBuilder writes them
/// from Wiktionary; the sibling of the rarity packs.
/// </summary>
internal static class ProfanityPack
{
    /// <summary>Reads a profanity pack. Fails loudly on anything else.</summary>
    public static IEnumerable<(string Word, string Language)> Load(string path)
    {
        int lineNumber = 0;
        foreach (var line in File.ReadLines(path))
        {
            lineNumber++;
            if (line.Length == 0) continue;

            var parts = line.Split('\t');
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
                throw new InvalidDataException(
                    $"{path}:{lineNumber}: not a profanity pack (expected word<TAB>language) — build it with PackBuilder (docs/DATA.md).");

            yield return (parts[0], parts[1]);
        }
    }

    /// <summary>Writes one language's profane words as a profanity pack.</summary>
    public static void Save(string path, string language, IEnumerable<string> words)
    {
        if (Path.GetDirectoryName(path) is { Length: > 0 } directory)
            Directory.CreateDirectory(directory);
        File.WriteAllLines(path, words.Select(word => $"{word}\t{language}"));
    }
}
