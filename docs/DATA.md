# IPA pronunciation data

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

## Future

Real distribution (download-on-demand / a separate data package) is a release-time concern — see [DESIGN.md §12](DESIGN.md). For now, fetch the data manually.
