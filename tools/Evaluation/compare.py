"""Compare two runs of the Journeys tool (tools/Evaluation/README.md): per space and setting, how
many journeys changed, and before → after the words between, journeys straight to the goal or
ending in a jump, rare words and language switches; then a few changed journeys side by side.

Usage: python compare.py <before.jsonl> <after.jsonl> [examples per space and setting, default 5]"""
import json, random, sys
from collections import defaultdict

sys.stdout.reconfigure(encoding="utf-8")
before_file, after_file = sys.argv[1], sys.argv[2]
shown = int(sys.argv[3]) if len(sys.argv) > 3 else 5


def load(path):
    runs = defaultdict(dict)
    for line in open(path, encoding="utf-8"):
        j = json.loads(line)
        runs[(j["space"], j["setting"])][(j["from"], j["to"])] = j
    return runs


def measure(journeys):
    n = max(1, len(journeys))
    words = max(1, sum(j["between"] for j in journeys))
    return {
        "words between": sum(j["between"] for j in journeys) / n,
        "straight to the goal": sum(1 for j in journeys if j["between"] == 0),
        "end in a jump": sum(1 for j in journeys if j["last"] > 0.5),
        "rare": sum(j["rare"] for j in journeys) / words,
        "switches": sum(j["switches"] for j in journeys) / n,
    }


before, after = load(before_file), load(after_file)
random.seed(3)
for run in before:
    if run not in after:
        continue
    pairs = [p for p in before[run] if p in after[run]]
    changed = [p for p in pairs if before[run][p]["path"] != after[run][p]["path"]]
    a = measure([before[run][p] for p in pairs])
    b = measure([after[run][p] for p in pairs])
    def show(key):
        x, y = a[key], b[key]
        return f"{key} {x:.0%} → {y:.0%}" if key == "rare" else f"{key} {x:.2f} → {y:.2f}" if isinstance(x, float) else f"{key} {x} → {y}"
    print(f"{run[0]} {run[1]}: {len(pairs)} journeys, {len(changed)} changed · " + " · ".join(show(k) for k in a))
    for p in random.sample(changed, min(shown, len(changed))):
        print(f"    {' → '.join(before[run][p]['path'])}\n    {' → '.join(after[run][p]['path'])}\n")
