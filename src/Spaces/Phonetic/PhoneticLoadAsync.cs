using VL.Core.Import;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// Load (Async): <see cref="Phonetic.Load"/> in the background, so the patch never waits for it.
/// It loads again whenever Paths or Languages change; Output keeps the last loaded space until the
/// new one is ready (nothing until the first one is). In Progress is on while loading, On
/// Completed for the one frame a load finishes. A load that fails shows its error on the node,
/// as Load does. Given no Paths it waits, and loads as soon as it gets some, so a patch can wait
/// for packs that aren't built yet.
/// </summary>
[ProcessNode(Name = "Load (Async)", Category = "TextInterpolation.Spaces.Phonetic", Tags = "sound,pronunciation,ipa")]
public sealed class PhoneticLoadAsync : IDisposable
{
    private readonly BackgroundWork<Phonetic> _work = new();
    private string[]? _paths;
    private string[]? _languages;

    /// <param name="paths">The phonetic packs, one per language, or a folder holding them. None: wait.</param>
    /// <param name="languages">Which of the loaded languages to keep; empty = all.</param>
    /// <param name="output">The last space loaded; nothing until the first load is done.</param>
    /// <param name="inProgress">On while loading.</param>
    /// <param name="onCompleted">On for the one frame a load finishes.</param>
    public void Update(IReadOnlyList<VLPath> paths, IReadOnlyList<string>? languages,
        out Phonetic? output, out bool inProgress, out bool onCompleted)
    {
        var pathsNow = (paths ?? Array.Empty<VLPath>()).Select(p => p.ToString()).ToArray();
        var languagesNow = (languages ?? Array.Empty<string>()).ToArray();
        if (_paths is null || !pathsNow.SequenceEqual(_paths) || !languagesNow.SequenceEqual(_languages!))
        {
            _paths = pathsNow;
            _languages = languagesNow;
            if (pathsNow.Length > 0)
                _work.Start(_ => Phonetic.Load(paths!, languages));
            else
                _work.Clear();
        }
        onCompleted = _work.Poll();
        output = _work.Result;
        inProgress = _work.InProgress;
    }

    public void Dispose() => _work.Dispose();
}
