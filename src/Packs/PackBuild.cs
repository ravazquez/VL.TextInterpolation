using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using VL.Core;

namespace VL.TextInterpolation.Packs;

/// <summary>
/// Runs a build: the PackBuilder program (tools/PackBuilder, in the package's <c>packbuilder</c>
/// folder) as a process of its own at low priority, so vvvv's frame rate never notices it, a crash
/// in it can't take vvvv down and Abort is instant. It builds into a staging folder; the packs take
/// their places only once all of them are there, so a failed or stopped build leaves the packs you
/// have untouched.
/// </summary>
internal static partial class PackBuild
{
    private const string PackageId = "VL.TextInterpolation";
    private const string ProgramFolder = "packbuilder";
    private const string ProgramName = "PackBuilder.exe";
    internal const string PacksFolder = "packs";
    private const string Staging = PacksFolder + "/.building";
    private const string Log = PacksFolder + "/build.log";

    /// <summary>
    /// The folder holding the build program, looked for from each place it can be near: where this
    /// library was loaded from, where vvvv says the package is, and where the running patch is. The
    /// last is for a patch using the library as a C# project: vvvv then compiles it and loads it
    /// from memory, so it has no location and is no package. Null when it isn't there, as in an
    /// exported app.
    /// </summary>
    public static string? FindProgram()
    {
        var location = typeof(PackBuild).Assembly.Location;
        return Search(location.Length > 0 ? Path.GetDirectoryName(location) : null)
            ?? Search(AskVvvv(host => host.GetPackagePath(PackageId)))
            ?? Search(AskVvvv(host => host.AppBasePath));
    }

    /// <summary>The build program's folder, in this folder or in one above it; null when there is none.</summary>
    internal static string? Search(string? start)
    {
        for (var folder = start; !string.IsNullOrEmpty(folder); folder = Path.GetDirectoryName(folder))
        {
            var candidate = Path.Combine(folder, ProgramFolder);
            if (IsProgram(candidate))
                return candidate;
        }
        return null;
    }

    // The program with its lists: an app that merely has the same name doesn't count.
    private static bool IsProgram(string folder)
        => File.Exists(Path.Combine(folder, ProgramName)) && Directory.Exists(Path.Combine(folder, "blocklists"));

    private static string? AskVvvv(Func<AppHost, string?> question)
    {
        try
        {
            return AppHost.CurrentOrGlobal is { } host ? question(host) : null;
        }
        catch (InvalidOperationException)
        {
            return null; // not running in vvvv
        }
    }

    /// <summary>Builds the packs of these languages from the sources in the folder.</summary>
    /// <param name="program">The folder holding the build program.</param>
    /// <param name="folder">The folder holding sources/, and packs/ when done.</param>
    /// <param name="languages">The languages to build.</param>
    /// <param name="report">Told the share done so far and what's going on.</param>
    /// <param name="cancellation">Stops the build and leaves the packs as they were.</param>
    /// <returns>Null when every pack is in place; otherwise what went wrong.</returns>
    public static string? Run(string program, string folder, IReadOnlyList<string> languages, Action<float, string> report, CancellationToken cancellation)
    {
        var staging = Path.Combine(folder, Staging.Replace('/', Path.DirectorySeparatorChar));
        if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        Directory.CreateDirectory(staging);
        try
        {
            var failure = RunProgram(program, folder, languages, report, cancellation);
            if (failure is not null) return failure;
            var missing = Expected(languages).Where(file => !File.Exists(Path.Combine(staging, file))).ToArray();
            if (missing.Length > 0)
                return $"The build finished without {missing[0]}; your packs are untouched. See {Log}.";

            var packs = Path.Combine(folder, PacksFolder);
            foreach (var file in Expected(languages))
            {
                var target = Path.Combine(packs, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(Path.Combine(staging, file), target, overwrite: true);
            }
            return null;
        }
        finally
        {
            try
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            }
            catch (IOException)
            {
                // Left behind by a process still closing; the next build clears it.
            }
        }
    }

    // Every file a build of these languages leaves: a pack and its credits per kind and language.
    private static IEnumerable<string> Expected(IReadOnlyList<string> languages)
    {
        foreach (var (kind, extension) in SourceCatalog.Kinds)
            foreach (var language in languages)
            {
                yield return Path.Combine(kind, language + extension);
                yield return Path.Combine(kind, language + ".credits.txt");
            }
    }

    private static string? RunProgram(string program, string folder, IReadOnlyList<string> languages, Action<float, string> report, CancellationToken cancellation)
    {
        var start = new ProcessStartInfo(Path.Combine(program, ProgramName))
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in SourceCatalog.BuildArguments(languages, program, Staging))
            start.ArgumentList.Add(argument);
        // The program runs on the same .NET as vvvv, wherever that is installed.
        var runtime = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", ".."));
        if (File.Exists(Path.Combine(runtime, "dotnet.exe")))
            start.Environment["DOTNET_ROOT"] = runtime;

        var logPath = Path.Combine(folder, Log.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        using var log = new StreamWriter(logPath, append: false, new UTF8Encoding(false)) { AutoFlush = true };
        var logLock = new object();
        string? error = null;

        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, line) =>
        {
            if (line.Data is not { } text) return;
            lock (logLock) log.WriteLine(text);
            var stage = StageLine().Match(text);
            if (stage.Success)
                report(int.Parse(stage.Groups[1].Value) / 100f, stage.Groups[2].Value);
        };
        process.ErrorDataReceived += (_, line) =>
        {
            if (line.Data is not { } text) return;
            lock (logLock) log.WriteLine(text);
            if (text.StartsWith("error: ", StringComparison.Ordinal)) error ??= text["error: ".Length..];
            else if (text.StartsWith("Unhandled exception", StringComparison.Ordinal)) error ??= text;
        };
        try
        {
            process.Start();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException)
        {
            return $"The build program didn't start: {e.Message}";
        }
        try
        {
            process.PriorityClass = ProcessPriorityClass.BelowNormal;
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Too quick to have its priority lowered: nothing lost.
        }
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using (cancellation.Register(() =>
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // It had just ended.
            }
        }))
            process.WaitForExit();

        cancellation.ThrowIfCancellationRequested();
        if (process.ExitCode == 0) return null;
        return $"The build failed, and your packs are untouched: {error ?? $"exit code {process.ExitCode}"}. The whole report is in {Log}.";
    }

    // How the program says how far along it is: "[ 42%] Reading Numberbatch".
    [GeneratedRegex(@"^\[\s*(\d+)%\] (.+)$")]
    private static partial Regex StageLine();
}
