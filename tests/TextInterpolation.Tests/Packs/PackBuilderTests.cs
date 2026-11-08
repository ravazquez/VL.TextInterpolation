using System.Diagnostics;
using VL.TextInterpolation.Packs;
using VL.TextInterpolation.Spaces;
using Xunit;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Tests.Packs;

/// <summary>
/// The PackBuilder node, driven the way vvvv drives it: one Update per frame, bangs held for one
/// frame. Against a host on this machine that misbehaves on demand, and the real build program over
/// tiny sources in the real formats.
/// </summary>
public sealed class PackBuilderTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(120);
    private static readonly string[] Both = { "en", "de" };

    private readonly TinyHost _host = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "VL.TextInterpolation.Tests", Guid.NewGuid().ToString("N"));
    private readonly List<string> _opened = new();
    private readonly PackBuilder _node;

    private string _status = "";
    private float _progress;
    private bool _inProgress;
    private int _completions;
    private VLPath? _used;
    private bool _keepSources = true;
    private IReadOnlyList<string> _languages = Both;

    public PackBuilderTests()
    {
        foreach (var (name, content) in TinySources.All())
            _host.Put(name, content);
        _node = new PackBuilder(source => source with { Url = $"{_host.Address}/{source.File}" }, PackBuild.FindProgram, _opened.Add, new SourceDownloader(TimeSpan.FromMilliseconds(5)));
    }

    public void Dispose()
    {
        _node.Dispose();
        _host.Dispose();
        try
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // A build program still closing: the temp folder's cleaning catches it.
        }
    }

    private string InFolder(string name) => Path.Combine(_folder, name.Replace('/', Path.DirectorySeparatorChar));

    private void Frame(bool check = false, bool download = false, bool build = false, bool licenses = false, bool abort = false)
    {
        _node.Update(out _status, out _progress, out _inProgress, out var completed, out _used, _languages, new VLPath(_folder), _keepSources, check, download, build, licenses, abort);
        if (completed) _completions++;
    }

    // A bang: on for one frame.
    private void Press(bool check = false, bool download = false, bool build = false, bool licenses = false, bool abort = false)
    {
        Frame(check, download, build, licenses, abort);
        Frame();
    }

    private void RunToEnd()
    {
        var clock = Stopwatch.StartNew();
        Frame();
        while (_inProgress)
        {
            Assert.True(clock.Elapsed < Patience, $"still running: {_status}");
            Thread.Sleep(2);
            Frame();
        }
    }

    private void Download()
    {
        Press(download: true);
        RunToEnd();
    }

    private static string FullPath(VL.Lib.IO.Path path) => Path.GetFullPath(path.ToString()).TrimEnd('\\');

    private void Build()
    {
        Press(build: true);
        RunToEnd();
    }

    [Fact]
    public void Before_anything_is_pressed_it_says_what_it_would_take_and_under_which_licenses()
    {
        Frame();
        Assert.False(_inProgress);
        Assert.Contains("English and German", _status);
        Assert.Contains("10 sources", _status);
        Assert.Contains("0 on disk", _status);
        foreach (var license in new[] { "CC BY-SA", "ODbL", "MIT", "CC BY" })
            Assert.Contains(license, _status);
        Assert.Equal(_folder, _used!.ToString());
    }

    [Fact]
    public void It_asks_for_languages_and_refuses_ones_it_cannot_build()
    {
        _languages = Array.Empty<string>();
        Frame(download: true, build: true);
        Assert.False(_inProgress);
        Assert.Contains("Choose languages", _status);

        _languages = new[] { "en", "pl" };
        Frame();
        Frame(download: true);
        Assert.False(_inProgress);
        Assert.Contains("Not supported yet: pl", _status);
        Assert.False(Directory.Exists(Path.Combine(_folder, "sources")));
    }

    [Fact]
    public void An_empty_folder_uses_the_default()
    {
        _node.Update(out _, out _, out _, out _, out var used, Both, null);
        Assert.Equal(PackBuilder.DefaultFolder, used.ToString());
        Assert.EndsWith("VL.TextInterpolation", used.ToString());
    }

    [Fact]
    public void Check_says_what_is_missing_and_downloads_nothing()
    {
        Press(check: true);
        RunToEnd();
        Assert.Contains("10 missing", _status);
        Assert.Contains("Press Download", _status);
        Assert.Equal(1, _completions);
        Assert.Empty(_host.Downloads);
        Assert.False(Directory.Exists(Path.Combine(_folder, "sources")));
    }

    [Fact]
    public void Download_fetches_every_source_with_a_note_beside_it_and_only_once()
    {
        Download();
        Assert.Contains("All 10 sources", _status);
        Assert.Equal(1, _completions);
        Assert.Equal(1f, _progress);
        foreach (var (name, content) in TinySources.All())
        {
            Assert.Equal(content, File.ReadAllBytes(InFolder(name)));
            Assert.False(File.Exists(InFolder(name + ".part")));
            var note = File.ReadAllText(InFolder(name + ".source.txt"));
            Assert.Contains($"{_host.Address}/{name}", note);
            Assert.Contains("license: ", note);
        }

        Press(check: true);
        RunToEnd();
        Assert.Contains("every source is on disk and current", _status);

        Download();
        Assert.All(_host.Downloads.Values, count => Assert.Equal(1, count));
    }

    [Fact]
    public void A_newer_source_is_reported_by_Check_and_replaced_by_Download()
    {
        Download();
        const string name = "sources/wordlists/de_50k.txt";
        var newer = "hund 5\n"u8.ToArray();
        _host.Put(name, newer, "v2");

        Press(check: true);
        RunToEnd();
        Assert.Contains("1 newer (FrequencyWords, de)", _status);
        Assert.Equal(TinySources.All()[name], File.ReadAllBytes(InFolder(name))); // Check changes nothing

        Download();
        Assert.Equal(newer, File.ReadAllBytes(InFolder(name)));
        Assert.Equal(1, _host.Downloads["sources/wordlists/en_50k.txt"]);
        Assert.Contains("\"v2\"", File.ReadAllText(InFolder(name + ".source.txt")));
    }

    [Fact]
    public void A_copy_put_there_by_hand_counts_when_its_size_matches()
    {
        const string name = "sources/numberbatch/numberbatch-19.08.txt.gz";
        Directory.CreateDirectory(Path.GetDirectoryName(InFolder(name))!);
        File.WriteAllBytes(InFolder(name), _host.Files[name].Content);
        Download();
        Assert.False(_host.Downloads.ContainsKey(name));
        Assert.Contains("All 10 sources", _status);
    }

    [Fact]
    public void A_broken_connection_resumes_where_it_stopped()
    {
        const string name = "sources/wiktionary/en/raw-wiktextract-data.jsonl.gz";
        _host.BreakAfter[name] = 40;
        Download();
        Assert.Contains("All 10 sources", _status);
        Assert.Equal(TinySources.All()[name], File.ReadAllBytes(InFolder(name)));
        Assert.Equal(new[] { 40L }, _host.Resumes[name].ToArray());
    }

    [Fact]
    public void A_file_that_changed_during_the_download_starts_over()
    {
        const string name = "sources/wiktionary/en/raw-wiktextract-data.jsonl.gz";
        var whole = TinySources.All()[name];
        Directory.CreateDirectory(Path.GetDirectoryName(InFolder(name))!);
        File.WriteAllBytes(InFolder(name + ".part"), whole[..40]);
        File.WriteAllText(InFolder(name + ".part.etag"), "\"an older version\"");

        Download();
        Assert.Equal(whole, File.ReadAllBytes(InFolder(name)));
        Assert.False(_host.Resumes.ContainsKey(name));
        Assert.False(File.Exists(InFolder(name + ".part")));
        Assert.False(File.Exists(InFolder(name + ".part.etag")));
    }

    [Fact]
    public void A_source_taken_down_is_named_the_others_still_arrive_and_the_copy_on_disk_stays()
    {
        const string gone = "sources/leipzig/eng_news_2023_1M.tar.gz";
        _host.TakenDown[gone] = true;
        Download();
        Assert.Contains("9 of 10 sources are on disk", _status);
        Assert.Contains("Leipzig Corpora Collection", _status);
        Assert.Contains("Sources can disappear", _status);
        Assert.Equal(0, _completions);
        Assert.False(File.Exists(InFolder(gone)));

        Press(build: true);
        RunToEnd();
        Assert.Contains("Can't build yet", _status);
        Assert.Contains("Leipzig Corpora Collection", _status);

        // Back, and then gone again: what's on disk stays usable.
        _host.TakenDown.TryRemove(gone, out _);
        Download();
        Assert.Contains("All 10 sources", _status);
        _host.TakenDown[gone] = true;
        Download();
        Assert.Contains("All 10 sources", _status);
        Assert.Contains("the copies on disk stay", _status);
        Assert.Equal(TinySources.All()[gone], File.ReadAllBytes(InFolder(gone)));
    }

    [Fact]
    public void A_web_page_never_takes_a_sources_place()
    {
        const string name = "sources/lemmas/lemmatization-en.txt";
        Download();
        _host.WebPages[name] = true; // a moved address: the host answers, with a page
        Download();
        Assert.Contains("now answers with a web page", _status);
        Assert.Equal(TinySources.All()[name], File.ReadAllBytes(InFolder(name)));
    }

    [Fact]
    public void Abort_stops_a_download_keeps_what_arrived_and_a_later_Download_resumes()
    {
        const string name = "sources/wiktionary/en/raw-wiktextract-data.jsonl.gz";
        _host.HeldFile = name;
        Press(download: true);
        Assert.True(_host.Holding.Wait(Patience), _status);
        var clock = Stopwatch.StartNew();
        while (!File.Exists(InFolder(name + ".part")) || new FileInfo(InFolder(name + ".part")).Length == 0)
        {
            Assert.True(clock.Elapsed < Patience, "nothing arrived");
            Frame();
            Thread.Sleep(2);
        }

        Press(abort: true);
        RunToEnd();
        Assert.Contains("Stopped", _status);
        Assert.Equal(0, _completions);
        Assert.False(File.Exists(InFolder(name)));
        var kept = new FileInfo(InFolder(name + ".part")).Length;
        Assert.True(kept > 0);

        _host.HeldFile = null;
        Download();
        Assert.Contains("All 10 sources", _status);
        Assert.Equal(TinySources.All()[name], File.ReadAllBytes(InFolder(name)));
        Assert.Equal(new[] { kept }, _host.Resumes[name].ToArray());
    }

    [Fact]
    public void Build_with_a_source_missing_says_which_and_builds_nothing()
    {
        Press(build: true);
        RunToEnd();
        Assert.Contains("Can't build yet: 10 sources are missing", _status);
        Assert.Contains("Press Download", _status);
        Assert.Equal(0, _completions);
        Assert.False(Directory.Exists(Path.Combine(_folder, "packs")));
    }

    [Fact]
    public void Build_files_each_kind_of_pack_with_its_credits_where_Load_reads_a_folder()
    {
        Download();
        _completions = 0;
        Build();
        Assert.Contains("Done: English and German", _status);
        Assert.Equal(1, _completions);
        Assert.Equal(1f, _progress);

        foreach (var (kind, extension) in new[] { ("semantic", ".sempack"), ("phonetic", ".txt"), ("rarity", ".txt"), ("profanity", ".txt") })
            foreach (var language in Both)
            {
                Assert.True(File.Exists(InFolder($"packs/{kind}/{language}{extension}")), $"{kind}/{language}");
                Assert.Contains("CC BY-SA 4.0", File.ReadAllText(InFolder($"packs/{kind}/{language}.credits.txt")));
            }
        Assert.False(Directory.Exists(InFolder("packs/.building")));
        Assert.Contains("[", File.ReadAllText(InFolder("packs/build.log")));

        new PackFolders().Update(out var semanticFolder, out var phoneticFolder, out var rarityFolder, out var profanityFolder, _folder.P());
        Assert.Equal(new[] { InFolder("packs/semantic") }, semanticFolder.Select(FullPath));
        Assert.Equal(new[] { InFolder("packs/phonetic") }, phoneticFolder.Select(FullPath));
        Assert.Equal(new[] { InFolder("packs/rarity") }, rarityFolder.Select(FullPath));
        Assert.Equal(new[] { InFolder("packs/profanity") }, profanityFolder.Select(FullPath));
        Assert.NotEmpty(Phonetic.Load(phoneticFolder).Elements);

        var meaning = Semantic.Load(InFolder("packs/semantic").P1());
        Assert.Contains("dog", meaning.Elements);
        Assert.Contains("en", meaning.LanguagesOf("dog"));
        Assert.Contains("de", meaning.LanguagesOf("hund"));
        var sound = Phonetic.Load(InFolder("packs/phonetic").P1(), new[] { "de" });
        Assert.Contains("hund", sound.Elements);
        Assert.DoesNotContain("dog", sound.Elements);
    }

    [Fact]
    public void Building_one_language_reads_only_its_sources_and_English_and_leaves_other_packs_alone()
    {
        _languages = new[] { "de" };
        Frame();
        Assert.Contains("German: 9 sources", _status); // English's pronunciations aren't needed
        Download();
        Assert.False(File.Exists(InFolder("sources/ipa-dict/en_US.txt")));
        Build();
        Assert.Contains("Done: German", _status);
        Assert.True(File.Exists(InFolder("packs/semantic/de.sempack")));
        Assert.False(File.Exists(InFolder("packs/semantic/en.sempack")));

        var german = File.ReadAllBytes(InFolder("packs/semantic/de.sempack"));
        _languages = new[] { "en" };
        Frame();
        Download();
        Build();
        Assert.Contains("Done: English", _status);
        Assert.True(File.Exists(InFolder("packs/semantic/en.sempack")));
        Assert.Equal(german, File.ReadAllBytes(InFolder("packs/semantic/de.sempack")));
    }

    [Fact]
    public void A_failed_build_says_why_and_leaves_the_packs_as_they_were()
    {
        Download();
        Build();
        var before = File.ReadAllBytes(InFolder("packs/semantic/de.sempack"));

        File.WriteAllBytes(InFolder("sources/numberbatch/numberbatch-19.08.txt.gz"), TinySources.Numberbatch(includeGerman: false));
        _completions = 0;
        Build();
        Assert.Contains("The build failed, and your packs are untouched", _status);
        Assert.Contains("no vectors found", _status);
        Assert.Equal(0, _completions);
        Assert.Equal(before, File.ReadAllBytes(InFolder("packs/semantic/de.sempack")));
        Assert.False(Directory.Exists(InFolder("packs/.building")));
    }

    [Fact]
    public void Abort_stops_a_build_and_leaves_the_packs_as_they_were()
    {
        Download();
        Build();
        var before = File.ReadAllBytes(InFolder("packs/semantic/de.sempack"));
        var built = File.GetLastWriteTimeUtc(InFolder("packs/semantic/de.sempack"));

        _completions = 0;
        Frame(build: true);
        Frame(abort: true);
        RunToEnd();
        Assert.Contains("Stopped", _status);
        Assert.Equal(0, _completions);
        Assert.Equal(before, File.ReadAllBytes(InFolder("packs/semantic/de.sempack")));
        Assert.Equal(built, File.GetLastWriteTimeUtc(InFolder("packs/semantic/de.sempack")));
    }

    [Fact]
    public void Without_Keep_Sources_a_successful_build_deletes_its_sources_and_nothing_else()
    {
        Download();
        File.WriteAllText(InFolder("sources/wordlists/mine.txt"), "not a catalog file");
        _keepSources = false;
        Build();
        Assert.Contains("The sources were deleted", _status);
        Assert.False(File.Exists(InFolder("sources/numberbatch/numberbatch-19.08.txt.gz")));
        Assert.False(File.Exists(InFolder("sources/numberbatch/numberbatch-19.08.txt.gz.source.txt")));
        Assert.False(Directory.Exists(InFolder("sources/numberbatch")));
        Assert.True(File.Exists(InFolder("sources/wordlists/mine.txt")));
        Assert.True(File.Exists(InFolder("packs/semantic/en.sempack")));
    }

    [Fact]
    public void A_failed_build_keeps_the_sources_whatever_Keep_Sources_says()
    {
        Download();
        File.WriteAllBytes(InFolder("sources/numberbatch/numberbatch-19.08.txt.gz"), TinySources.Numberbatch(includeGerman: false));
        _keepSources = false;
        Build();
        Assert.Contains("The build failed", _status);
        Assert.True(File.Exists(InFolder("sources/wiktionary/en/raw-wiktextract-data.jsonl.gz")));
    }

    [Fact]
    public void A_bang_held_on_runs_once()
    {
        for (int frame = 0; frame < 5; frame++)
        {
            Frame(check: true);
            Thread.Sleep(30);
        }
        var runs = _completions;
        Frame();
        RunToEnd();
        Assert.Equal(1, Math.Max(runs, _completions));
    }

    [Fact]
    public void Without_the_program_Build_says_where_it_should_be()
    {
        using var node = new PackBuilder(source => source with { Url = $"{_host.Address}/{source.File}" }, () => null, _opened.Add, new SourceDownloader(TimeSpan.FromMilliseconds(5)));
        Download();
        node.Update(out _, out _, out _, out _, out _, Both, new VLPath(_folder), true, build: true);
        var clock = Stopwatch.StartNew();
        string status;
        bool inProgress;
        do
        {
            Thread.Sleep(2);
            node.Update(out status, out _, out inProgress, out _, out _, Both, new VLPath(_folder));
        }
        while (inProgress && clock.Elapsed < Patience);
        Assert.Contains("The build program isn't here", status);
    }

    [Fact]
    public void The_program_is_found_from_any_folder_below_it()
    {
        var program = InFolder("packbuilder");
        Directory.CreateDirectory(Path.Combine(program, "blocklists"));
        File.WriteAllText(Path.Combine(program, "PackBuilder.exe"), "");
        Directory.CreateDirectory(InFolder("help/deeper"));

        Assert.Equal(program, PackBuild.Search(InFolder("help/deeper"))); // a patch in the repository's help folder
        Assert.Equal(program, PackBuild.Search(_folder));
    }

    [Fact]
    public void A_folder_that_only_shares_the_programs_name_does_not_count()
    {
        // An exported app called packbuilder, say: a PackBuilder.exe, but no lists beside it.
        var lookalike = InFolder("packbuilder");
        Directory.CreateDirectory(lookalike);
        File.WriteAllText(Path.Combine(lookalike, "PackBuilder.exe"), "");
        Assert.Null(PackBuild.Search(_folder));
    }

    [Fact]
    public void Nowhere_to_start_from_finds_nothing()
    {
        Assert.Null(PackBuild.Search(null));
        Assert.Null(PackBuild.Search(""));
    }

    [Fact]
    public void Licenses_writes_a_page_for_the_chosen_languages_and_opens_it()
    {
        _languages = new[] { "de" };
        Frame();
        Press(licenses: true);
        var page = InFolder("licenses.html");
        Assert.Equal(new[] { page }, _opened);
        var html = File.ReadAllText(page);
        Assert.Contains("for German", html);
        Assert.Contains("https://github.com/commonsense/conceptnet-numberbatch", html);
        Assert.Contains("ODbL 1.0", html);
        Assert.Contains("Contains information from Lemmatization Lists", html);
        Assert.Contains("ipa-dict, de", html);
        Assert.DoesNotContain("en_US", html);
        Assert.DoesNotContain("WikiPron", html);
        Assert.Contains("not yet", html);
    }

    [Fact]
    public void The_licenses_page_says_what_is_on_the_disk_and_what_is_newer()
    {
        Download();
        _host.Put("sources/numberbatch/numberbatch-19.08.txt.gz", new byte[] { 1, 2, 3 }, "v2");
        Press(check: true);
        RunToEnd();
        Press(licenses: true);
        var html = File.ReadAllText(InFolder("licenses.html"));
        Assert.Contains("newer available", html);
        Assert.Contains("current", html);
        Assert.Contains(DateTime.UtcNow.ToString("yyyy-MM-dd"), html);
        Assert.DoesNotContain("not yet", html);
    }

    [Fact]
    public void Licenses_works_while_a_run_is_under_way()
    {
        const string name = "sources/wiktionary/en/raw-wiktextract-data.jsonl.gz";
        _host.HeldFile = name;
        Press(download: true);
        Assert.True(_host.Holding.Wait(Patience), _status);
        Press(licenses: true);
        Assert.Single(_opened);
        Assert.True(_inProgress);
        Assert.Contains("Downloading", _status);
        _host.Release.Set();
        RunToEnd();
        Assert.Contains("All 10 sources", _status);
    }
}
