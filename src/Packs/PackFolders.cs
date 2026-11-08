using VL.Core.Import;
using VL.Lib.Collections;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Packs;

/// <summary>
/// PackFolders: where the packs are, for each kind of pack, ready to plug into a Load's Paths. A
/// patch that takes its folders from here works on any machine where PackBuilder has built the
/// packs, wherever that is. Empty Folder means PackBuilder's own default.
/// </summary>
[ProcessNode(Name = "PackFolders", Category = "TextInterpolation.Packs", Tags = "path,location,data")]
public sealed class PackFolders
{
    private string? _folder;
    private Spread<VLPath> _semantic = Spread<VLPath>.Empty;
    private Spread<VLPath> _phonetic = Spread<VLPath>.Empty;
    private Spread<VLPath> _rarity = Spread<VLPath>.Empty;
    private Spread<VLPath> _profanity = Spread<VLPath>.Empty;

    /// <param name="semantic">The folder of the semantic packs, for Semantic's Load.</param>
    /// <param name="phonetic">The folder of the phonetic packs, for Phonetic's Load.</param>
    /// <param name="rarity">The folder of the rarity packs, for Rarity's Load.</param>
    /// <param name="profanity">The folder of the profanity packs, for Profanity's Load.</param>
    /// <param name="folder">The Folder given to PackBuilder. Empty = %LOCALAPPDATA%\VL.TextInterpolation.</param>
    public void Update(out Spread<VLPath> semantic, out Spread<VLPath> phonetic, out Spread<VLPath> rarity, out Spread<VLPath> profanity,
        VLPath? folder = null)
    {
        var folderNow = PackBuilder.FolderIn(folder);
        if (folderNow != _folder)
        {
            _folder = folderNow;
            _semantic = Of("semantic");
            _phonetic = Of("phonetic");
            _rarity = Of("rarity");
            _profanity = Of("profanity");
        }
        semantic = _semantic;
        phonetic = _phonetic;
        rarity = _rarity;
        profanity = _profanity;
    }

    private Spread<VLPath> Of(string kind) => new[] { new VLPath(Path.Combine(_folder!, PackBuild.PacksFolder, kind)) }.ToSpread();
}
