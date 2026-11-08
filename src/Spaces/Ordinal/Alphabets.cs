namespace VL.TextInterpolation.Spaces;

/// <summary>
/// The alphabets behind <see cref="Ordinal.Alphabet"/>, one per supported language: the
/// language's own letters in alphabetical order. Latin-script languages have the 26 Latin
/// letters plus every letter the language writes with a mark, each placed right after the
/// letter it marks (ñ after n, ä after a, é after e) — so a marked letter is one step from its
/// base. Russian has its 33 letters. Every supported language has one; none is a default.
/// </summary>
internal static class Alphabets
{
    private static readonly Dictionary<string, string> ByLanguage = new(StringComparer.OrdinalIgnoreCase)
    {
        ["de"] = "aäbcdefghijklmnoöpqrsßtuüvwxyz",
        ["en"] = "abcdefghijklmnopqrstuvwxyz",
        ["es"] = "aábcdeéfghiíjklmnñoópqrstuúüvwxyz",
        ["fr"] = "aàâæbcçdeéèêëfghiîïjklmnoôœpqrstuùûüvwxyÿz",
        ["it"] = "aàbcdeèéfghiìíîjklmnoòópqrstuùúvwxyz",
        ["pt"] = "aáâãàbcçdeéêfghiíjklmnoóôõpqrstuúvwxyz",
        ["ru"] = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя",
    };

    /// <summary>The languages that have a built-in alphabet.</summary>
    public static IReadOnlyCollection<string> Languages => ByLanguage.Keys;

    /// <summary>The letters of <paramref name="language"/>'s alphabet, in order.</summary>
    public static string Of(string language)
        => ByLanguage.TryGetValue(language ?? string.Empty, out var letters)
            ? letters
            : throw new ArgumentException(
                $"No alphabet for '{language}'. Built in: {string.Join(", ", ByLanguage.Keys.Order(StringComparer.Ordinal))}.",
                nameof(language));
}
