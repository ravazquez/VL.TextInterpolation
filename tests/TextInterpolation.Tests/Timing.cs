using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>The tests that measure time: they run alone, never alongside other tests.</summary>
[CollectionDefinition(nameof(Timing), DisableParallelization = true)]
public class Timing
{
}
