# External data

The optional add-on packages depend on external data — large, gitignored under `src/Data/`, dropped in locally (or fetched). There are two: **IPA** (Phonetic add-on) and **embeddings** (Semantic add-on).

## IPA pronunciation data (Phonetic add-on)

The phonetic interpolation engine needs IPA (International Phonetic Alphabet) dictionaries. These files are **large (~60 MB total) and intentionally not committed** — `src/Data/` is gitignored.

## What's needed

Place [open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict) `*.txt` files in:

    src/Data/ipa-dict/

The engine auto-loads every `*.txt` it finds there. These are the files the project was built against:

| file      | language        | ~size |
| --------- | --------------- | ----- |
| en_US.txt | English (US)    | 3 MB  |
| de.txt    | German          | 29 MB |
| es_ES.txt | Spanish (Spain) | 16 MB |
| fr_FR.txt | French          | 6 MB  |
| nl.txt    | Dutch           | 4 MB  |
| pt_BR.txt | Portuguese (BR) | 3 MB  |

Format is the ipa-dict TSV: `word` then a tab then `/ipa/, /ipa2/`.

## Pointing elsewhere

Without these files the phonetic engine falls back to rule-based transcription (works, lower quality). To load data from another location at runtime, before first use:

    PhoneticGraphProvider.SetDataPath(@"C:\path\to\ipa-dict");

## Semantic embeddings (Semantic add-on)

`SemanticSpace` needs cross-lingual word embeddings — **ConceptNet Numberbatch**. Not committed; download and subset locally.

- Source: [commonsense/conceptnet-numberbatch](https://github.com/commonsense/conceptnet-numberbatch) — the multilingual `numberbatch-<version>.txt` puts ~78 languages in one shared vector space.
- **License: CC BY-SA 4.0.** If you redistribute it (or a subset/index derived from it), keep CC BY-SA and credit Luminoso Technologies. It ships as a separately-licensed asset of the Semantic add-on; the core stays MIT.
- It's large (GBs). Subset on load to the languages and word count you need:

      var vectors = NumberbatchLoader.Load(@"C:\path\numberbatch.txt",
          languages: new HashSet<string> { "en", "es", "fr" }, maxWords: 50_000);
      var space = new SemanticSpace(vectors);

- Unlike the phonetic engine, `SemanticSpace` has **no fallback**: without data it's inert (no proposals, max distance).

## Future

Real distribution (download-on-demand / a separate data package) is a release-time concern — see [DESIGN.md §12](DESIGN.md). For now, fetch the data manually.
