using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Tests run on the project's real data. Missing data is a FAILURE, never a skip — a green run
/// must mean the real packs and pronunciation files were actually exercised (docs/DATA.md).
/// </summary>
internal static class RealData
{
    public static void Require(bool present, string message)
    {
        if (!present)
            Assert.Fail($"{message} — tests run on real data and never skip; build it per docs/DATA.md.");
    }
}
