"""Run repeated Unity inference matches and print the aggregate baseline metrics."""

from __future__ import annotations

import subprocess
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
PLAYER_APP = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("Training/builds/CombatEvaluation.app")
if not PLAYER_APP.is_absolute():
    PLAYER_APP = ROOT / PLAYER_APP
PLAYER = PLAYER_APP / "Contents/MacOS/IntelligentGameOpponent"
LOG = ROOT / "Training/logs" / f"{PLAYER_APP.stem.lower()}-evaluation.log"


def main() -> int:
    if not PLAYER.is_file():
        raise SystemExit(f"Combat evaluation player not found: {PLAYER}")
    LOG.parent.mkdir(parents=True, exist_ok=True)
    with LOG.open("w", encoding="utf-8") as log_file:
        try:
            result = subprocess.run(
                [str(PLAYER), "-batchmode", "-nographics", "-logFile", str(LOG)],
                stdout=log_file,
                stderr=subprocess.STDOUT,
                timeout=240,
                check=False,
            )
        except subprocess.TimeoutExpired:
            print(f"Combat evaluation timed out. See {LOG}")
            return 2

    contents = LOG.read_text(encoding="utf-8", errors="replace")
    markers = [line for line in contents.splitlines() if "COMBAT_EVAL_" in line]
    for line in markers:
        print(line)
    if result.returncode != 0 or not any("COMBAT_EVAL_DONE" in line for line in markers):
        print(f"Combat evaluation failed (exit {result.returncode}). See {LOG}")
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
