using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>Both travel modes with their own settings, for theories that must hold in each.</summary>
public static class Modes
{
    public static TheoryData<TravelMode> Both => new() { new Gradient(), new Walk() };
}
