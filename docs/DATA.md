# External data

The data-backed spaces depend on external data. **Each user downloads the sources and builds their own packs**: the NuGet package holds no data, no built pack is distributed, and **the `PackBuilder` node does both for you** (see [Getting the packs](#getting-the-packs)). Two datasets: **pronunciations** (Phonetic) and **embeddings** (Semantic), plus what curates the vocabulary of both: the **frequency and lemma lists**, **Wiktionary** (what is a word) and **running text** (what is a name). The sources stay exactly as published, each folder named after its dataset; the **packs** built from them, one per language per space (or affinity), in a folder named after what reads it (`phonetic/`, `semantic/`, `rarity/`, `profanity/`), are the only data files the library reads. You say where they are: a `Load` takes pack files or a folder of them, and nothing is auto-detected.

The rest of this document says what each source is for, and how to build by hand. There, and in this repository's tests, sources sit in the gitignored `src/Data/sources/` (note in each folder's `SOURCES.txt` the links, dates and licenses) and packs in `src/Data/processed/`. Where there is no `src/Data/processed/`, the tests and demos use what the `PackBuilder` node built in its default folder.

## Building every pack at once

The `PackBuilder` node runs this for you. By hand, with every source downloaded (each section below
says what and from where), one run builds every pack for all seven languages with every check, in
about 6 minutes (2026-11-03), most of it reading the Wiktionary editions and Numberbatch:

    dotnet run --project tools/PackBuilder -c Release -- \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --lemmas src/Data/sources/lemmas \
      --blocklists tools/PackBuilder/blocklists \
      --allowlists tools/PackBuilder/allowlists \
      --profanitylists tools/PackBuilder/profanitylists \
      --top 50000 \
      --numberbatch src/Data/sources/numberbatch/numberbatch-19.08.txt.gz \
      --semantic-out src/Data/processed/semantic/{lang}.sempack \
      --ipa-dict en=src/Data/sources/ipa-dict/en_US.txt,de=src/Data/sources/ipa-dict/de.txt,es=src/Data/sources/ipa-dict/es_ES.txt,fr=src/Data/sources/ipa-dict/fr_FR.txt \
      --wikipron it=src/Data/sources/wikipron/ita_latn_broad.tsv,ru=src/Data/sources/wikipron/rus_cyrl_narrow.tsv,pt=src/Data/sources/wikipron/por_latn_bz_broad.tsv \
      --phonetic-out src/Data/processed/phonetic/{lang}.txt \
      --rarity-out src/Data/processed/rarity/{lang}.txt \
      --profanity-out src/Data/processed/profanity/{lang}.txt \
      --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=src/Data/sources/wiktionary/es/raw-wiktextract-data.jsonl.gz,de=src/Data/sources/wiktionary/de/raw-wiktextract-data.jsonl.gz,fr=src/Data/sources/wiktionary/fr/raw-wiktextract-data.jsonl.gz,it=src/Data/sources/wiktionary/it/raw-wiktextract-data.jsonl.gz,ru=src/Data/sources/wiktionary/ru/raw-wiktextract-data.jsonl.gz,pt=src/Data/sources/wiktionary/pt/raw-wiktextract-data.jsonl.gz \
      --capitalization en=src/Data/sources/leipzig/eng_news_2023_1M.tar.gz,es=src/Data/sources/leipzig/spa_news_2023_1M.tar.gz,fr=src/Data/sources/leipzig/fra_news_2023_1M.tar.gz,it=src/Data/sources/leipzig/ita_news_2023_1M.tar.gz,ru=src/Data/sources/leipzig/rus_news_2023_1M.tar.gz,pt=src/Data/sources/leipzig/por_news_2023_1M.tar.gz

**Only some languages:** name them in `--langs` and give only their sources. German alone takes
about 3½ minutes, most of it reading the English edition. Every build needs the English edition
(`--wiktionary en=…`), and a build with meaning packs needs English's frequency list, lemma list
and running text too (`--capitalization en=…`), for the translation points; PackBuilder says so if
one is missing. Each language's packs come out the same as in the full build.

Leave an output out and that kind of pack is not built. Give every run the same curation flags as
above (`--wiktionary` and `--capitalization` included), or its packs will not agree on the
vocabulary with the others. The sections below show each kind of pack's own flags.

## The dictionary check (Wiktionary)

The frequency lists come from film and TV subtitles: good at telling how common a word is in
everyday speech, bad at telling whether something is a word of that language at all: character
names (*quinn*) and other languages' lines (*hora* in an English film) are frequent too. So
PackBuilder checks every word against Wiktionary first: **a word stays in a language only if
Wiktionary lists it in that language as a real word or as one of a real word's inflected forms**
(a noun, verb, adjective, …), not only as a proper noun (a name), not only in senses that are no
word of their own (a misspelling, a pronunciation spelling like *dat* for *that*, an
abbreviation like *lb*), and not as an acronym written in capitals (*DAT*, *IGT*). Contractions and shortened forms are words: German *im* (*in dem*), French *au*, Spanish
*muy*, Italian *buon*, though Wiktionary tags them as abbreviations too.
Archaic senses count: poems still say *thee* and *thy*.
*Rose*, *will* and *grace* stay (they are also ordinary words); *quinn* and *judah* go. Months and
weekdays are the one exception: English capitalizes them, so Wiktionary files *April* and *Monday*
as proper nouns, but they are everyday words (Spanish *abril* and *lunes* are plain nouns): a
proper noun Wiktionary files under a language's Months or Days of the week counts as a word. The
frequency lists then only rank words.

The English edition also has entries for things nobody reads as a word, and a word needs an
**ordinary** one (2026-11-01): **written in lowercase**, or a capitalized adjective, verb or
adverb (*English*, *Christmas*), a month or weekday, a person by where they are from or what they
belong to (*Dane*, *Irishman*), or any noun in a language that capitalizes nouns. So a capitalized
noun is a name, brand or place (*Chicago*, *George*, *Toyota*, the *Yao* people) however the entry
files it; and **not every sense the name of a letter** (Spanish *ele*, Italian *bi*, Cyrillic *ze*)
or, for English words, a nonstandard spelling (*ze* for *the*, *im*, *oughta*), or a dialect word
(*lait*, "to seek"; *hud*, a husk) that is not also archaic, literary or poetic (*thy* stays). The
English edition's tags on other languages' words are not reliable enough for this (it tags
Portuguese *mapa*, "map", obsolete and Spanish *presidente* nonstandard), so only names and letters
go there. The other entries still count for everything else: *chardonnay*, filed only as a
lowercase spelling of *Chardonnay*, has the grape's meaning. It took 604 English words out of the
vocabulary, 0–21 per other language. A few entries pass and still read as no word (*des*,
"Desflurane"; *co*), and an ordinary word's table of forms lists a few more (*et* for *ate*,
*yous*): the blocklists take those.

Sources: kaikki.org's machine-readable extracts of **seven Wiktionary editions** (English,
Spanish, German, French, Italian, Russian and Portuguese), one folder each
(`sources/wiktionary/<edition>/raw-wiktextract-data.jsonl.gz`, ~4.5 GB together, read without
unpacking), all in one shared part-of-speech scheme. **Every language is checked against the
English edition and against its own edition**, so the check is the same for every language. The
English edition, which describes every language with the same care, decides every spelling it
knows in the run's languages: word, inflected form, name or misspelling. A language's own
edition adds only the words the English one lists in none of them (German compounds like *Krankenakte*, Portuguese
derivations like *clandestinidade*), and only for its own language: the native editions file
names as plain nouns (the Russian edition's *Джон*, *Москва*; so a capitalized headword counts
there only in German, which capitalizes every noun), keep oddities (the French edition's *the*, a
colloquial anglicism), and their pages about other languages are thin. Only true inflections
count as forms: forms tagged with what they inflect for (case, number, tense, person), not the
alternative spellings and abbreviations the tables also list (*Black Jack* for *Blackjack*, *OK*). Inflected forms
come from the editions' inflection tables (*хорошего*, *liberi*, *lisons*), so the rarity packs
keep ranking inflected words (the table of an expression, like *John Doe* or *London Eye*, adds nothing).
License: CC BY-SA 4.0 (see [Licenses](#licenses)). Give all seven to any PackBuilder run, each as
edition=file:

    --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=src/Data/sources/wiktionary/es/raw-wiktextract-data.jsonl.gz,de=src/Data/sources/wiktionary/de/raw-wiktextract-data.jsonl.gz,fr=src/Data/sources/wiktionary/fr/raw-wiktextract-data.jsonl.gz,it=src/Data/sources/wiktionary/it/raw-wiktextract-data.jsonl.gz,ru=src/Data/sources/wiktionary/ru/raw-wiktextract-data.jsonl.gz,pt=src/Data/sources/wiktionary/pt/raw-wiktextract-data.jsonl.gz

It applies to every pack the run builds (semantic, phonetic, rarity, profanity). Words are matched lowercased
(Wiktionary keeps German nouns capitalized) and without stress marks (Russian tables mark stress:
*хоро́шего*), Russian with ё read as е too. A spelling the subtitles mean in another language can
still pass when it is also a word here: *hora* and *gato* stay English (Wiktionary lists both as
English nouns); the blocklists are for those.

## The capitalization check (Leipzig)

Wiktionary has an ordinary lowercase word for most names: *john* is a toilet, *tom* a male cat,
*mike* a microphone, *henry* a unit of inductance. The dictionary is right, but nobody means those
in a film. What tells them apart is how people write them: **running text writes names
capitalized almost always**: in a million news sentences, *john* is lowercase 0.06% of the time,
*mike* 0.4%, **while words have a lowercase life of their own**, even surnames that are words
(Portuguese *machado*, an axe: 2.8%; Spanish *moreno*: 2.3%). So a word that running text writes
in lowercase less than 0.5% of the time (seen at least 50 times; fewer is too little to judge)
is taken for a name, unless its capitalized spelling is a word in its own right: Wiktionary lists
it capitalized as an adjective or verb (*English*, *Christmas*) or as a month or weekday
(*August*, beside the lowercase *august*, majestic), or it has no lowercase entry at all
(*Monday*). A capitalized noun sense alone does not count: names have those (*Charlie*, a
code word; *Tom*, a two-dollar bill) next to their lowercase dictionary twin (*charlie*, *tom*).

Source: the [Leipzig Corpora Collection](https://wortschatz.uni-leipzig.de/en/download)'s news
corpora (1M sentences of 2023 per language, `sources/leipzig/<code>_news_2023_1M.tar.gz`, read
as published; only each archive's case-keeping word list is used). License: CC BY; credit the
Leipzig Corpora Collection (see [Licenses](#licenses)). Give one per language, with the dictionary check:

    --capitalization en=src/Data/sources/leipzig/eng_news_2023_1M.tar.gz,es=src/Data/sources/leipzig/spa_news_2023_1M.tar.gz,fr=src/Data/sources/leipzig/fra_news_2023_1M.tar.gz,it=src/Data/sources/leipzig/ita_news_2023_1M.tar.gz,ru=src/Data/sources/leipzig/rus_news_2023_1M.tar.gz,pt=src/Data/sources/leipzig/por_news_2023_1M.tar.gz

German has none: it capitalizes every noun, so a capital letter tells nothing there (and the
German edition files its names as names). A name Wiktionary also lists capitalized as a word, like
*Jesus* ("the Christian savior") or *Santa* ("someone dressed up as Santa"), cannot be told from
*Christmas* by any rule: those are decisions, kept in the blocklists.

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

[open-dict-data/ipa-dict](https://github.com/open-dict-data/ipa-dict) has no Italian or Russian, and its Brazilian Portuguese list lacks basic words (*noite*, *dia*, *tempo*), so those three come from [WikiPron](https://github.com/CUNY-CL/wikipron)'s Wiktionary scrape (`data/scrape/tsv/`, Wiktionary's CC BY-SA; see [Licenses](#licenses)).

PackBuilder builds one phonetic pack per language with **the same curation as the semantic packs** (the dictionary and capitalization checks, frequency cut, lemma filter, that language's blocklist and allowlist; see below), so sound and meaning speak the same vocabulary:

    dotnet run --project tools/PackBuilder -c Release -- \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --lemmas src/Data/sources/lemmas \
      --blocklists tools/PackBuilder/blocklists \
      --allowlists tools/PackBuilder/allowlists \
      --top 50000 \
      --ipa-dict en=src/Data/sources/ipa-dict/en_US.txt,de=src/Data/sources/ipa-dict/de.txt,es=src/Data/sources/ipa-dict/es_ES.txt,fr=src/Data/sources/ipa-dict/fr_FR.txt \
      --wikipron it=src/Data/sources/wikipron/ita_latn_broad.tsv,ru=src/Data/sources/wikipron/rus_cyrl_narrow.tsv,pt=src/Data/sources/wikipron/por_latn_bz_broad.tsv \
      --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=…,de=…,fr=…,it=…,ru=…,pt=… \
      --capitalization en=src/Data/sources/leipzig/eng_news_2023_1M.tar.gz,es=…,fr=…,it=…,ru=…,pt=… \
      --phonetic-out src/Data/processed/phonetic/{lang}.txt

(Add `--numberbatch`/`--semantic-out` from the semantic workflow below to build both kinds of pack in one run.) Every source is cleaned the same way: WikiPron phones joined, tie bars and optional-sound parentheses dropped, so German /t͡s/ and Russian /ts/ are the same affricate. Each word keeps **one** pronunciation: of a source's variants, the one closest to all the others (WikiPron lists variants alphabetically, so "first" would often pick a regional one). Russian *ё* is optional in writing, so a pronunciation listed under *ребёнок* also serves the vocabulary's *ребенок*. `--phonetic-out` needs a source for every language in `--langs`; a language with no surviving words is an error and **nothing is written**.

A phonetic pack is text that declares its language on every line (`word<TAB>/ipa/<TAB>lang`), so a pack says what it contains (nothing is inferred from file names). `Phonetic.Load` refuses anything else, raw sources included.

At runtime you reference exactly the languages a piece engages. One `Load` takes a spread of pack Paths, or a folder, which stands for every pack in it (credits files aside):

    var sound = Phonetic.Load(new[] { new Path(".../phonetic/en.txt"), new Path(".../phonetic/fr.txt") });
    var every = Phonetic.Load(new[] { new Path(".../phonetic") });

Languages combine **symmetrically**, exactly as in the semantic space: a spelling in several languages (en *pain* /peɪn/, fr *pain* /pɛ̃/) keeps every reading, a journey engages whichever reading fits (with French loaded, *pain* and *pin* are homophones), `LanguagesOf` reports the full set, load order changes nothing, and loading a language twice is refused. Words outside the loaded packs are still scored and given coordinates by a letter-to-sound fallback (Latin letters with Spanish-like values, Cyrillic with Russian values) but never proposed. The engine understands the Russian inventory: alveolo-palatals ɕ ʑ, retroflexes ʂ ʐ, ɨ, velarized ɫ, and ʲ palatalization as a small-step diacritic.

**Selecting languages is first-class**: every space engages exactly the languages a piece calls for, and every `Load` takes the same optional selection over what was loaded:

    var sound = Phonetic.Load(packs, languages: new[] { "es", "en" });
    var meaning = Semantic.Load(packs, languages: new[] { "es", "en" });
    var rarity = Rarity.Load(packs, languages: new[] { "es", "en" });
    var profanity = Profanity.Load(packs, languages: new[] { "es", "en" });

Unselected languages cannot leak into a journey: their words are simply not in the space.

## Semantic packs

`Semantic` needs cross-lingual word embeddings: **ConceptNet Numberbatch**. Not committed; download once, then preprocess into a pack.

- Source: [commonsense/conceptnet-numberbatch](https://github.com/commonsense/conceptnet-numberbatch). The multilingual `numberbatch-<version>.txt` puts ~78 languages in one shared vector space.
- **License: CC BY-SA 4.0.** If you redistribute it (or a subset/index derived from it; a `.sempack` counts), keep CC BY-SA and credit Luminoso Technologies (see [Licenses](#licenses)); the code stays MIT.
- Unlike the phonetic space, `Semantic` has **no fallback**: a word outside the loaded packs has no meaning to it (no proposals, max distance).

### Building them: one pack per language, in one pass

Never load raw Numberbatch text at runtime. **PackBuilder** reads the published archive
directly (`sources/numberbatch/numberbatch-19.08.txt.gz`, no unpacking) and writes **one
`.sempack` per language** in a single pass: per-language curation (the dictionary and
capitalization checks, frequency cut, lemma filter, that language's blocklist and allowlist, so
names, inflected forms and junk never enter the data), every (spelling,
language) reading kept, a nearest-neighbor index per pack:

    dotnet run --project tools/PackBuilder -c Release -- \
      --numberbatch src/Data/sources/numberbatch/numberbatch-19.08.txt.gz \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --lemmas src/Data/sources/lemmas \
      --blocklists tools/PackBuilder/blocklists \
      --allowlists tools/PackBuilder/allowlists \
      --top 50000 \
      --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=…,de=…,fr=…,it=…,ru=…,pt=… \
      --capitalization en=src/Data/sources/leipzig/eng_news_2023_1M.tar.gz,es=…,fr=…,it=…,ru=…,pt=… \
      --semantic-out src/Data/processed/semantic/{lang}.sempack

Numberbatch writes German *ß* as *ss* (*heiss* for *heiß*); the pack spells each word as the
vocabulary does, and where both spellings are frequent (*heiß* and the Swiss *heiss*) the more
frequent one names it.

**A word and its translations are one point.** With the dictionary check, each meaning pack also
carries, for every word, the point it shares with its translations: Wiktionary's English edition
lists each English word's translations (under its first sense: for *dog*, Spanish *perro* and French
*chien*), and each word joins the English word it sits closest to among those, when the two
already sit near each other (within 0.3; a translation of another sense, *peace* ~ *Ruhe*
"quiet", keeps its own place). The point is named by that English word (English words name their
own), and meaning measures words at one point at distance 0, so a journey never passes a word and
its translation, whatever languages are loaded, and languages without English share points too
(*perro* and *chien*). Building the points needs English among `--langs`.

`--langs` is an unordered selection, and **each language's packs are the same whichever languages
are built with it** (2026-11-03): a language's own edition is checked against what the English
edition lists in that language or as English, and nothing else; and meaning packs always curate
English too, for the translation points, so a German-only build gives German its translation points:
a meaning pack's build needs English's frequency list, lemma list and running text, whether or
not English is built. A language with no vectors
in the source is an error and **no packs are written**:
a build never silently produces an empty pack. Adding a language: see
[Adding a language, or your own data](#adding-a-language-or-your-own-data).

At runtime (or in a patch) you reference exactly the languages a piece engages. One `Load` takes a
spread of pack Paths, or a folder holding them:

    var space = Semantic.Load(new[] { new Path(".../en.sempack"), new Path(".../es.sempack") });
    var every = Semantic.Load(new[] { new Path(".../semantic") });

Languages combine **symmetrically**: a spelling that exists in several languages (en *gift* /
de *Gift*) keeps every reading, with no priority and no owner. Distances, proposals and journeys are
**identical whatever order the packs are listed in** (the combined store is assembled in one
canonical order); a journey engages whichever reading fits (its endpoints included) by
proximity. `LanguagesOf` reports a shared spelling's full set of languages. Loading the same
language twice is refused. Loading several packs rebuilds the combined neighbor index (all
seven languages: ~2 s).

### Curation data (frequency lists + lemma lists)

PackBuilder expects, per language (each optional; a missing one is reported); the same curation feeds every pack:

- `src/Data/sources/wordlists/<lang>_50k.txt`: frequency-ranked `word count` lines. Source: [hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords) (OpenSubtitles-derived, CC BY-SA 4.0), e.g. `content/2018/en/en_50k.txt`. The same lists also become the rarity packs (below).
- `src/Data/sources/lemmas/lemmatization-<lang>.txt`: `lemma<TAB>form` lines. Source: [michmech/lemmatization-lists](https://github.com/michmech/lemmatization-lists) (ODbL 1.0; see [Licenses](#licenses)). A word that is a form of another lemma is dropped from the vocabulary **unless it is also a lemma itself** (German *Feuer* survives being a form of *feuern*) **or its main Wiktionary entry gives it a meaning of its own** as a thing, quality or manner: Italian *rosa* (a rose; also a form of *rodere*, to gnaw), *triste*, *tardi*; French *souris* (a mouse; also "I smile"); Spanish *mojado* (wet). Not when the word's main entry is the form (*ran*, past of *run*, though a rare noun too), nor for a meaning that is only the act of doing what it inflects or one only its plural has (*dogs*, a greyhound race). With the dictionary check, words Wiktionary knows **only** as forms or other spellings of another word leave too, where the lemma list misses them: *children*, Spanish *quererlo* (*querer* with a pronoun attached).

- `tools/PackBuilder/blocklists/<lang>.txt`: ours, committed. One vetoed word per line (`#` comments): subtitle fragments, names, junk that real journeys surfaced. A veto applies **to that language only**: vetoing English *sotto* leaves Italian *sotto* ("under") alone.
- `tools/PackBuilder/allowlists/<lang>.txt`: ours, committed. The opposite, one word per line (`#` comments) kept **whatever the dictionary and capitalization checks say**. These are real words the checks get wrong (Russian *рождество*, Christmas, is written capitalized in news, so it reads as a name), and they never count as profane (Italian *casino* opens as "brothel"; see Profanity packs). For that language only; a word on both lists is an error.
- `tools/PackBuilder/profanitylists/<lang>.txt`: ours, committed. One profane word per line (`#` comments) that Wiktionary's tags miss (*bitch*, *dyke*), for that language's profanity pack only; the word stays in every other pack (see Profanity packs). A word also on the allowlist is an error.

A missing wordlist keeps all of that language's words (an error with `--rarity-out`); a missing
lemma list keeps inflected forms.

Note: `--top` is capped by how many of the wordlist's words pass the checks. Of a `<lang>_50k.txt` list, about 33,000–43,000 do (2026-11-02), so `--top 50000` already keeps them all, and PackBuilder prints a note for every language. For a bigger cut, use a longer frequency list (hermitdave also publishes `_full` lists).

## Rarity packs

The `Rarity` affinity (the register dial) ranks words by how common they are. PackBuilder turns
each language's whole frequency list, checked like every word, into a **rarity pack**, `processed/rarity/{lang}.txt`, with one
word per line, most common first, every line naming its language (`word<TAB>lang`):

    dotnet run --project tools/PackBuilder -c Release -- \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --blocklists tools/PackBuilder/blocklists \
      --allowlists tools/PackBuilder/allowlists \
      --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=…,de=…,fr=…,it=…,ru=…,pt=… \
      --capitalization en=src/Data/sources/leipzig/eng_news_2023_1M.tar.gz,es=…,fr=…,it=…,ru=…,pt=… \
      --rarity-out src/Data/processed/rarity/{lang}.txt

Words are checked and cleaned like everywhere (the dictionary and capitalization checks,
lowercase, letters only, that language's allowlist and blocklist) but **not** cut or
lemma-filtered: a ranking has to rank inflected forms too, or *cats* would count as the
rarest of words. At runtime, `Rarity.Load` takes a spread of rarity packs, or a folder of them, one per language,
combined symmetrically (a spelling ranked in several languages is judged by whichever rarity fits
best), and refuses raw frequency lists.

## Profanity packs

A navigator's **Avoid** keeps words off the way: a journey never passes one, though it may start
or end on one. PackBuilder lists each language's vulgar words and slurs as a **profanity pack**,
`processed/profanity/{lang}.txt`, with one word per line, every line naming its language
(`word<TAB>lang`). A vocabulary word is profane when the English Wiktionary edition tags its
**main sense** (the main entry's first), or **every** sense, *vulgar*, *offensive* or *slur*:
French *merde*, Italian *cazzo*, Spanish *follar*, German *scheiße*. *Derogatory* does not count:
it also marks mere insults (*dummkopf*, *idiot*). The tags miss words whose main sense is
innocent, like English *bitch* (a female dog), *dyke* (an embankment) or *cock* (a bird), and some
they never tag at all (*nig*, *slutty*): those are on the language's **profanity list**, and every
word on it is profane too. Built with the same curation as every other pack, so the lists cover
the words the packs hold:

    dotnet run --project tools/PackBuilder -c Release -- \
      --langs en,es,de,fr,it,ru,pt \
      --wordlists src/Data/sources/wordlists \
      --lemmas src/Data/sources/lemmas \
      --blocklists tools/PackBuilder/blocklists \
      --allowlists tools/PackBuilder/allowlists \
      --profanitylists tools/PackBuilder/profanitylists \
      --top 50000 \
      --wiktionary en=src/Data/sources/wiktionary/en/raw-wiktextract-data.jsonl.gz,es=…,de=…,fr=…,it=…,ru=…,pt=… \
      --capitalization en=…,es=…,fr=…,it=…,ru=…,pt=… \
      --profanity-out src/Data/processed/profanity/{lang}.txt

The tags are not perfect either way. A word the tags get wrong goes on that language's
**allowlist**, which is never profane (Italian *casino* opens as "brothel", yet is an everyday
word); one they miss goes on its **profanity list**. Either way the word stays a word: it is in the
semantic, phonetic and rarity packs like any other, so a journey may start or end on it, and only
Avoid keeps it off the way. A word is profane in its own language only: French *con* is, Spanish *con* ("with") is
not. At runtime, `Profanity.Load` takes a spread of profanity packs, or a folder of them, one per language, and a
navigator avoids a word profane in one of the languages it knows the word in (a word whose
languages no space in the mix knows, as in spelling alone, is judged by every loaded pack).

## Licenses

The code is MIT. The packs are built from the datasets below and carry their terms, as each
source stated them on 2026-11-02.

| dataset | in which packs | license | what it asks |
| --- | --- | --- | --- |
| [ConceptNet Numberbatch](https://github.com/commonsense/conceptnet-numberbatch) 19.08, by Luminoso Technologies | semantic (the vectors) | CC BY-SA 4.0 | credit with "This data contains semantic vectors from ConceptNet Numberbatch, by Luminoso Technologies, Inc. You may redistribute or modify the data under the terms of the CC-By-SA 4.0 license.", and share-alike. Numberbatch is built on ConceptNet 5.7 (Wiktionary, WordNet, Open Mind Common Sense), GloVe, word2vec and OpenSubtitles 2016; ConceptNet's own credit and the WordNet 3.0 notice belong with it. |
| Wiktionary, seven editions, extracted by [kaikki.org](https://kaikki.org) (wiktextract) | every pack (the dictionary check); semantic (the translations); profanity (the tags) | CC BY-SA 4.0 (and GFDL; either may be followed) | credit Wiktionary's contributors, link the editions, say what was changed. kaikki asks to be cited (Ylonen, LREC 2022). |
| [hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords) 2018 (from OpenSubtitles 2018) | every pack (the vocabulary); rarity (the ranking) | content CC BY-SA 4.0 | credit Hermit Dave; OPUS asks for a link to opensubtitles.org and the Lison & Tiedemann 2016 citation. |
| [michmech/lemmatization-lists](https://github.com/michmech/lemmatization-lists) | semantic, phonetic, profanity (the lemma filter) | **ODbL 1.0** | the notice "Contains information from Lemmatization Lists, which is made available here under the Open Database License (ODbL)"; see the open question below. |
| [ipa-dict](https://github.com/open-dict-data/ipa-dict) `en_US` (cmudict-ipa, from the CMU Pronouncing Dictionary) | phonetic (English) | MIT (ipa-dict, cmudict-ipa) and CMUdict's BSD-style license | keep the three notices; CMU asks to be acknowledged. |
| ipa-dict `de` (german-ipa-dict, from Wiktionary) | phonetic (German) | CC BY-SA | credit german-ipa-dict and Wiktionary's contributors. |
| ipa-dict `es_ES` (generated by spanish-pronunciation-rules-php) | phonetic (Spanish) | ipa-dict's MIT default; the word list it was generated from is not stated | keep the MIT notice; see the open questions. |
| ipa-dict `fr_FR` (the ipa-dict project's own) | phonetic (French) | MIT | keep the notice. |
| [WikiPron](https://github.com/CUNY-CL/wikipron) (scraped from Wiktionary) | phonetic (Italian, Russian, Portuguese) | Wiktionary's, CC BY-SA (a BY-SA 3.0 adaptation may be licensed under 4.0) | credit Wiktionary's contributors; WikiPron asks to be cited (Lee et al., LREC 2020). |
| [Leipzig Corpora Collection](https://wortschatz.uni-leipzig.de/en/download) news 2023 | every pack but German's (the capitalization check; no text is kept) | CC BY: its [terms of usage](https://wortschatz.uni-leipzig.de/en/usage) say "the text corpora offered for download are made available under the Creative Commons licence CC BY" (read 2026-11-07). The CC BY-NC terms and the ban on automated queries on that page cover the site's own data and applications. | credit the Leipzig Corpora Collection. |
| MUSE (evaluation only) | none | CC BY-NC 4.0 | never in a pack. |

So every kind of pack is **CC BY-SA 4.0** (Numberbatch, Wiktionary and the frequency lists are
share-alike). The rarity packs use no lemma lists and no Numberbatch. The blocklists, allowlists,
profanity lists and evaluation pairs are ours (MIT).

**Every pack has its credits beside it**: PackBuilder writes `{lang}.credits.txt` next to each pack
(`semantic/de.credits.txt` beside `semantic/de.sempack`), naming the datasets that pack was built
from, their licenses, the notices they ask for and what PackBuilder changed, and the files the build
read (name, size, date). The node's `Licenses` bang opens a page with the same for the languages you
chose, and a credit ready to copy.

**Each user builds their own packs, and keeps them.** Downloading a source puts you under its
license; building packs from it on your own machine shares nothing. Share a pack (hand on the
folder, or export a vvvv app that holds it) and you distribute it: then its licenses apply to you,
and they do not fit together. The lemma lists are ODbL, a share-alike license for databases no one
has declared compatible with CC BY-SA 4.0, so a pack built with both can be shared under neither.
Keep the packs to yourself, and let each machine build its own.

**Showing a work made with the packs in public** (a performance, an installation, a video): credit
the datasets; the credits files list them. The lemma lists' license requires a notice on a work
made with them that is shown publicly ("Contains information from Lemmatization Lists, which is made
available here under the Open Database License (ODbL)"); the others ask for credit when their data
itself is shared, which showing a few words is not; credit them anyway. (Our reading of the
licenses, not legal advice.)

**Still open:** ipa-dict's Spanish list names no license and no source for its word list; the lemma
lists' own sources (for English, Yasumasa Someya's e_lemma.txt) are unchecked.

## Getting the packs

The NuGet package holds no data, and no built pack is distributed. The **`PackBuilder` node**
(TextInterpolation › Packs) downloads the sources directly from their publishers and builds the packs
on your machine. Use it once, perhaps in a patch of its own: it connects to nothing else in the
library. Afterward, the **`PackFolders` node** beside it gives each `Load` its folder, wherever you
built them, so a patch that uses it works on any machine. Until a kind of pack is built its output is
empty and a `Load (Async)` simply waits, then loads by itself once the packs are there.

1. Give `Languages` the languages you want, by code: `en`, `es`, `de`, `fr`, `it`, `ru`, `pt`. Each
   comes with every feature: meaning, sound, spelling, look, characters, rarity and profanity.
   `Status` says what that takes and under which licenses.
2. Press `Licenses` to read them: it opens a page listing each source, what it is used for, its
   license and what is on your disk, and a credit ready to copy.
3. Press `Download`, then, when it is done, `Build`: the build takes about 4 minutes for one
   language and 6 for all seven.
4. Point each `Load` at the folder that holds its packs, under `Folder`'s `packs`: `...\packs\semantic`
   loads every language built there, and that `Load`'s `Languages` narrow them.

| pin | what it does |
| --- | --- |
| `Languages` | The languages to prepare. |
| `Folder` | Where sources and packs go. Empty uses `%LOCALAPPDATA%\VL.TextInterpolation`, so every patch shares one download and it stays out of folders that sync. |
| `Keep Sources` | On by default. Off deletes the sources after a successful build, leaving only the packs. |
| `Check` | Asks each host what is newest, in seconds, and downloads nothing. |
| `Download` | Fetches the sources that are missing or newer. Interrupted downloads resume. |
| `Build` | Builds the packs from what is on the disk. If a source is missing, it says which. |
| `Licenses` | Opens the licenses page. |
| `Abort` | Stops whatever is running. |
| `Status`, `Progress` | What it is doing, or what it last did and what to do next; how far along it is, 0 to 1. |
| `In Progress`, `On Completed` | On while it runs; on for the one frame a run succeeds. |
| `Folder` (output) | The folder in use. |

It never acts on its own, and everything runs in the background. A failed or stopped build leaves your
packs as they were, and a download only takes a source's place once it is whole. The build runs as a
separate program at low priority, the same one as in [Building every pack at once](#building-every-pack-at-once),
which comes with the package (in its `packbuilder` folder; an exported app doesn't carry it). A patch
that uses the library as a C# project instead finds it when the patch is inside the repository, once
`tools/PackBuilder` has been built.

    VL.TextInterpolation\
      licenses.html
      sources\     numberbatch\  wiktionary\en\  wiktionary\de\  wordlists\  lemmas\  ipa-dict\  wikipron\  leipzig\
      packs\
        build.log     what the last build reported
        semantic\     en.sempack  en.credits.txt  de.sempack  de.credits.txt
        phonetic\     en.txt      en.credits.txt  de.txt      de.credits.txt
        rarity\       en.txt      en.credits.txt  de.txt      de.credits.txt
        profanity\    en.txt      en.credits.txt  de.txt      de.credits.txt

Beside each source is a note, `<file>.source.txt`: where it came from, when and under what license.
To save a download, you can put a copy of a source where it belongs: a file with no note counts as
current if its size matches the host's.

**What a build downloads.** Every build needs the English Wiktionary edition (3.1 GB, 2026-11), which
decides every language's words; a meaning pack needs Numberbatch (3.2 GB, all languages in one
file) and English's frequency list, lemma list and running text (289 MB), so choosing only German
still downloads those. Each language adds its own edition (37 MB for Portuguese to 737 MB for
French), its running text (about 250 MB; none for German) and small lists (up to about 45 MB).
English and German together: about 6.9 GB. All seven: about 9.5 GB. The packs come to about
150 MB. kaikki.org also publishes the English edition split by language, which would be a smaller
download, but those files are postprocessed for its website and marked as deprecated, to be removed:
the node takes the raw editions, as kaikki.org asks.

**Sources change, and should.** kaikki.org rebuilds its extracts from each new Wiktionary dump (its
files changed between 2026-10-14 and 2026-10-30), and the other sources update too. `Check` tells you
when a host has something newer, by the version tag each host publishes, and `Download` fetches it.
PackBuilder reads only what it needs from each file and ignores what it does not know, so most
changes pass unnoticed; one so large that a language comes out with no words, vectors or
pronunciations stops the build with a message naming the source, and nothing is written. Packs
follow their sources: two builds a month apart can differ by a few words, and the credits files
say which files each build read.

**Sources can disappear.** A host may move or take down a file, and no copy of ours stands in for it:
nothing is redistributed. `Status` then names the source, the other sources still arrive, and a copy
already on your disk stays usable. Without one, that language's packs cannot be built until the
source's new address is found and written into the catalog (`Packs/SourceCatalog.cs`) and these docs.

## Adding a language, or your own data

Every supported language has the same features: packs for every space, an alphabet, look-alikes,
letter-to-sound. The tests hold every language to that. Adding one means giving it all of
them: a language for which one of the sources below does not exist cannot be added as it is. Find
a source of the same kind in the same format, or the language stays unsupported. The tests tell you
what is still missing.

### 1. The data

Download into `src/Data/sources/` (gitignored; note the source, date and license in the folder's
`SOURCES.txt`), using the language's code (ISO 639-1, as Numberbatch and Wiktionary use it):

| what | where | from |
| --- | --- | --- |
| frequency list (ranks words, decides nothing) | `wordlists/<lang>_50k.txt`, `word count` lines | [hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords) |
| lemma list (keeps inflected forms out of the vocabulary) | `lemmas/lemmatization-<lang>.txt`, `lemma<TAB>form` lines | [michmech/lemmatization-lists](https://github.com/michmech/lemmatization-lists) |
| pronunciations | `ipa-dict/…` or `wikipron/…` | [ipa-dict](https://github.com/open-dict-data/ipa-dict), else [WikiPron](https://github.com/CUNY-CL/wikipron), whichever has the basic words |
| meaning | nothing new, if Numberbatch covers the language (~78 do) | the Numberbatch file you already have |
| dictionary check | the English edition you already have, plus `wiktionary/<lang>/raw-wiktextract-data.jsonl.gz` if kaikki.org publishes the language's own edition | [kaikki.org](https://kaikki.org) |
| capitalization check (not for languages that capitalize every noun) | `leipzig/<code>_news_<year>_1M.tar.gz` | [Leipzig Corpora Collection](https://wortschatz.uni-leipzig.de/en/download) |

…and three committed files: `tools/PackBuilder/blocklists/<lang>.txt`,
`tools/PackBuilder/allowlists/<lang>.txt` and `tools/PackBuilder/profanitylists/<lang>.txt` (all
may start empty). Then
run PackBuilder with the language in `--langs` and its sources in every flag (`--ipa-dict` or
`--wikipron`, `--wiktionary <lang>=…`, `--capitalization <lang>=…`), which builds its semantic,
phonetic, rarity and profanity packs.

### 2. What the code knows about each language

A few facts about a language's writing live in code, because the engines need them:

- **its alphabet** (`Spaces/Ordinal/Alphabets.cs`): the letters in the language's own order; a
  marked letter right after its base letter, unless the language treats it as a letter of its own
  (Spanish *ñ*);
- **its script's look-alikes** (`Spaces/Visual/VisualDistance.cs`): a new script needs its twins
  with Latin (Cyrillic *а* = Latin *a*) and its own look-alike pairs. Marked Latin letters (*é*,
  *ä*) need nothing: Visual sees their base letter;
- **its letter-to-sound rules** (`Spaces/Phonetic/FallbackTranscription.cs`, how a word with no
  pronunciation is still heard), and, for sounds the engine does not know yet, their features in
  `Spaces/Phonetic/PhoneticDistance.cs`;
- **where its sources are** (`Packs/SourceCatalog.cs`): what the `PackBuilder` node downloads and
  builds with;
- **for the checks** (`tools/PackBuilder/Writing.cs`): a language that writes every noun
  capitalized (German) is listed there. Its own edition's capitalized headwords are nouns, and
  the capitalization check does not run for it; a letter that everyday writing leaves out
  (Russian *ё*, written *е*) is folded in `tools/PackBuilder/Wiktionary.cs` and in the phonetic
  stage of `tools/PackBuilder/Program.cs`.

### 3. The tests

Add the code to `RealData.Languages` (`tests/TextInterpolation.Tests/RealData.cs`). The parity
tests then check the new language like every other: a substantial vocabulary in each pack, every
word tagged with its language, journeys that stay inside it, a complete alphabet, marked letters
that look like their base. They **fail** until it has everything. Never skip them.

### Names, in a language you add

The dictionary check and the capitalization check keep names out of every pack they build, the
same way for every language:

1. **Give it the editions.** Always `--wiktionary en=…`; add `<lang>=…` when the language's own
   edition exists; it adds the words the English edition does not know (compounds,
   derivations), never overrules it. Without its own edition the English edition is the whole
   check: names still go, fewer rare words stay.
2. **Read PackBuilder's report.** Each language prints `dictionary check: N frequent non-words
   left out, e.g. …`; these should be names, other languages' words and fragments (*michael,
   london, the, didn*). Real words there mean the check is missing something: usually the
   language's own edition, or a language that capitalizes its nouns but is not listed in
   `Writing.cs` (its own edition's nouns are then taken for names).
3. **Give it running text.** `--capitalization <lang>=…` with a Leipzig corpus of the language
   (unless it capitalizes every noun) catches the names behind a rare dictionary word (*john*, a
   toilet). Its report line, `capitalization check: N words running text writes as names, e.g. …`,
   should list names.
4. **Look at what stayed.** Run a few journeys and skim the most frequent words. What no check
   can catch is a real word the subtitles mean as another language (English *hora*, a dance, but in films it
   is Spanish), or a name that is also a capitalized word (*Jesus*). Those go in the
   language's blocklist. The opposite happens too: a check removes a real word. Russian
   *рождество* (Christmas) is written capitalized in news, so it reads as a name. Those go in
   the language's allowlist. And skim the profanity pack: a vulgar word or slur the tags miss
   (one whose main sense is innocent, or that Wiktionary never tags) goes in the language's
   profanity list.

### Your own word lists

- **At runtime**, `Orthographic` and `Visual` take any word list; no check runs there. Build them
  from a pack (`new Orthographic(meaning.Elements)`), whose words are checked; a list of your own
  is yours to check.
- **Your own frequency list or pronunciation source** for a language: put it where the table
  above says, in the same format, and rebuild; the dictionary check applies to it like to any
  source.
