# Dictionaries

A **data backend** for the word spaces: it loads word lists and answers vocabulary
queries (`Contains`, `GetNeighbors`, `GetByLength`). It does **no pathfinding** — the
`Navigator` is the only pathfinder (see docs/DESIGN.md). `OrthographicSpace` and
`GlyphSpace` are backed by an `IWordDictionary`; its bigram index is the preprocessor
that keeps their `Propose` fast.

## Loading

```csharp
// From a file (format auto-detected by extension/content)
var dict = WordDictionaries.Load(@"C:\dictionaries\en_US.dic");

// From words you already have
var custom = WordDictionaries.FromWords(new[] { "vvvv", "gamma", "fuse" });

// Everything in a folder, merged
var merged = WordDictionaries.LoadFolderCombined(@"C:\dictionaries");
```

Then hand it to a space: `new OrthographicSpace(dict)`.

## Supported formats

- **Plain text** (`.txt`, `.words`, `.list`) — one word per line, `#` comments ignored.
- **IPA tab-separated** (`word<TAB>/ipa/`) — word list side of ipa-dict files.
- **Hunspell** (`.dic`) — reads the word list (affix expansion not implemented).

Language/region are inferred from filenames (`en_US.dic` → en/US); override via
`DictionaryLoadOptions`. Add formats by implementing `IWordDictionaryProvider` and
calling `WordDictionaries.RegisterProvider`.

## Shaping a vocabulary

```csharp
var combined = WordDictionaries.Combine(english, custom);
var fives    = WordDictionaries.FilterByLength(dict, 5);
var filtered = WordDictionaries.Filter(dict, w => !banned.Contains(w));
var clean    = WordDictionaries.Subtract(dict, profanity);
var shared   = WordDictionaries.Intersect(new[] { english, german });
```

`LazyDictionary` defers loading until first use; `PerformantDictionary` adds the
bigram index and caching (spaces build one automatically via
`WeightedEditDistanceSpace`).

## Data

No dictionary data is committed to this repo — `src/Data/` is gitignored; see
[docs/DATA.md](../../../docs/DATA.md). Good sources:

- **Hunspell:** [wooorm/dictionaries](https://github.com/wooorm/dictionaries) (normalized UTF-8, regional variants), [LibreOffice/dictionaries](https://github.com/LibreOffice/dictionaries)
- **IPA:** [open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict)
