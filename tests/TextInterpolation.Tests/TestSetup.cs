using System.Runtime.CompilerServices;
using VL.TextInterpolation.Phonetics;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Points the phonetic engine at a tiny IPA fixture BEFORE anything touches the graph, so the
/// suite exercises real data-loading behaviour without paying the full ~1.9M-word load (~9s)
/// on every run. Tests that need specific pronunciations use words from the fixture; everything
/// else falls back to rule-based transcription, same as production without data.
/// </summary>
internal static class TestSetup
{
    [ModuleInitializer]
    internal static void UseMiniIpaFixture()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "Resources", "ipa-mini");
        if (Directory.Exists(dir))
            PhoneticGraphProvider.SetDataPath(dir);
    }
}
