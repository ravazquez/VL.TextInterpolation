# Evaluation

How good are the journeys, and did a change make them better? The tests check rules (no two
words closer than the Min Gap, every step through real words); this folder measures quality, on
844 pairs of words in seven languages (`pairs.tsv`: opposites, things of the same kind, processes,
abstract pairs, within and across languages).

Everything runs on the built packs (docs/DATA.md). The scripts need only Python 3.

## 1. Travel every pair

    dotnet run --project tools/Evaluation/Journeys -c Release -- before.jsonl

Travels every pair the way the library travels it by default — meaning and sound with each
language alone and all seven together, spelling with each language alone — one journey at a time,
skipping a pair whose words the space does not hold, and prints per space and setting:

    sound    all seven  834 journeys ·  5.1 words between ·   1 straight to the goal ·  13 end in a jump · rare  17% · switches 1.5 ·   126 ms each · paths 07812564B63C

The **paths** fingerprint is the quick check: the same fingerprint before and after a change means
the change altered no journey (a speed-up, a refactor). `--spaces sound`, `--avoid` (the profanity
packs) and `--everyday 0.3` (prefer everyday words) vary the run.

## 2. See what changed

    python tools/Evaluation/compare.py before.jsonl after.jsonl

Per space and setting: how many journeys changed, the measures before → after, and a few changed
journeys side by side.

## 3. Rate it blind

Measures miss what a reader sees. A blind head-to-head on the pairs whose journeys changed:

    python tools/Evaluation/blind.py sample before.jsonl after.jsonl rating --space sound

writes batches of 18 pairs, two journeys each in random order. Give each batch to an independent
rater — a person or an AI model, one batch each — with the instructions in `prompts/sound.md`
(`meaning.md`, `spelling.md`), filling in the batch and ratings file names: `rating/batch_1.txt` is
rated into `rating/ratings_1.txt`, and so on — `score` reads only `ratings_<n>.txt`. Then

    python tools/Evaluation/blind.py score rating

shows each run's mean score and share rated good (4–5), how often the change won, per setting and
per language, and the crude words the raters flagged.

## 4. Label the words

To see what the noise is, not only how much:

    python tools/Evaluation/labels.py sample after.jsonl labels
    python tools/Evaluation/labels.py tally labels

(`labels/batch_<n>.txt` is labeled into `labels/labels_<n>.txt`; `tally` reads only those.)

Each word between a meaning journey's start and goal gets a letter (`prompts/labels.md`): good,
weak, out of order, repeat, wrong sense, unrelated or obscure.
