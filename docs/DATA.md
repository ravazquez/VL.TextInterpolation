# External data

The data-backed spaces depend on external data — large, gitignored under `src/Data/`, dropped in locally (or fetched). Two datasets: **pronunciations** (PhoneticSpace) and **embeddings** (SemanticSpace), plus the **wordlists/lemma lists** that curate the vocabulary of both. `src/Data/sources/` holds the downloads exactly as published (each folder has a `SOURCES.txt` with links and licenses); `src/Data/processed/` holds what **PackBuilder** builds from them — the only files the runtime reads. Paths are always explicit; nothing is auto-detected.

## Pronunciations (PhoneticSpace)

One pronunciation source per language, all equal:

| language   | source (`src/Data/sources/…`)                      | built into (`src/Data/processed/ipa-dict/…`) |
| ---------- | -------------------------------------------------- | -------------------------------------------- |
| English    | `ipa-dict/en_US.txt` (open-dict-data/ipa-dict)     | `en.txt` |
| German     | `ipa-dict/de.txt`                                  | `de.txt` |
| Spanish    | `ipa-dict/es_ES.txt`                               | `es.txt` |
| French     | `ipa-dict/fr_FR.txt`                               | `fr.txt` |
| Italian    | `wikipron/ita_latn_broad.tsv` (CUNY-CL/WikiPron)   | `it.txt` |
| Russian    | `wikipron/rus_cyrl_narrow.tsv`                     | `ru.txt` |
| Portuguese | `wikipron/por_latn_bz_broad.tsv` (Brazil)          | `pt.txt` |

[open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict) has no Italian or Russian, and its Brazilian Portuguese list lacks basic words (*noite*, *dia*, *tempo*), so those three come from [WikiPron](https://github.com/CUNY-CL/wikipron)'s Wiktionary scrape (`data/scrape/tsv/`, CC BY-SA).

PackBuilder builds them with **the same curation as the semantic packs** (frequency cut + lemma filter + that language's blocklist — see below), so sound and meaning speak the same vocabulary:

    dotnet run --project tools/PackBuilder -c Release -- \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --lemmas src/Data/sources/lemmas \
      --blocklists tools/PackBuilder/blocklists \
      --top 50000 \
      --ipa-dict en=src/Data/sources/ipa-dict/en_US.txt,de=src/Data/sources/ipa-dict/de.txt,es=src/Data/sources/ipa-dict/es_ES.txt,fr=src/Data/sources/ipa-dict/fr_FR.txt \
      --wikipron it=src/Data/sources/wikipron/ita_latn_broad.tsv,ru=src/Data/sources/wikipron/rus_cyrl_narrow.tsv,pt=src/Data/sources/wikipron/por_latn_bz_broad.tsv \
      --ipa-out src/Data/processed/ipa-dict/{lang}.txt

(Add `--source`/`--out` from the pack workflow below to build packs and pronunciations in one run.) Every source is cleaned the same way — WikiPron phones joined, tie bars and optional-sound parentheses dropped, so German /t͡s/ and Russian /ts/ are the same affricate. Each word keeps **one** pronunciation: of a source's variants, the one closest to all the others (WikiPron lists variants alphabetically, so "first" would often pick a regional one). Russian *ё* is optional in writing, so a pronunciation listed under *ребёнок* also serves the vocabulary's *ребенок*. `--ipa-out` needs a source for every language in `--langs`; a language with no surviving words is an error and **nothing is written**.

The processed format declares its language on every line — `word<TAB>/ipa/<TAB>lang` — so a file says what it contains (nothing is inferred from file names). The runtime refuses anything else, raw sources included.

At runtime you reference exactly the languages a piece engages — one `Load`, a spread of file Paths:

    var sound = PhoneticSpace.Load(new[] { new Path(".../ipa-dict/en.txt"), new Path(".../ipa-dict/fr.txt") });

Languages combine **symmetrically**, exactly as in the semantic space: a spelling in several languages (en *pain* /peɪn/, fr *pain* /pɛ̃/) keeps every reading, a journey engages whichever reading fits (with French loaded, *pain* and *pin* are homophones), `LanguagesOf` reports the full set, load order changes nothing, and loading a language twice is refused. Words outside the loaded files are still scored and charted by a letter-to-sound fallback (Latin letters with Spanish-like values, Cyrillic with Russian values) but never proposed. The engine understands the Russian inventory: alveolo-palatals ɕ ʑ, retroflexes ʂ ʐ, ɨ, velarized ɫ, and ʲ palatalization as a small-step diacritic.

**Selecting languages is first-class** — every space engages exactly the languages a piece calls for, and both data-backed spaces take the same optional selection over what was loaded:

    var sound = PhoneticSpace.Load(files, languages: new[] { "es", "en" });
    var meaning = SemanticSpace.Load(packs, languages: new[] { "es", "en" });

Unselected languages cannot leak into a journey — their words are simply not in the space.

## Semantic embeddings (SemanticSpace)

`SemanticSpace` needs cross-lingual word embeddings — **ConceptNet Numberbatch**. Not committed; download once, then preprocess into a pack.

- Source: [commonsense/conceptnet-numberbatch](https://github.com/commonsense/conceptnet-numberbatch) — the multilingual `numberbatch-<version>.txt` puts ~78 languages in one shared vector space.
- **License: CC BY-SA 4.0.** If you redistribute it (or a subset/index derived from it — a `.sempack` counts), keep CC BY-SA and credit Luminoso Technologies. The data ships as a separately-licensed asset; the code stays MIT.
- Unlike the phonetic space, `SemanticSpace` has **no fallback**: a word outside the loaded packs has no meaning to it (no proposals, max distance).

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

PackBuilder expects, per language (each optional — a missing one is reported); the same curation feeds both the packs and the pronunciation files:

- `src/Data/sources/wordlists/<lang>_50k.txt` — frequency-ranked `word count` lines. Source: [hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords) (OpenSubtitles-derived, CC BY-SA 4.0), e.g. `content/2018/en/en_50k.txt`.
- `src/Data/sources/lemmas/lemmatization-<lang>.txt` — `lemma<TAB>form` lines. Source: [michmech/lemmatization-lists](https://github.com/michmech/lemmatization-lists) (ODC-BY). A word that is a form of another lemma is dropped from the vocabulary **unless it is also a lemma itself** (German *Feuer* survives being a form of *feuern*).

- `tools/PackBuilder/blocklists/<lang>.txt` — ours, committed: one vetoed word per line (`#` comments) — slurs, subtitle fragments, junk that real journeys surfaced. A veto applies **to that language only**: vetoing English *sotto* leaves Italian *sotto* ("under") alone.

A missing wordlist keeps all of that language's words; a missing lemma list keeps inflected forms.

Note: `--top` is effectively capped by the wordlist's own length — with a `<lang>_50k.txt` list, `--top 100000` still yields at most ~50k words (PackBuilder prints a note when this happens). For a bigger cut, use a longer frequency list (hermitdave also publishes `_full` lists).

## Future

Real distribution (download-on-demand / a data package) is a release-time concern — see [DESIGN.md](DESIGN.md). For now, fetch the data manually and build packs locally.
