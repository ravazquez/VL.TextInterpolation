"""Word-by-word labels for one run of the Journeys tool (tools/Evaluation/README.md): what each
word between a journey's start and goal is — a good stepping stone, or which kind of noise.

  python labels.py sample <run.jsonl> <out folder> [--space meaning] [--alone 100] [--seven 150] [--seed 31]
      Journeys with words between, the given number with one language alone and with all seven,
      50 a batch: <out>/batch_<n>.txt and <out>/key.json. Give each batch to a labeler with
      prompts/labels.md; the labels go in <out>/labels_<n>.txt.

  python labels.py tally <out folder>
      The share of each label, overall and per setting."""
import argparse, glob, json, os, random, sys
from collections import Counter

sys.stdout.reconfigure(encoding="utf-8")
NAMES = {"G": "good", "W": "weak", "X": "out of order", "R": "repeat", "S": "wrong sense", "U": "unrelated", "O": "obscure"}


def sample(args):
    random.seed(args.seed)
    js = [j for j in map(json.loads, open(args.run, encoding="utf-8")) if j["space"] == args.space and j["between"] > 0]
    alone = [j for j in js if j["setting"] == "alone"]
    seven = [j for j in js if j["setting"] == "all seven"]
    chosen = random.sample(alone, min(args.alone, len(alone))) + random.sample(seven, min(args.seven, len(seven)))
    random.shuffle(chosen)
    os.makedirs(args.out, exist_ok=True)
    key = {}
    for start in range(0, len(chosen), 50):
        n = start // 50 + 1
        with open(os.path.join(args.out, f"batch_{n}.txt"), "w", encoding="utf-8", newline="") as f:
            for i, j in enumerate(chosen[start:start + 50]):
                jid = f"{n}.{i + 1}"
                key[jid] = j
                scope = "one language" if j["setting"] == "alone" else "all seven languages"
                f.write(f"{jid}\t({scope})\t{' → '.join(j['path'])}\n")
    json.dump(key, open(os.path.join(args.out, "key.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"{len(chosen)} journeys, {sum(j['between'] for j in chosen)} words to label, in {args.out}; label each batch with prompts/labels.md")


def tally(args):
    key = json.load(open(os.path.join(args.out, "key.json"), encoding="utf-8"))
    counts = {"all": Counter(), "alone": Counter(), "all seven": Counter()}
    wrong = 0
    for path in glob.glob(os.path.join(args.out, "labels_*.txt")):
        for line in open(path, encoding="utf-8"):
            parts = line.rstrip("\n").split("\t")
            if len(parts) < 2 or parts[0] not in key:
                continue
            letters = parts[1].split()
            if len(letters) != key[parts[0]]["between"]:
                wrong += 1
                continue
            for setting in ("all", key[parts[0]]["setting"]):
                counts[setting].update(letters)
    for setting, c in counts.items():
        total = sum(c.values())
        if total:
            print(f"{setting}: {total} words · " + " · ".join(f"{NAMES.get(l, l)} {c[l] / total:.0%}" for l in NAMES if c[l]))
    if wrong:
        print(f"{wrong} journeys skipped: their label count does not match their words")


parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
commands = parser.add_subparsers(dest="command", required=True)
s = commands.add_parser("sample")
s.add_argument("run"); s.add_argument("out")
s.add_argument("--space", default="meaning", choices=["meaning", "sound", "spelling"])
s.add_argument("--alone", type=int, default=100)
s.add_argument("--seven", type=int, default=150)
s.add_argument("--seed", type=int, default=31)
t = commands.add_parser("tally")
t.add_argument("out")
args = parser.parse_args()
sample(args) if args.command == "sample" else tally(args)
