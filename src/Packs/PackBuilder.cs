using System.Diagnostics;
using VL.Core.Import;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Packs;

/// <summary>
/// PackBuilder: downloads the sources and builds the packs the data-backed nodes read, for the
/// languages you choose. Use it once, perhaps in a patch of its own: it connects to nothing else.
/// Then give a Load its folder from PackFolders, or point it at one under Folder's packs folder.
/// Check asks each host what's newest, Download fetches what's missing or newer, Build builds the
/// packs from what's on the disk. Each runs only when you press it, in the background; a failed or
/// stopped run leaves your packs as they were, and a stopped download resumes where it left off.
/// Licenses opens a page listing each source and what its license asks of you.
/// </summary>
[ProcessNode(Name = "PackBuilder", Category = "TextInterpolation.Packs", Tags = "download,build,sources,data,licenses")]
public sealed class PackBuilder : IDisposable
{
    private readonly BackgroundWork<Outcome> _work = new();
    private readonly Func<Source, Source> _sourceAt;
    private readonly string? _program;
    private readonly Action<string> _openPage;
    private readonly SourceDownloader _downloader;

    private string[]? _languagesAsked;
    private string? _folderAsked;
    private Plan _plan = new(Array.Empty<string>(), Array.Empty<Source>(), new SourceStore(""), null);
    private string _status = "";
    private volatile string? _live;
    private float _progress;
    private bool _stopping;
    private bool _check, _download, _build, _licenses, _abort;
    private IReadOnlyDictionary<Source, SourceState> _states = new Dictionary<Source, SourceState>();

    public PackBuilder() : this(source => source, PackBuild.FindProgram, OpenInBrowser, new SourceDownloader())
    {
    }

    // The sources' addresses, the program, the browser and the pause between attempts, for the tests.
    internal PackBuilder(Func<Source, Source> sourceAt, Func<string?> findProgram, Action<string> openPage, SourceDownloader downloader)
    {
        _sourceAt = sourceAt;
        _program = findProgram();
        _openPage = openPage;
        _downloader = downloader;
    }

    /// <summary>The folder a PackBuilder uses when none is given.</summary>
    internal static string DefaultFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VL.TextInterpolation");

    /// <summary>The folder in use for a Folder pin's value: the one given, or the default.</summary>
    internal static string FolderIn(VLPath? folder)
    {
        var named = folder?.ToString();
        return Path.GetFullPath(string.IsNullOrWhiteSpace(named) ? DefaultFolder : named);
    }

    /// <param name="status">What it is doing, or what it last did and what to do next.</param>
    /// <param name="progress">How far along the current run is, 0 to 1.</param>
    /// <param name="inProgress">On while a Check, Download or Build runs.</param>
    /// <param name="onCompleted">On for the one frame a Check, Download or Build succeeds.</param>
    /// <param name="usedFolder">The folder in use: packs are in its packs folder, sources in its sources folder.</param>
    /// <param name="languages">The languages to prepare, by code: en, es, de, fr, it, ru, pt. Each comes with every feature.</param>
    /// <param name="folder">Where sources and packs go. Empty = %LOCALAPPDATA%\VL.TextInterpolation.</param>
    /// <param name="keepSources">Keep the downloads after a successful build. Off deletes them, leaving only the packs.</param>
    /// <param name="check">Asks each host what's newest. Downloads nothing.</param>
    /// <param name="download">Fetches the sources that are missing or newer. Interrupted downloads resume.</param>
    /// <param name="build">Builds the packs from the sources on the disk, replacing the chosen languages' packs once all are ready.</param>
    /// <param name="licenses">Opens a page listing each source, its license and what it asks of you.</param>
    /// <param name="abort">Stops whatever is running.</param>
    public void Update(
        out string status, out float progress, out bool inProgress, out bool onCompleted, [Pin(Name = "Folder")] out VLPath usedFolder,
        IReadOnlyList<string>? languages = null, VLPath? folder = null, bool keepSources = true,
        bool check = false, bool download = false, bool build = false, bool licenses = false, bool abort = false)
    {
        Choose(languages, folder);

        onCompleted = false;
        if (_work.Poll() && _work.Result is { } outcome)
        {
            _status = outcome.Status;
            onCompleted = outcome.Succeeded;
            if (outcome.States is not null) _states = outcome.States;
            _progress = outcome.Succeeded ? 1f : 0f;
            _stopping = false;
        }
        else if (_stopping && !_work.InProgress)
        {
            _status = Stopped;
            _progress = 0f;
            _stopping = false;
        }

        if (Pressed(licenses, ref _licenses)) ShowLicenses();
        bool checkNow = Pressed(check, ref _check), downloadNow = Pressed(download, ref _download), buildNow = Pressed(build, ref _build);
        if (Pressed(abort, ref _abort) && _work.InProgress)
        {
            _stopping = true;
            _work.Cancel();
            _live = "Stopping...";
        }
        if (!_work.InProgress && _plan.Problem is null)
        {
            if (buildNow) Start(BuildPacks, keepSources);
            else if (downloadNow) Start(DownloadSources, keepSources);
            else if (checkNow) Start(CheckSources, keepSources);
        }

        inProgress = _work.InProgress;
        status = inProgress ? _live ?? "" : _status;
        progress = _progress;
        usedFolder = new VLPath(_plan.Store.Folder);
    }

    public void Dispose() => _work.Dispose();

    private const string Stopped = "Stopped. Your packs are as they were, and downloads resume where they left off.";

    private static bool Pressed(bool now, ref bool before)
    {
        bool pressed = now && !before;
        before = now;
        return pressed;
    }

    private void Choose(IReadOnlyList<string>? languages, VLPath? folder)
    {
        var asked = (languages ?? Array.Empty<string>()).Select(l => (l ?? "").Trim().ToLowerInvariant()).Where(l => l.Length > 0).Distinct().ToArray();
        var folderNow = FolderIn(folder);
        if (_languagesAsked is not null && asked.SequenceEqual(_languagesAsked) && folderNow == _folderAsked) return;
        _languagesAsked = asked;
        _folderAsked = folderNow;

        var store = new SourceStore(folderNow);
        var supported = string.Join(", ", SourceCatalog.Languages);
        string? problem = null;
        if (asked.Length == 0)
            problem = $"Choose languages: {supported}.";
        else if (asked.Where(l => !SourceCatalog.Knows(l)).ToArray() is { Length: > 0 } unknown)
            problem = $"Not supported yet: {string.Join(", ", unknown)}. Supported: {supported}. docs/DATA.md says how to add a language.";
        var sources = problem is null ? SourceCatalog.For(asked).Select(_sourceAt).ToArray() : Array.Empty<Source>();
        _plan = new Plan(asked, sources, store, problem);
        _states = new Dictionary<Source, SourceState>();
        _status = problem ?? Summary(_plan);
    }

    // What's chosen, before anything is pressed: everyone sees what it takes and what the licenses are.
    private static string Summary(Plan plan)
    {
        var onDisk = plan.Sources.Count(plan.Store.OnDisk);
        var licenses = string.Join(", ", plan.Sources.Select(s => s.ShortLicense).Distinct());
        return $"{plan.Names}: {plan.Sources.Count} sources, about {Sizes.Text(plan.Sources.Sum(s => s.Size))}, {onDisk} on disk. Licenses: {licenses}. Press Licenses to read them.";
    }

    private void ShowLicenses()
    {
        if (_plan.Problem is not null) return;
        try
        {
            var page = LicensesPage.Write(_plan.Store, _plan.Languages, _plan.Sources, _states);
            _openPage(page);
            if (!_work.InProgress) _status = $"Licenses: {page}";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            _status = $"Couldn't open the licenses page: {e.Message}";
        }
    }

    private static void OpenInBrowser(string page) => Process.Start(new ProcessStartInfo(page) { UseShellExecute = true })?.Dispose();

    private void Start(Func<Plan, bool, CancellationToken, Outcome> run, bool keepSources)
    {
        var plan = _plan;
        _progress = 0f;
        _live = "Starting...";
        _work.Start(cancellation =>
        {
            try
            {
                return run(plan, keepSources, cancellation);
            }
            catch (OperationCanceledException)
            {
                return new Outcome(Stopped, false);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return new Outcome($"Stopped by a problem with {plan.Store.Folder}: {e.Message}", false);
            }
        });
    }

    private void Say(float progress, string status)
    {
        Volatile.Write(ref _progress, progress);
        _live = status;
    }

    // What each host has now, for every source.
    private Dictionary<Source, (SourceState State, RemoteFile? Remote, string? Problem)> Ask(Plan plan, Action<int, Source>? onAsking, CancellationToken cancellation)
    {
        var answers = new Dictionary<Source, (SourceState, RemoteFile?, string?)>();
        int asked = 0;
        foreach (var source in plan.Sources)
        {
            onAsking?.Invoke(asked++, source);
            try
            {
                var remote = _downloader.Ask(source, cancellation).GetAwaiter().GetResult();
                answers[source] = (plan.Store.IsCurrent(source, remote) ? SourceState.Current : SourceState.Newer, remote, null);
            }
            catch (SourceGoneException e)
            {
                answers[source] = (SourceState.Gone, null, e.Message);
            }
            catch (HttpRequestException e)
            {
                answers[source] = (SourceState.Unreachable, null, $"{source.Name}: {e.Message}");
            }
        }
        return answers;
    }

    private Outcome CheckSources(Plan plan, bool keepSources, CancellationToken cancellation)
    {
        var answers = Ask(plan, (i, source) => Say((float)i / plan.Sources.Count, $"Checking {i + 1} of {plan.Sources.Count}: {source.Name}"), cancellation);
        var states = answers.ToDictionary(a => a.Key, a => a.Value.State);

        var missing = plan.Sources.Where(s => !plan.Store.OnDisk(s)).ToArray();
        var newer = plan.Sources.Where(s => plan.Store.OnDisk(s) && states[s] == SourceState.Newer).ToArray();
        var failed = answers.Where(a => a.Value.Problem is not null).Select(a => a.Value.Problem!).ToArray();

        var parts = new List<string>();
        if (missing.Length > 0) parts.Add($"{missing.Length} missing");
        if (newer.Length > 0) parts.Add($"{newer.Length} newer ({Sizes.List(newer.Select(s => s.Name).ToArray())})");
        var text = parts.Count > 0
            ? $"{plan.Names}: {string.Join(", ", parts)}. Press Download."
            : failed.Length == 0 ? $"{plan.Names}: every source is on disk and current." : $"{plan.Names}: every source is on disk.";
        if (failed.Length > 0) text += $" Couldn't check: {string.Join(" ", failed)}";
        return new Outcome(text, failed.Length == 0, states);
    }

    private Outcome DownloadSources(Plan plan, bool keepSources, CancellationToken cancellation)
    {
        var answers = Ask(plan, (i, source) => Say(0f, $"Asking the hosts: {source.Name}"), cancellation);
        var states = answers.ToDictionary(a => a.Key, a => a.Value.State);

        var failures = answers.Where(a => a.Value.State is SourceState.Gone or SourceState.Unreachable && !plan.Store.OnDisk(a.Key)).Select(a => a.Value.Problem!).ToList();
        var kept = answers.Where(a => a.Value.State is SourceState.Gone or SourceState.Unreachable && plan.Store.OnDisk(a.Key)).Select(a => a.Key.Name).ToArray();
        // Smallest first: what is quick is done first, and a problem shows early.
        var wanted = answers.Where(a => a.Value.State == SourceState.Newer).Select(a => (Source: a.Key, Remote: a.Value.Remote!)).OrderBy(w => w.Remote.Size ?? w.Source.Size).ToArray();

        long Total(Source source, RemoteFile remote) => remote.Size ?? source.Size;
        long needed = wanted.Sum(w => Total(w.Source, w.Remote) - plan.Store.PartSize(w.Source));
        if (FreeSpace(plan.Store.Folder) is { } free && free < needed)
            return new Outcome($"Not enough disk space: the download needs {Sizes.Text(needed)} and {Sizes.Text(free)} is free. Choose another Folder or free some space.", false, states);

        long all = Math.Max(1, wanted.Sum(w => Total(w.Source, w.Remote)));
        long finished = 0;
        for (int i = 0; i < wanted.Length; i++)
        {
            var (source, remote) = wanted[i];
            var size = Total(source, remote);
            var label = $"Downloading {source.Name}";
            var count = $"({i + 1} of {wanted.Length})";
            var done = finished;
            try
            {
                _downloader.Fetch(source, plan.Store, here => Say((float)((double)(done + here) / all), $"{label}: {Sizes.Text(here)} of {Sizes.Text(size)} {count}"), cancellation).GetAwaiter().GetResult();
                states[source] = SourceState.Current;
            }
            catch (SourceGoneException e)
            {
                states[source] = SourceState.Gone;
                failures.Add(e.Message);
            }
            catch (Exception e) when (e is HttpRequestException or IOException or TimeoutException)
            {
                states[source] = SourceState.Unreachable;
                failures.Add($"{source.Name}: {e.Message}.");
            }
            finished += size;
        }

        var here = plan.Sources.Count(plan.Store.OnDisk);
        if (failures.Count > 0)
            return new Outcome($"{here} of {plan.Sources.Count} sources are on disk. Press Download to try again. {string.Join(" ", failures)}", false, states);
        var note = kept.Length > 0 ? $" Couldn't check {Sizes.List(kept)}: the copies on disk stay." : "";
        return new Outcome($"All {plan.Sources.Count} sources for {plan.Names} are on disk.{note} Press Build.", true, states);
    }

    private static long? FreeSpace(string folder)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(folder));
            return root is { Length: > 0 } ? new DriveInfo(root).AvailableFreeSpace : null;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return null; // a network path, say: the download will tell
        }
    }

    private Outcome BuildPacks(Plan plan, bool keepSources, CancellationToken cancellation)
    {
        var missing = plan.Sources.Where(s => !plan.Store.OnDisk(s)).Select(s => s.Name).ToArray();
        if (missing.Length > 0)
            return new Outcome($"Can't build yet: {missing.Length} {(missing.Length == 1 ? "source is" : "sources are")} missing ({Sizes.List(missing)}). Press Download.", false);
        if (_program is not { } program)
            return new Outcome("The build program isn't here: it comes with the package, in its packbuilder folder, and an exported app doesn't carry it. With the library as a C# project, keep the patch inside the repository and build tools/PackBuilder.", false);

        var clock = Stopwatch.StartNew();
        var failure = PackBuild.Run(program, plan.Store.Folder, plan.Languages, (share, what) => Say(share, $"Building: {what}"), cancellation);
        if (failure is not null) return new Outcome(failure, false);

        var minutes = Math.Max(1, (int)Math.Round(clock.Elapsed.TotalMinutes));
        var text = $"Done: {plan.Names} packs built in {minutes} min, in {Path.Combine(plan.Store.Folder, "packs")}.";
        if (!keepSources)
        {
            foreach (var source in plan.Sources)
                plan.Store.Delete(source);
            text += " The sources were deleted, as Keep Sources is off.";
        }
        return new Outcome(text, true);
    }

    // What's chosen: Problem says why nothing can run, when something's off.
    private sealed record Plan(IReadOnlyList<string> Languages, IReadOnlyList<Source> Sources, SourceStore Store, string? Problem)
    {
        public string Names => Sizes.List(Languages.Select(SourceCatalog.NameOf).ToArray());
    }

    private sealed record Outcome(string Status, bool Succeeded, IReadOnlyDictionary<Source, SourceState>? States = null);
}
