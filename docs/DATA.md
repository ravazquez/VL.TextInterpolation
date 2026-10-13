# External data

The data-backed spaces depend on external data — large, gitignored under `src/Data/`, dropped in locally (or fetched). Two datasets: **IPA** (PhoneticSpace) and **embeddings** (SemanticSpace), plus the **wordlists/lemma lists** used to curate the semantic vocabulary.

## IPA pronunciation data (PhoneticSpace)

The phonetic engine needs IPA (International Phonetic Alphabet) dictionaries. These files are **large (~60 MB total) and intentionally not committed** — `src/Data/` is gitignored.

Place [open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict) `*.txt` files in:

    src/Data/processed/ipa-dict/

Point the engine at the directory explicitly (`PhoneticSpace.Load(dir, …)` or `PhoneticSpace.SetDataPath`); there is no auto-detection. These are the files the project was built against:

Runtime files in `src/Data/processed/ipa-dict/` are named by plain language code —
one file per language, every language equal:

| file   | language   | origin |
| ------ | ---------- | ------ |
| en.txt | English    | ipa-dict en_US |
| de.txt | German     | ipa-dict de |
| es.txt | Spanish    | ipa-dict es_ES |
| fr.txt | French     | ipa-dict fr_FR |
| it.txt | Italian    | WikiPron ita_latn (converted) |
| ru.txt | Russian    | WikiPron rus_cyrl (converted) |
| pt.txt | Portuguese | ipa-dict pt_BR |

Each `sources/` directory carries a `SOURCES.txt` with the exact upstream links and licenses.

Format is the ipa-dict TSV: `word` then a tab then `/ipa/, /ipa2/`.

**Russian is not in ipa-dict** — `ru.txt` is converted from [WikiPron](https://github.com/CUNY-CL/wikipron)'s Wiktionary scrape (`data/scrape/tsv/rus_cyrl_narrow.tsv`, CC BY-SA like all Wiktionary-derived data): join the space-separated phones, strip tie bars and superscript parens, keep the first pronunciation per word, emit `word<TAB>/ipa/`. (~403k words. The phonetic engine understands the Russian inventory: alveolo-palatals ɕ ʑ, retroflexes ʂ ʐ, ɨ, velarized ɫ, and ʲ palatalization as a small-step diacritic.)

Without these files the phonetic engine falls back to a letter-to-sound approximation (distance still works, lower quality; no proposals). To use data from another location:

    // A space over specific data (the phonetic sibling of SemanticSpace.Load;
    // graphs are cached per directory, spaces over different data coexist):
    var space = PhoneticSpace.Load(@"C:\path\to\ipa-dict");

    // Curated: raw ipa-dict files carry names/fragments; restricting the space to a
    // curated vocabulary (e.g. a semantic pack's words) gives performance-grade journeys:
    var curated = PhoneticSpace.Load(@"C:\path\to\ipa-dict", semantic.Vectors.Words);

**Selecting languages is first-class** — the data files are per-language, and every space can
engage exactly the languages a piece calls for, from the same full-quality data in place:

    // Sound space over English+Spanish only (files are per-language):
    var sound = PhoneticSpace.Load(dataDir, vocabulary, files: new[] { "en_US.txt", "es_ES.txt" });

    // Meaning space restricted to Spanish+English, from one multilingual pack:
    var meaning = SemanticSpace.Load(pack).ForLanguages("es", "en");

Unselected languages cannot leak into a journey — their words are simply not in the space.

    // Or redirect where the default `new PhoneticSpace()` looks, before first use:
    PhoneticSpace.SetDataPath(@"C:\path\to\ipa-dict");

## Semantic embeddings (SemanticSpace)

`SemanticSpace` needs cross-lingual word embeddings — **ConceptNet Numberbatch**. Not committed; download once, then preprocess into a pack.

- Source: [commonsense/conceptnet-numberbatch](https://github.com/commonsense/conceptnet-numberbatch) — the multilingual `numberbatch-<version>.txt` puts ~78 languages in one shared vector space.
- **License: CC BY-SA 4.0.** If you redistribute it (or a subset/index derived from it — a `.sempack` counts), keep CC BY-SA and credit Luminoso Technologies. The data ships as a separately-licensed asset; the code stays MIT.
- Unlike the phonetic engine, `SemanticSpace` has **no fallback**: without data it's inert (no proposals, max distance).

### The pack workflow: one pack per language, built in one pass

Never load raw Numberbatch text at runtime. **PackBuilder** reads the published archive
directly (`sources/numberbatch/numberbatch-19.08.txt.gz` — no unpacking) and writes **one
`.sempack` per language** in a single pass: per-language curation (frequency cut + lemma filter +
that language's blocklist, so inflected forms and junk never enter the data), every (spelling,
language) reading kept, a nearest-neighbour index per pack:

    dotnet run --project tools/PackBuilder -c Release -- \
      --source src/Data/sources/numberbatch/numberbatch-19.08.txt.gz \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --lemmas src/Data/sources/lemmas \
      --blocklists tools/PackBuilder/blocklists \
      --top 50000 \
      --out src/Data/processed/numberbatch/{lang}.sempack

`--langs` is an unordered selection; nothing about one language depends on another or on the
order given. A language with no vectors in the source is an error and **no packs are written** —
a build never silently produces an empty pack. Adding a language = fetch its wordlist and lemma
list into `sources/`, add `tools/PackBuilder/blocklists/<lang>.txt`, and include it in `--langs`.

At runtime (or in a patch) you reference exactly the languages a piece engages — one `Load`, a
spread of pack Paths:

    var space = SemanticSpace.Load(new[] { new Path(".../en.sempack"), new Path(".../es.sempack") });

Languages combine **symmetrically**: a spelling that exists in several languages (en *gift* /
de *Gift*) keeps every reading — no priority, no owner. Distances, proposals and journeys are
**identical whatever order the packs are listed in** (the combined store is assembled in one
canonical order); a journey engages whichever reading fits — its endpoints included — by
proximity. `LanguagesOf` reports a shared spelling's full set of languages. Loading the same
language twice is refused. Loading several packs rebuilds the combined neighbour index (all
seven languages: ~2 s).

### Curation data (wordlists + lemma lists)

PackBuilder expects, per language (each optional — a missing one is reported):

- `src/Data/sources/wordlists/<lang>_50k.txt` — frequency-ranked `word count` lines. Source: [hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords) (OpenSubtitles-derived, CC BY-SA 4.0), e.g. `content/2018/en/en_50k.txt`.
- `src/Data/sources/lemmas/lemmatization-<lang>.txt` — `lemma<TAB>form` lines. Source: [michmech/lemmatization-lists](https://github.com/michmech/lemmatization-lists) (ODC-BY). A word that is a form of another lemma is dropped from the vocabulary **unless it is also a lemma itself** (German *Feuer* survives being a form of *feuern*).

- `tools/PackBuilder/blocklists/<lang>.txt` — ours, committed: one vetoed word per line (`#` comments) — slurs, subtitle fragments, junk that real journeys surfaced. A veto applies **to that language only**: vetoing English *sotto* leaves Italian *sotto* ("under") alone.

A missing wordlist keeps all of that language's words; a missing lemma list keeps inflected forms.

Note: `--top` is effectively capped by the wordlist's own length — with a `<lang>_50k.txt` list, `--top 100000` still yields at most ~50k words (PackBuilder prints a note when this happens). For a bigger cut, use a longer frequency list (hermitdave also publishes `_full` lists).

## Future

Real distribution (download-on-demand / a data package) is a release-time concern — see [DESIGN.md](DESIGN.md). For now, fetch the data manually and build packs locally.
