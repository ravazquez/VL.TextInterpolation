using VL.Core.Import;
using VL.Lib.Collections;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Packs;

/// <summary>
/// PackFolders: where the packs are, for each kind of pack, ready to plug into a Load's Paths. A
/// patch that takes its folders from here works on any machine where PackBuilder has built the
/// packs, wherever that is. Empty Folder means PackBuilder's own default. An output stays empty
/// until packs of its kind exist, so a Load (Async) waits for them and starts by itself once
/// they are built.
/// </summary>
[ProcessNode(Name = "PackFolders", Category = "TextInterpolation.Packs", Tags = "path,location,data")]
public sealed class PackFolders
{
    private readonly long _lookEvery;
    private long _nextLook;
    private string? _folder;
    private Spread<VLPath> _semantic = Spread<VLPath>.Empty;
    private Spread<VLPath> _phonetic = Spread<VLPath>.Empty;
    private Spread<VLPath> _rarity = Spread<VLPath>.Empty;
    private Spread<VLPath> _profanity = Spread<VLPath>.Empty;

    public PackFolders() : this(TimeSpan.FromSeconds(1))
    {
    }

    // How often it looks at the disk, for the tests.
    internal PackFolders(TimeSpan lookEvery) => _lookEvery = (long)lookEvery.TotalMilliseconds;

    /// <param name="semantic">The folder of the semantic packs, for Semantic's Load. Empty until they are built.</param>
    /// <param name="phonetic">The folder of the phonetic packs, for Phonetic's Load. Empty until they are built.</param>
    /// <param name="rarity">The folder of the rarity packs, for Rarity's Load. Empty until they are built.</param>
    /// <param name="profanity">The folder of the profanity packs, for Profanity's Load. Empty until they are built.</param>
    /// <param name="folder">The Folder given to PackBuilder. Empty = %LOCALAPPDATA%\VL.TextInterpolation.</param>
    public void Update(out Spread<VLPath> semantic, out Spread<VLPath> phonetic, out Spread<VLPath> rarity, out Spread<VLPath> profanity,
        VLPath? folder = null)
    {
        var folderNow = PackBuilder.FolderIn(folder);
        var now = Environment.TickCount64;
        if (folderNow != _folder || now >= _nextLook)
        {
            _folder = folderNow;
            _nextLook = now + _lookEvery;
            _semantic = Built("semantic", _semantic);
            _phonetic = Built("phonetic", _phonetic);
            _rarity = Built("rarity", _rarity);
            _profanity = Built("profanity", _profanity);
        }
        semantic = _semantic;
        phonetic = _phonetic;
        rarity = _rarity;
        profanity = _profanity;
    }

    // What is built of a kind now: the same spread as before while that hasn't changed, because a
    // spread is equal only to itself, and a new one every look would re-run every Cache it goes into
    // (a Rarity or Profanity Load in a Cache, and each navigator after it, once a second).
    private Spread<VLPath> Built(string kind, Spread<VLPath> before)
    {
        var folder = Path.Combine(_folder!, PackBuild.PacksFolder, kind);
        var extension = SourceCatalog.Kinds.First(k => k.Kind == kind).Extension;
        if (!PackFiles.Holds(folder, extension)) return Spread<VLPath>.Empty;
        var now = new VLPath(folder);
        return before.Count == 1 && before[0].Equals(now) ? before : new[] { now }.ToSpread();
    }
}
