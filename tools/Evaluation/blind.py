"""Blind head-to-head ratings of two runs of the Journeys tool (tools/Evaluation/README.md).

  python blind.py sample <a.jsonl> <b.jsonl> <out folder> --space <meaning|sound|spelling> [--pairs 72] [--seed 11]
      Pairs whose journeys differ between the two runs — half with one language alone, half with all
      seven where the space has both, spread over the languages — two journeys per pair in random
      order, 18 pairs a batch: <out>/batch_<n>.txt, and <out>/key.json saying which run made which.
      Give each batch to a rater with prompts/<space>.md; the ratings go in <out>/ratings_<n>.txt.

  python blind.py score <out folder>
      Unblinds the ratings: per run, the mean score and the share rated good (4–5), overall, per
      setting and per language; how often b beat a; and the crude words the raters flagged."""
import argparse, json, glob, os, random, sys
from collections import Counter, defaultdict

sys.stdout.reconfigure(encoding="utf-8")


def load(path, space):
    return {(j["setting"], j["from"], j["to"]): j for j in map(json.loads, open(path, encoding="utf-8")) if j["space"] == space}


def sample(args):
    random.seed(args.seed)
    a, b = load(args.a, args.space), load(args.b, args.space)
    differing = [k for k in a if k in b and a[k]["path"] != b[k]["path"]]
    settings = sorted({k[0] for k in differing})
    chosen = []
    for setting in settings:
        by_lang = defaultdict(list)
        for k in differing:
            if k[0] == setting:
                by_lang[a[k]["lang"]].append(k)
        for keys in by_lang.values():
            random.shuffle(keys)
        picked, want = [], args.pairs // len(settings)
        while len(picked) < want and any(by_lang.values()):
            for lang in sorted(by_lang):
                if by_lang[lang] and len(picked) < want:
                    picked.append(by_lang[lang].pop())
        chosen += picked
    random.shuffle(chosen)
    os.makedirs(args.out, exist_ok=True)
    key, per_batch = {}, 18
    for start in range(0, len(chosen), per_batch):
        n = start // per_batch + 1
        with open(os.path.join(args.out, f"batch_{n}.txt"), "w", encoding="utf-8", newline="") as f:
            for i, k in enumerate(chosen[start:start + per_batch]):
                setting, frm, to = k
                scope = "only this language's words available" if setting == "alone" else "words of all seven languages available (en, es, de, fr, it, ru, pt)"
                f.write(f"\n## Pair {n}.{i + 1}: {frm} → {to}   ({scope})\n")
                items = [("a", a[k]), ("b", b[k])]
                random.shuffle(items)
                for m, (run, j) in enumerate(items):
                    jid = f"{n}.{i + 1}.{m + 1}"
                    key[jid] = {"run": run, "setting": setting, "pair": [frm, to], "lang": j["lang"], "journey": " → ".join(j["path"])}
                    f.write(f"{jid}\t{' → '.join(j['path'])}\n")
    json.dump(key, open(os.path.join(args.out, "key.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    batches = (len(chosen) + per_batch - 1) // per_batch
    print(f"{len(chosen)} pairs ({len(differing)} differ), {batches} batches in {args.out}; rate each with prompts/{args.space}.md")


def score(args):
    key = json.load(open(os.path.join(args.out, "key.json"), encoding="utf-8"))
    scores, reasons = {}, {}
    for path in glob.glob(os.path.join(args.out, "ratings_*.txt")):
        for line in open(path, encoding="utf-8"):
            parts = line.rstrip("\n").split("\t")
            if len(parts) >= 2 and parts[0] in key and parts[1].strip().isdigit():
                scores[parts[0]] = int(parts[1])
                reasons[parts[0]] = parts[2] if len(parts) > 2 else ""
    missing = [jid for jid in key if jid not in scores]
    print(f"{len(scores)} of {len(key)} journeys rated" + (f" — missing: {', '.join(missing[:10])}" if missing else ""))
    pairs = defaultdict(dict)
    for jid, k in key.items():
        if jid in scores:
            pairs[(k["setting"], tuple(k["pair"]))][k["run"]] = (scores[jid], k["lang"])
    pairs = {p: v for p, v in pairs.items() if "a" in v and "b" in v}

    def report(title, selected):
        if not selected:
            return
        a = [v["a"][0] for v in selected]
        b = [v["b"][0] for v in selected]
        better = sum(1 for v in selected if v["b"][0] > v["a"][0])
        worse = sum(1 for v in selected if v["b"][0] < v["a"][0])
        good = lambda xs: sum(1 for x in xs if x >= 4) / len(xs)
        print(f"{title}: {len(selected)} pairs · a {sum(a) / len(a):.2f} ({good(a):.0%} good) · "
              f"b {sum(b) / len(b):.2f} ({good(b):.0%} good) · b better {better}, worse {worse}, tied {len(selected) - better - worse}")

    report("all", list(pairs.values()))
    for setting in sorted({p[0] for p in pairs}):
        report(f"  {setting}", [v for p, v in pairs.items() if p[0] == setting])
    for lang in sorted({v["a"][1] for v in pairs.values()}):
        report(f"  {lang}", [v for v in pairs.values() if v["a"][1] == lang])
    crude = Counter(key[jid]["run"] for jid, r in reasons.items() if "CRUDE" in r)
    print(f"crude words flagged: a {crude['a']}, b {crude['b']}")


parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
commands = parser.add_subparsers(dest="command", required=True)
s = commands.add_parser("sample")
s.add_argument("a"); s.add_argument("b"); s.add_argument("out")
s.add_argument("--space", required=True, choices=["meaning", "sound", "spelling"])
s.add_argument("--pairs", type=int, default=72)
s.add_argument("--seed", type=int, default=11)
r = commands.add_parser("score")
r.add_argument("out")
args = parser.parse_args()
sample(args) if args.command == "sample" else score(args)
