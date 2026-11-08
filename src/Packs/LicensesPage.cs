using System.Net;
using System.Text;

namespace VL.TextInterpolation.Packs;

/// <summary>What a Check last learned about one source.</summary>
internal enum SourceState { Unknown, Current, Newer, Gone, Unreachable }

/// <summary>
/// The page the Licenses bang writes and opens (<c>licenses.html</c> in the folder): for the chosen
/// languages, each source with what it's used for, its license, its size and what's on the disk,
/// then what the licenses ask of you, with a credit ready to copy. A patch can't show a table with
/// links; a browser can. Our reading of the licenses, as docs/DATA.md has it: not legal advice.
/// </summary>
internal static class LicensesPage
{
    private const string LemmaNotice = "Contains information from Lemmatization Lists, which is made available here under the Open Database License (ODbL).";

    /// <param name="store">The sources on the disk.</param>
    /// <param name="languages">The languages chosen.</param>
    /// <param name="sources">Their sources.</param>
    /// <param name="checkedStates">What the last Check found, per source; empty when there was none.</param>
    /// <returns>The page's path.</returns>
    public static string Write(SourceStore store, IReadOnlyList<string> languages, IReadOnlyList<Source> sources, IReadOnlyDictionary<Source, SourceState> checkedStates)
    {
        var path = Path.Combine(store.Folder, "licenses.html");
        Directory.CreateDirectory(store.Folder);
        File.WriteAllText(path, Render(store, languages, sources, checkedStates), new UTF8Encoding(false));
        return path;
    }

    internal static string Render(SourceStore store, IReadOnlyList<string> languages, IReadOnlyList<Source> sources, IReadOnlyDictionary<Source, SourceState> checkedStates)
    {
        var rows = new StringBuilder();
        foreach (var group in sources.GroupBy(s => (s.Title, s.License)))
        {
            var first = group.First();
            var details = group.Select(s => s.Detail).OfType<string>().ToArray();
            var title = details.Length == 0 ? first.Title : $"{first.Title}, {Sizes.List(details)}";
            var usedFor = string.Join(", ", group.Select(s => s.UsedFor).Distinct());
            rows.Append($"""
                <tr><th scope="row"><a href="{Html(first.Page)}">{Html(title)}</a></th><td>{Html(usedFor)}</td><td><a href="{Html(first.LicenseUrl)}">{Html(first.License)}</a></td><td class="num">{Sizes.Text(group.Sum(s => s.Size))}</td><td>{OnDisk(store, group.ToArray(), checkedStates)}</td></tr>

                """);
        }

        var names = Sizes.List(languages.Select(SourceCatalog.NameOf).ToArray());
        var count = sources.Count == 1 ? "1 source" : $"{sources.Count} sources";
        return $$"""
            <!doctype html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>What Your Packs Are Built From</title>
            <style>
            :root { --bg: #f4f4f6; --panel: #ffffff; --fg: #1f2024; --muted: #5d5f68; --line: #d8d9de; --sans: "Segoe UI", system-ui, sans-serif; --mono: Consolas, monospace; }
            @media (prefers-color-scheme: dark) { :root { --bg: #17181b; --panel: #202125; --fg: #e8e8ec; --muted: #a0a2ab; --line: #34353b; color-scheme: dark; } }
            body { margin: 0; background: var(--bg); color: var(--fg); font: 400 15px/1.5 var(--sans); }
            main { max-width: 980px; margin: 0 auto; padding: 32px 16px 48px; display: grid; gap: 24px; }
            h1 { margin: 0; font: 600 26px/1.2 var(--sans); }
            h2 { margin: 0; font: 600 19px/1.3 var(--sans); }
            p { margin: 0; }
            a { color: inherit; text-underline-offset: 2px; }
            .lead { margin-top: 8px; max-width: 65ch; color: var(--muted); }
            .muted { color: var(--muted); font-size: 14px; }
            .scroll { overflow-x: auto; }
            table { border-collapse: collapse; width: 100%; background: var(--panel); }
            th, td { border: 1px solid var(--line); padding: 8px 10px; text-align: left; vertical-align: top; font-weight: 400; }
            thead th { font-weight: 600; white-space: nowrap; }
            .num { font-variant-numeric: tabular-nums; white-space: nowrap; }
            .notes { display: grid; gap: 16px; grid-template-columns: repeat(auto-fit, minmax(min(100%, 300px), 1fr)); }
            .notes div { min-width: 0; display: grid; gap: 6px; align-content: start; }
            pre { margin: 0; padding: 10px; background: var(--panel); border: 1px solid var(--line); font: 500 13px/1.5 var(--mono); white-space: pre-wrap; }
            </style>
            </head>
            <body>
            <main>
              <header>
                <h1>What your packs are built from</h1>
                <p class="lead">{{count}}, about {{Sizes.Text(sources.Sum(s => s.Size))}}, for {{Html(names)}}. Each one comes directly from its publisher, under its own license. Nothing is redistributed.</p>
              </header>
              <div class="scroll"><table>
                <thead><tr><th scope="col">Source</th><th scope="col">Used for</th><th scope="col">License</th><th scope="col">Size</th><th scope="col">On your disk</th></tr></thead>
                <tbody>
            {{rows}}    </tbody>
              </table></div>
              <section class="notes">
                <div>
                  <h2>Keep your packs to yourself</h2>
                  <p>Building packs on your own machine shares nothing. Handing someone your packs, or exporting an app that holds them, is distributing them, and these licenses don't fit together in one shared pack.</p>
                </div>
                <div>
                  <h2>Showing your work in public</h2>
                  <p>Credit the datasets. The Lemmatization Lists' license requires its notice on work shown publicly. This text covers every source above:</p>
                  <pre>{{Html(Credit(sources))}}</pre>
                  <p class="muted">Each pack also has a credits file beside it, with the files it was built from.</p>
                </div>
              </section>
              <p class="muted">Our reading of the licenses, not legal advice.</p>
            </main>
            </body>
            </html>

            """;
    }

    private static string OnDisk(SourceStore store, Source[] group, IReadOnlyDictionary<Source, SourceState> states)
    {
        var here = group.Where(store.OnDisk).ToArray();
        if (here.Length == 0) return "not yet";
        var oldest = here.Min(s => store.DateOf(s)!.Value);
        var text = new StringBuilder(oldest.ToString("yyyy-MM-dd"));
        if (here.Length < group.Length) text.Append($"<br><span class=\"muted\">{here.Length} of {group.Length}</span>");
        var seen = group.Select(s => states.GetValueOrDefault(s)).ToArray();
        if (seen.Contains(SourceState.Newer)) text.Append("<br><span class=\"muted\">newer available</span>");
        else if (seen.Contains(SourceState.Gone)) text.Append("<br><span class=\"muted\">gone from its host</span>");
        else if (here.Length == group.Length && seen.All(s => s == SourceState.Current)) text.Append("<br><span class=\"muted\">current</span>");
        return text.ToString();
    }

    // A credit naming what these sources are, ready to copy.
    private static string Credit(IReadOnlyList<Source> sources)
    {
        bool Uses(string title) => sources.Any(s => s.Title.StartsWith(title, StringComparison.Ordinal));
        var names = new List<string>();
        if (Uses("ConceptNet Numberbatch")) names.Add("ConceptNet Numberbatch by Luminoso Technologies");
        if (Uses("Wiktionary")) names.Add("Wiktionary and its contributors");
        if (Uses("FrequencyWords")) names.Add("FrequencyWords by Hermit Dave");
        if (Uses("ipa-dict")) names.Add("ipa-dict");
        if (Uses("WikiPron")) names.Add("WikiPron");
        if (Uses("Leipzig")) names.Add("the Leipzig Corpora Collection");
        var credit = $"Text journeys made with VL.TextInterpolation, using {Sizes.List(names)}.";
        return Uses("Lemmatization") ? $"{credit} {LemmaNotice}" : credit;
    }

    private static string Html(string text) => WebUtility.HtmlEncode(text);
}

/// <summary>Sizes and lists, as the node says them.</summary>
internal static class Sizes
{
    /// <summary>A size, in the unit that reads best: 6.9 GB, 312 MB.</summary>
    public static string Text(long bytes)
    {
        const double MB = 1000.0 * 1000.0;
        const double GB = MB * 1000.0;
        if (bytes >= GB) return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{bytes / GB:0.0} GB");
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Math.Max(1, Math.Round(bytes / MB)):0} MB");
    }

    /// <summary>A list, as a sentence says it: a, b and c.</summary>
    public static string List(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} and {items[^1]}",
    };
}
