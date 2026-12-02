"""Train and hold out a small pure-Python Random Forest on JSONL telemetry."""

from __future__ import annotations

import argparse
import json
import math
import random
from collections import Counter
from pathlib import Path
from typing import Any


FEATURES = [
    "attack_frequency_per_minute",
    "dodge_frequency_per_minute",
    "movement_ratio",
    "average_combat_distance",
    "defence_ratio",
]


def gini(labels: list[str]) -> float:
    counts = Counter(labels)
    size = len(labels)
    return 1.0 - sum((count / size) ** 2 for count in counts.values())


def leaf(rows: list[dict[str, Any]], classes: list[str]) -> dict[str, Any]:
    counts = Counter(row["strategy"] for row in rows)
    return {"feature": -1, "threshold": 0.0, "left": -1, "right": -1,
            "votes": [counts.get(label, 0) for label in classes]}


def build_tree(rows: list[dict[str, Any]], classes: list[str], rng: random.Random,
               depth: int, max_depth: int, min_leaf: int) -> list[dict[str, Any]]:
    nodes: list[dict[str, Any] | None] = []

    def grow(sample: list[dict[str, Any]], level: int) -> int:
        index = len(nodes)
        nodes.append(None)
        labels = [row["strategy"] for row in sample]
        if level >= max_depth or len(sample) < min_leaf * 2 or len(set(labels)) == 1:
            nodes[index] = leaf(sample, classes)
            return index

        feature_count = max(1, int(math.sqrt(len(FEATURES))))
        feature_ids = rng.sample(range(len(FEATURES)), feature_count)
        parent_impurity = gini(labels)
        best: tuple[float, int, float, list[dict[str, Any]], list[dict[str, Any]]] | None = None
        for feature_id in feature_ids:
            values = sorted({float(row[FEATURES[feature_id]]) for row in sample})
            if len(values) < 2:
                continue
            cuts = [(values[i - 1] + values[i]) / 2.0 for i in range(1, len(values))]
            if len(cuts) > 20:
                cuts = sorted(rng.sample(cuts, 20))
            for threshold in cuts:
                left = [row for row in sample if float(row[FEATURES[feature_id]]) <= threshold]
                right = [row for row in sample if float(row[FEATURES[feature_id]]) > threshold]
                if len(left) < min_leaf or len(right) < min_leaf:
                    continue
                score = (len(left) * gini([r["strategy"] for r in left]) +
                         len(right) * gini([r["strategy"] for r in right])) / len(sample)
                gain = parent_impurity - score
                if best is None or gain > best[0]:
                    best = (gain, feature_id, threshold, left, right)
        if best is None or best[0] <= 1e-9:
            nodes[index] = leaf(sample, classes)
            return index
        _, feature_id, threshold, left, right = best
        left_id = grow(left, level + 1)
        right_id = grow(right, level + 1)
        nodes[index] = {"feature": feature_id, "threshold": threshold,
                        "left": left_id, "right": right_id,
                        "votes": [0] * len(classes)}
        return index

    grow(rows, depth)
    return [node for node in nodes if node is not None]


def tree_vote(tree: list[dict[str, Any]], row: dict[str, Any], classes: list[str]) -> str:
    node = tree[0]
    while node["feature"] >= 0:
        value = float(row[FEATURES[node["feature"]]])
        node = tree[node["left"] if value <= node["threshold"] else node["right"]]
    return classes[max(range(len(classes)), key=lambda i: node["votes"][i])]


def predict(trees: list[list[dict[str, Any]]], row: dict[str, Any], classes: list[str]) -> str:
    votes = Counter(tree_vote(tree, row, classes) for tree in trees)
    return min(classes, key=lambda label: (-votes[label], label))


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--data", type=Path, default=Path("Training/experiments/strategy-sessions.jsonl"))
    parser.add_argument("--model", type=Path, default=Path("Training/models/opponent-strategy-forest.json"))
    parser.add_argument("--metrics", type=Path, default=Path("Training/experiments/strategy-classifier-metrics.json"))
    parser.add_argument("--seed", type=int, default=42)
    parser.add_argument("--trees", type=int, default=41)
    args = parser.parse_args()
    rows = [json.loads(line) for line in args.data.read_text().splitlines() if line.strip()]
    classes = sorted({row["strategy"] for row in rows})
    if len(classes) < 2 or any(not all(name in row for name in FEATURES) for row in rows):
        raise SystemExit("Need labeled rows with all five telemetry features.")

    rng = random.Random(args.seed)
    train: list[dict[str, Any]] = []
    test: list[dict[str, Any]] = []
    for label in classes:
        group = [row for row in rows if row["strategy"] == label]
        rng.shuffle(group)
        holdout = max(1, round(len(group) * 0.2))
        test.extend(group[:holdout])
        train.extend(group[holdout:])

    trees = []
    for _ in range(args.trees):
        bootstrap = [rng.choice(train) for _ in range(len(train))]
        trees.append(build_tree(bootstrap, classes, rng, 0, 7, 2))

    confusion = {label: {pred: 0 for pred in classes} for label in classes}
    for row in test:
        confusion[row["strategy"]][predict(trees, row, classes)] += 1
    correct = sum(confusion[label][label] for label in classes)
    metrics = {"samples": len(rows), "train_samples": len(train), "test_samples": len(test),
               "accuracy": correct / len(test), "classes": classes, "confusion_matrix": confusion,
               "features": FEATURES, "seed": args.seed, "trees": args.trees}
    args.model.parent.mkdir(parents=True, exist_ok=True)
    args.metrics.parent.mkdir(parents=True, exist_ok=True)
    args.model.write_text(json.dumps({"classes": classes, "features": FEATURES, "trees": trees}, separators=(",", ":")))
    args.metrics.write_text(json.dumps(metrics, indent=2) + "\n")
    print(json.dumps(metrics, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
