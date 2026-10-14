# External data

The data-backed spaces depend on external data — large, gitignored under `src/Data/`, dropped in locally (or fetched). Two datasets: **pronunciations** (Phonetic) and **embeddings** (Semantic), plus the **frequency and lemma lists** that curate the vocabulary of both. `src/Data/sources/` holds the downloads exactly as published, each folder named after its dataset (each has a `SOURCES.txt` with links and licenses); `src/Data/processed/` holds the **packs** PackBuilder builds from them — one per language per space (or affinity), in a folder named after what reads it (`processed/phonetic/`, `processed/semantic/`, `processed/rarity/`) — the only data files the library reads. Paths are always explicit; nothing is auto-detected.

## The dictionary check (Wiktionary)

The frequency lists come from film and TV subtitles: good at telling how common a word is in
everyday speech, bad at telling whether something is a word of that language at all — character
names (*quinn*) and other languages' lines (*hora* in an English film) are frequent too. So
PackBuilder checks every word against Wiktionary first: **a word stays in a language only if
Wiktionary lists it in that language as a real word or as one of a real word's inflected forms**
— a noun, verb, adjective, … — not only as a proper noun (a name) and not only as a misspelling.
*Rose*, *will* and *grace* stay (they are also ordinary words); *quinn* and *judah* go. Months and
weekdays are the one exception: English capitalizes them, so Wiktionary files *April* and *Monday*
as proper nouns, but they are everyday words (Spanish *abril* and *lunes* are plain nouns) — a
proper noun Wiktionary files under a language's Months or Days of the week counts as a word. The
frequency lists then only rank words.

Sources: kaikki.org's machine-readable extracts of **seven Wiktionary editions** — English,
Spanish, German, French, Italian, Russian and Portuguese — one folder each
(`sources/wiktionary/<edition>/raw-wiktextract-data.jsonl.gz`, ~4.5 GB together, read without
unpacking), all in one shared part-of-speech scheme. **Every language is checked against the
English edition and against its own edition**, so the check is the same for every language. The
English edition, which describes every language with the same care, decides every spelling it
knows — word, inflected form, name or misspelling. A language's own edition adds only the words
the English one does not know at all — German compounds like *Krankenakte*, Portuguese
derivations like *clandestinidade* — and only for its own language: the native editions file
names as plain nouns (the Russian edition's *Джон*, *Москва*; so a capitalized headword counts
there only in German, which capitalizes every noun), keep oddities (the French edition's *the*, a
colloquial anglicism), and their pages about other languages are thin. Only true inflections
count as forms — forms tagged with what they inflect for (case, number, tense, person) — not the
alternative spellings and abbreviations the tables also list (*Black Jack* for *Blackjack*, *OK*). Inflected forms
come from the editions' inflection tables (*хорошего*, *liberi*, *lisons*), so the rarity packs
keep ranking inflected words (an expression's table — *John Doe*, *London Eye* — adds nothing).
License: CC BY-SA 4.0. Give all seven to any PackBuilder run, each as edition=file:

    --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=src/Data/sources/wiktionary/es/raw-wiktextract-data.jsonl.gz,de=src/Data/sources/wiktionary/de/raw-wiktextract-data.jsonl.gz,fr=src/Data/sources/wiktionary/fr/raw-wiktextract-data.jsonl.gz,it=src/Data/sources/wiktionary/it/raw-wiktextract-data.jsonl.gz,ru=src/Data/sources/wiktionary/ru/raw-wiktextract-data.jsonl.gz,pt=src/Data/sources/wiktionary/pt/raw-wiktextract-data.jsonl.gz

It applies to every pack the run builds (semantic, phonetic, rarity). Words are matched lowercased
(Wiktionary keeps German nouns capitalized) and without stress marks (Russian tables mark stress:
*хоро́шего*), Russian with ё read as е too. A spelling the subtitles mean in another language can
still pass when it is also a word here: *hora* and *gato* stay English (Wiktionary lists both as
English nouns) — the blocklists are for those.

## Phonetic packs

One pronunciation source per language, all equal:

| language   | source (`src/Data/sources/…`)                      | phonetic pack (`src/Data/processed/phonetic/…`) |
| ---------- | -------------------------------------------------- | -------------------------------------------- |
| English    | `ipa-dict/en_US.txt` (open-dict-data/ipa-dict)     | `en.txt` |
| German     | `ipa-dict/de.txt`                                  | `de.txt` |
| Spanish    | `ipa-dict/es_ES.txt`                               | `es.txt` |
| French     | `ipa-dict/fr_FR.txt`                               | `fr.txt` |
| Italian    | `wikipron/ita_latn_broad.tsv` (CUNY-CL/WikiPron)   | `it.txt` |
| Russian    | `wikipron/rus_cyrl_narrow.tsv`                     | `ru.txt` |
| Portuguese | `wikipron/por_latn_bz_broad.tsv` (Brazil)          | `pt.txt` |

[open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict) has no Italian or Russian, and its Brazilian Portuguese list lacks basic words (*noite*, *dia*, *tempo*), so those three come from [WikiPron](https://github.com/CUNY-CL/wikipron)'s Wiktionary scrape (`data/scrape/tsv/`, CC BY-SA).

PackBuilder builds one phonetic pack per language with **the same curation as the semantic packs** (frequency cut + lemma filter + that language's blocklist — see below), so sound and meaning speak the same vocabulary:

    dotnet run --project tools/PackBuilder -c Release -- \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --lemmas src/Data/sources/lemmas \
      --blocklists tools/PackBuilder/blocklists \
      --top 50000 \
      --ipa-dict en=src/Data/sources/ipa-dict/en_US.txt,de=src/Data/sources/ipa-dict/de.txt,es=src/Data/sources/ipa-dict/es_ES.txt,fr=src/Data/sources/ipa-dict/fr_FR.txt \
      --wikipron it=src/Data/sources/wikipron/ita_latn_broad.tsv,ru=src/Data/sources/wikipron/rus_cyrl_narrow.tsv,pt=src/Data/sources/wikipron/por_latn_bz_broad.tsv \
      --phonetic-out src/Data/processed/phonetic/{lang}.txt

(Add `--numberbatch`/`--semantic-out` from the semantic workflow below to build both kinds of pack in one run.) Every source is cleaned the same way — WikiPron phones joined, tie bars and optional-sound parentheses dropped, so German /t͡s/ and Russian /ts/ are the same affricate. Each word keeps **one** pronunciation: of a source's variants, the one closest to all the others (WikiPron lists variants alphabetically, so "first" would often pick a regional one). Russian *ё* is optional in writing, so a pronunciation listed under *ребёнок* also serves the vocabulary's *ребенок*. `--phonetic-out` needs a source for every language in `--langs`; a language with no surviving words is an error and **nothing is written**.

A phonetic pack is text that declares its language on every line — `word<TAB>/ipa/<TAB>lang` — so a pack says what it contains (nothing is inferred from file names). `Phonetic.Load` refuses anything else, raw sources included.

At runtime you reference exactly the languages a piece engages — one `Load`, a spread of pack Paths:

    var sound = Phonetic.Load(new[] { new Path(".../phonetic/en.txt"), new Path(".../phonetic/fr.txt") });

Languages combine **symmetrically**, exactly as in the semantic space: a spelling in several languages (en *pain* /peɪn/, fr *pain* /pɛ̃/) keeps every reading, a journey engages whichever reading fits (with French loaded, *pain* and *pin* are homophones), `LanguagesOf` reports the full set, load order changes nothing, and loading a language twice is refused. Words outside the loaded packs are still scored and given coordinates by a letter-to-sound fallback (Latin letters with Spanish-like values, Cyrillic with Russian values) but never proposed. The engine understands the Russian inventory: alveolo-palatals ɕ ʑ, retroflexes ʂ ʐ, ɨ, velarized ɫ, and ʲ palatalization as a small-step diacritic.

**Selecting languages is first-class** — every space engages exactly the languages a piece calls for, and both data-backed spaces take the same optional selection over what was loaded:

    var sound = Phonetic.Load(packs, languages: new[] { "es", "en" });
    var meaning = Semantic.Load(packs, languages: new[] { "es", "en" });

Unselected languages cannot leak into a journey — their words are simply not in the space.

## Semantic packs

`Semantic` needs cross-lingual word embeddings — **ConceptNet Numberbatch**. Not committed; download once, then preprocess into a pack.

- Source: [commonsense/conceptnet-numberbatch](https://github.com/commonsense/conceptnet-numberbatch) — the multilingual `numberbatch-<version>.txt` puts ~78 languages in one shared vector space.
- **License: CC BY-SA 4.0.** If you redistribute it (or a subset/index derived from it — a `.sempack` counts), keep CC BY-SA and credit Luminoso Technologies. The data ships as a separately-licensed asset; the code stays MIT.
- Unlike the phonetic space, `Semantic` has **no fallback**: a word outside the loaded packs has no meaning to it (no proposals, max distance).

### Building them: one pack per language, in one pass

Never load raw Numberbatch text at runtime. **PackBuilder** reads the published archive
directly (`sources/numberbatch/numberbatch-19.08.txt.gz` — no unpacking) and writes **one
`.sempack` per language** in a single pass: per-language curation (frequency cut + lemma filter +
that language's blocklist, so inflected forms and junk never enter the data), every (spelling,
language) reading kept, a nearest-neighbor index per pack:

    dotnet run --project tools/PackBuilder -c Release -- \
      --numberbatch src/Data/sources/numberbatch/numberbatch-19.08.txt.gz \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --lemmas src/Data/sources/lemmas \
      --blocklists tools/PackBuilder/blocklists \
      --top 50000 \
      --semantic-out src/Data/processed/semantic/{lang}.sempack

`--langs` is an unordered selection; nothing about one language depends on another or on the
order given. A language with no vectors in the source is an error and **no packs are written** —
a build never silently produces an empty pack. Adding a language = fetch its wordlist and lemma
list into `sources/`, add `tools/PackBuilder/blocklists/<lang>.txt`, and include it in `--langs`.

At runtime (or in a patch) you reference exactly the languages a piece engages — one `Load`, a
spread of pack Paths:

    var space = Semantic.Load(new[] { new Path(".../en.sempack"), new Path(".../es.sempack") });

Languages combine **symmetrically**: a spelling that exists in several languages (en *gift* /
de *Gift*) keeps every reading — no priority, no owner. Distances, proposals and journeys are
**identical whatever order the packs are listed in** (the combined store is assembled in one
canonical order); a journey engages whichever reading fits — its endpoints included — by
proximity. `LanguagesOf` reports a shared spelling's full set of languages. Loading the same
language twice is refused. Loading several packs rebuilds the combined neighbor index (all
seven languages: ~2 s).

### Curation data (frequency lists + lemma lists)

PackBuilder expects, per language (each optional — a missing one is reported); the same curation feeds both the semantic and the phonetic packs:

- `src/Data/sources/wordlists/<lang>_50k.txt` — frequency-ranked `word count` lines. Source: [hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords) (OpenSubtitles-derived, CC BY-SA 4.0), e.g. `content/2018/en/en_50k.txt`. The same lists also become the rarity packs (below).
- `src/Data/sources/lemmas/lemmatization-<lang>.txt` — `lemma<TAB>form` lines. Source: [michmech/lemmatization-lists](https://github.com/michmech/lemmatization-lists) (ODC-BY). A word that is a form of another lemma is dropped from the vocabulary **unless it is also a lemma itself** (German *Feuer* survives being a form of *feuern*).

- `tools/PackBuilder/blocklists/<lang>.txt` — ours, committed: one vetoed word per line (`#` comments) — slurs, subtitle fragments, junk that real journeys surfaced. A veto applies **to that language only**: vetoing English *sotto* leaves Italian *sotto* ("under") alone.

A missing wordlist keeps all of that language's words; a missing lemma list keeps inflected forms.

Note: `--top` is effectively capped by the wordlist's own length — with a `<lang>_50k.txt` list, `--top 100000` still yields at most ~50k words (PackBuilder prints a note when this happens). For a bigger cut, use a longer frequency list (hermitdave also publishes `_full` lists).

## Rarity packs

The `Rarity` affinity (the register dial) ranks words by how common they are. PackBuilder turns
each language's whole frequency list into a **rarity pack**, `processed/rarity/{lang}.txt` — one
word per line, most common first, every line naming its language (`word<TAB>lang`):

    dotnet run --project tools/PackBuilder -c Release -- \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --blocklists tools/PackBuilder/blocklists \
      --rarity-out src/Data/processed/rarity/{lang}.txt

Words are cleaned like everywhere (lowercase, letters only, that language's blocklist) but **not**
cut or lemma-filtered: a ranking has to rank inflected forms too, or *cats* would count as the
rarest of words. At runtime, `Rarity.Load` takes a spread of rarity packs — one per language,
combined symmetrically (a spelling ranked in several languages is judged by whichever rarity fits
best) — and refuses raw frequency lists.

## Future

Real distribution (download-on-demand / a data package) is a release-time concern — see [DESIGN.md](DESIGN.md). For now, fetch the data manually and build packs locally.
