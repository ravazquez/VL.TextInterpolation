# Dictionary System

The TextInterpolation library uses a flexible, extensible dictionary system that supports multiple formats and allows users to add custom dictionaries.

## Quick Start (vvvv)

```csharp
// Load a dictionary from file (format auto-detected)
var dict = WordDictionaries.Load(@"C:\dictionaries\en_US.dic");

// Check if a word exists
if (dict.Contains("hello")) { ... }

// Find neighbors for word ladder
var neighbors = dict.GetNeighbors("cat", maxEditDistance: 1);
// Returns: ["bat", "car", "cut", "cot", "cab", ...]
```

## Supported Formats

### Plain Text (.txt, .words, .list)

One word per line. Comments starting with `#` are ignored.

```
apple
banana
cherry
```

### IPA Phonetic (.txt with tab-separated format)

Word and IPA transcription separated by tab:

```
hello	həˈloʊ
world	wɜːld
```

### Hunspell (.dic + .aff)

Standard spell-checking dictionaries used by LibreOffice, Firefox, etc.
The library reads the word list from `.dic` files.

## Combining Dictionaries

```csharp
// Load multiple dictionaries
var english = WordDictionaries.Load(@"en_US.dic");
var custom = WordDictionaries.FromWords(new[] { "vvvv", "gamma", "fuse" });

// Combine them
var combined = WordDictionaries.Combine(english, custom);

// Load all dictionaries from a folder
var allDicts = WordDictionaries.LoadFolder(@"C:\dictionaries", recursive: true);
var megaDict = WordDictionaries.LoadFolderCombined(@"C:\dictionaries");
```

## Filtering Dictionaries

```csharp
// Filter by word length (useful for word ladder optimization)
var fiveLetterWords = WordDictionaries.FilterByLength(dict, 5);

// Filter by custom predicate
var noSlang = WordDictionaries.Filter(dict, word => !slangWords.Contains(word));

// Remove specific words
var clean = WordDictionaries.Subtract(dict, profanityList);

// Find words common to multiple dictionaries
var shared = WordDictionaries.Intersect(new[] { englishDict, germanDict });
```

## Adding Custom Formats

Implement `IWordDictionaryProvider` to support new formats:

```csharp
public class CsvDictionaryProvider : IWordDictionaryProvider
{
    public string Name => "CSV Dictionary";
    public IReadOnlyList<string> SupportedExtensions => new[] { ".csv" };

    public bool CanLoad(string path)
    {
        return Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase);
    }

    public IWordDictionary Load(string path, DictionaryLoadOptions? options = null)
    {
        var words = File.ReadAllLines(path)
            .SelectMany(line => line.Split(','))
            .Select(w => w.Trim())
            .Where(w => !string.IsNullOrEmpty(w));

        return new HashSetDictionary(words, Path.GetFileName(path));
    }

    public Task<IWordDictionary> LoadAsync(string path, DictionaryLoadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Load(path, options));
    }
}

// Register your provider
WordDictionaries.RegisterProvider(new CsvDictionaryProvider());
```

## Language Detection

Dictionaries automatically detect language and region from filenames:

- `en_US.dic` → Language: "en", Region: "US"
- `de.txt` → Language: "de", Region: null
- `spanish.words` → Language: "es", Region: null

Override with `DictionaryLoadOptions`:

```csharp
var dict = WordDictionaries.Load("words.txt", new DictionaryLoadOptions
{
    Language = "fr",
    Region = "CA",
    Name = "Quebec French"
});
```

## Lazy Loading

For large dictionaries that may not always be needed:

```csharp
var lazy = new LazyDictionary(@"C:\huge_dictionary.dic");

// Dictionary not loaded yet
Console.WriteLine(lazy.IsLoaded); // false

// First access loads the dictionary
if (lazy.Contains("test")) { ... }

Console.WriteLine(lazy.IsLoaded); // true
```

## Phonetic Dictionaries

For IPA-based phonetic spaces:

```csharp
var phoneticDict = WordDictionaries.Load(@"en_US.txt") as IPhoneticDictionary;

if (phoneticDict != null)
{
    var pronunciations = phoneticDict.GetPronunciations("read");
    // Returns: ["/riːd/", "/rɛd/"] (present and past tense)
}
```

## Recommended Dictionary Sources

### Hunspell Dictionaries (92 languages)

- **wooorm/dictionaries**: https://github.com/wooorm/dictionaries
  - Normalized UTF-8
  - Regional variants (es-MX, en-GB, de-AT, etc.)

### LibreOffice Dictionaries

- https://github.com/LibreOffice/dictionaries
- 75+ languages, actively maintained

### IPA Dictionaries

- Included in `src/Data/ipa-dict/`: en_US, de, es_ES, fr_FR, nl, pt_BR
