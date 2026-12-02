"""Collect labeled sessions from the four built-in scripted opponent styles."""

from __future__ import annotations

import json
import os
import subprocess
from collections import Counter
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
PLAYER = ROOT / "Training/builds/CombatStrategyData.app/Contents/MacOS/IntelligentGameOpponent"
DATA = ROOT / "Training/experiments/strategy-sessions.jsonl"
LOG = ROOT / "Training/logs/strategy-data.log"


def main() -> int:
    if not PLAYER.is_file():
        raise SystemExit(f"Strategy data player not found: {PLAYER}")
    DATA.parent.mkdir(parents=True, exist_ok=True)
    LOG.parent.mkdir(parents=True, exist_ok=True)
    child_env = os.environ.copy()
    child_env["IG_OPPONENT_TELEMETRY_PATH"] = str(DATA)
    with LOG.open("w", encoding="utf-8") as log_file:
        try:
            result = subprocess.run(
                [str(PLAYER), "-batchmode", "-nographics", "-logFile", str(LOG)],
                stdout=log_file,
                stderr=subprocess.STDOUT,
                env=child_env,
                timeout=360,
                check=False,
            )
        except subprocess.TimeoutExpired:
            print(f"Strategy data collection timed out. See {LOG}")
            return 2

    if result.returncode != 0 or "STRATEGY_DATA_DONE" not in LOG.read_text(encoding="utf-8", errors="replace"):
        print(f"Strategy data collection failed (exit {result.returncode}). See {LOG}")
        return 1
    counts: Counter[str] = Counter()
    for line in DATA.read_text(encoding="utf-8").splitlines():
        if line.strip():
            counts[json.loads(line)["strategy"]] += 1
    print(f"Collected {sum(counts.values())} labeled sessions: {dict(counts)}")
    if set(counts) != {"Balanced", "Aggressive", "Defensive", "Evasive"}:
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
