namespace VL.TextInterpolation.Phonetics;

/// <summary>
/// Parses the open-dict-data/ipa-dict format (word[TAB]/ipa/) — the one external phonetic
/// data source (docs/DATA.md). Filters junk entries (abbreviations, fragments) on the way in.
/// </summary>
internal static class IpaDataLoader
{
    /// <summary>
    /// Loads IPA data from the open-dict-data/ipa-dict format.
    /// Format: word[TAB]/ipa/, /ipa2/  (multiple pronunciations possible)
    /// Files from: https://github.com/open-dict-data/ipa-dict
    /// </summary>
    public static Dictionary<string, string> LoadIpaDictFile(string filePath)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var tabIndex = line.IndexOf('\t');
            if (tabIndex > 0)
            {
                string originalWord = line[..tabIndex].Trim();
                string word = originalWord.ToLowerInvariant();
                string ipaField = line[(tabIndex + 1)..].Trim();

                // Extract first pronunciation - format: /ipa/, /ipa2/
                // Take first one (before comma if multiple)
                var commaIndex = ipaField.IndexOf(',');
                if (commaIndex > 0)
                    ipaField = ipaField[..commaIndex];

                // Remove /slashes/
                string ipa = ipaField.Trim().Trim('/');

                // Validate word - filter out junk entries (pass original for case check)
                if (!string.IsNullOrEmpty(word) && !string.IsNullOrEmpty(ipa) && IsValidWord(originalWord))
                {
                    result[word] = ipa;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Validates that a word is suitable for phonetic interpolation.
    /// Filters out abbreviations, single letters with punctuation, prefixes/suffixes, and other junk.
    /// </summary>
    private static bool IsValidWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
            return false;

        // Single letters: only allow known single-letter words (articles, conjunctions, pronouns)
        // Not letter names like "a" (the letter), "e" (the letter), etc.
        if (word.Length == 1)
        {
            char c = char.ToLowerInvariant(word[0]);
            // Known single-letter words:
            // "a" - English article, Spanish/Portuguese preposition
            // "i" - English pronoun
            // "o" - Spanish/Portuguese/Italian conjunction "or", article
            // "y" - Spanish conjunction "and"
            // "e" - Spanish/Portuguese/Italian conjunction "and"
            // "u" - Spanish conjunction "or" (before o/ho)
            return c is 'a' or 'i' or 'o' or 'y' or 'e' or 'u';
        }

        // Filter out entries like "a.", "b.", "u.", "t." (single letter + punctuation)
        if (word.Length == 2 && char.IsLetter(word[0]) && !char.IsLetter(word[1]))
            return false;

        // Filter out entries that are mostly punctuation or numbers
        int letterCount = word.Count(char.IsLetter);
        if (letterCount < word.Length / 2)
            return false;

        // Filter out entries that end with just a dot (abbreviations like "mr.", "dr.")
        // unless they're longer words
        if (word.EndsWith('.') && word.Length <= 4)
            return false;

        // Filter out entries with multiple consecutive dots or unusual punctuation
        if (word.Contains("..") || word.Contains("--"))
            return false;

        // Filter out prefix entries (ending with hyphen like "di-", "pre-", "anti-")
        // These are word fragments, not standalone words
        if (word.EndsWith('-'))
            return false;

        // Filter out suffix entries (starting with hyphen like "-tion", "-ing")
        if (word.StartsWith('-'))
            return false;

        // Filter out all-caps abbreviations (like "DP", "USA", "NATO")
        // Allow if it's a single letter word that passed earlier checks
        if (word.Length >= 2 && word.All(c => !char.IsLetter(c) || char.IsUpper(c)))
            return false;

        return true;
    }
}
