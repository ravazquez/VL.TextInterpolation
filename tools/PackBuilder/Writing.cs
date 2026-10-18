/// <summary>
/// What the checks need to know about how each language is written. A language that writes every
/// noun capitalized (German) gives a capital letter no meaning: there it marks a noun, not a name —
/// so the dictionary check keeps its own edition's capitalized headwords, and the capitalization
/// check does not run for it.
/// </summary>
static class Writing
{
    private static readonly HashSet<string> NounsCapitalized = new(StringComparer.OrdinalIgnoreCase) { "de" };

    public static bool CapitalizesNouns(string language) => NounsCapitalized.Contains(language);
}
