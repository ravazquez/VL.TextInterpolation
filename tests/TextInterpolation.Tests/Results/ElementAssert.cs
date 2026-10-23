using VL.TextInterpolation.Results;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>What a renderer relies on in every result: each element sits exactly where the text shows it.</summary>
internal static class ElementAssert
{
    /// <summary>
    /// Each element's text is found in the result's text at its Start; elements come in text order
    /// and never overlap; only spaces and line breaks lie between them.
    /// </summary>
    public static void SitInTheText(TextResult result)
    {
        int end = 0;
        foreach (var element in result.Elements)
        {
            Assert.True(element.Start >= end,
                $"'{element.Text}' at {element.Start} overlaps the element before it (ending at {end}) in '{result.Text}'");
            var gap = result.Text[end..element.Start];
            Assert.True(string.IsNullOrWhiteSpace(gap), $"'{gap}' before '{element.Text}' belongs to no element in '{result.Text}'");
            Assert.Equal(element.Text, result.Text.Substring(element.Start, element.Length));
            end = element.Start + element.Length;
        }
        Assert.True(string.IsNullOrWhiteSpace(result.Text[end..]), $"'{result.Text[end..]}' at the end belongs to no element");
    }
}
