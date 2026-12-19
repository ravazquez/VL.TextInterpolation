using VL.Lib.Collections;
using VL.TextInterpolation.Packs;
using Xunit;
using VLPath = VL.Lib.IO.Path;

namespace VL.TextInterpolation.Tests.Packs;

/// <summary>
/// PackFolders says where the packs are, and says nothing about a kind of pack that isn't built, so
/// that a Load (Async) waits for it.
/// </summary>
public sealed class PackFoldersTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "VL.TextInterpolation.Tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    private string Kind(string kind) => Path.Combine(_folder, "packs", kind);

    private void Build(string kind, string file)
    {
        Directory.CreateDirectory(Kind(kind));
        File.WriteAllText(Path.Combine(Kind(kind), file), "a pack");
    }

    private static string Only(Spread<VLPath> paths) => Path.GetFullPath(Assert.Single(paths).ToString()).TrimEnd('\\');

    [Fact]
    public void Says_nothing_until_the_packs_are_built()
    {
        new PackFolders().Update(out var semantic, out var phonetic, out var rarity, out var profanity, _folder.P());

        Assert.Empty(semantic);
        Assert.Empty(phonetic);
        Assert.Empty(rarity);
        Assert.Empty(profanity);
    }

    [Fact]
    public void Says_where_each_kind_is_once_it_is_built()
    {
        var node = new PackFolders(TimeSpan.Zero);
        node.Update(out var semantic, out var phonetic, out var rarity, out var profanity, _folder.P());
        Assert.Empty(semantic);

        Build("semantic", "en.sempack");
        Build("phonetic", "en.txt");
        node.Update(out semantic, out phonetic, out rarity, out profanity, _folder.P());

        Assert.Equal(Kind("semantic"), Only(semantic));
        Assert.Equal(Kind("phonetic"), Only(phonetic));
        Assert.Empty(rarity);
        Assert.Empty(profanity);
    }

    [Fact]
    public void Gives_the_same_spread_while_nothing_changes()
    {
        // A spread is equal only to itself: a new one every look would re-run every Cache it goes into.
        var node = new PackFolders(TimeSpan.Zero);
        Build("profanity", "en.txt");
        node.Update(out _, out _, out _, out var first, _folder.P());
        node.Update(out _, out _, out _, out var again, _folder.P());
        Assert.Same(first, again);

        var moved = _folder + "-moved";
        node.Update(out _, out _, out _, out var elsewhere, moved.P());
        Assert.Empty(elsewhere);
    }

    [Fact]
    public void Credits_alone_are_no_packs()
    {
        Build("rarity", "en.credits.txt");

        new PackFolders().Update(out _, out _, out var rarity, out _, _folder.P());

        Assert.Empty(rarity);
    }

    [Fact]
    public void Does_not_look_at_the_disk_every_frame()
    {
        var node = new PackFolders(TimeSpan.FromHours(1));
        node.Update(out var semantic, out _, out _, out _, _folder.P());
        Build("semantic", "en.sempack");

        node.Update(out semantic, out _, out _, out _, _folder.P());
        Assert.Empty(semantic);

        // A different Folder is looked at right away.
        var moved = _folder + "-moved";
        node.Update(out semantic, out _, out _, out _, moved.P());
        Assert.Empty(semantic);
        node.Update(out semantic, out _, out _, out _, _folder.P());
        Assert.Equal(Kind("semantic"), Only(semantic));
    }

    [Fact]
    public void Empty_Folder_means_PackBuilders_own_default()
    {
        Assert.Equal(PackBuilder.DefaultFolder, PackBuilder.FolderIn(null));
        Assert.Equal(PackBuilder.DefaultFolder, PackBuilder.FolderIn(VLPath.Default));
    }
}
