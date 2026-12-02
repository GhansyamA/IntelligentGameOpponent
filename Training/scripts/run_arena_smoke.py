"""Run the short standalone arena gameplay smoke build and inspect its marker."""

from __future__ import annotations

import subprocess
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
PLAYER = ROOT / "Training/builds/CombatArenaSmoke.app/Contents/MacOS/IntelligentGameOpponent"
LOG = ROOT / "Training/logs/arena-player.log"


def main() -> int:
    if not PLAYER.is_file():
        raise SystemExit(f"Arena smoke player not found: {PLAYER}")
    LOG.parent.mkdir(parents=True, exist_ok=True)
    with LOG.open("w", encoding="utf-8") as log_file:
        try:
            result = subprocess.run(
                [str(PLAYER), "-batchmode", "-nographics", "-logFile", str(LOG)],
                stdout=log_file,
                stderr=subprocess.STDOUT,
                timeout=35,
                check=False,
            )
        except subprocess.TimeoutExpired:
            print(f"Arena smoke player did not exit before timeout. See {LOG}")
            return 2

    contents = LOG.read_text(encoding="utf-8", errors="replace")
    markers = [line for line in contents.splitlines() if "ARENA_SMOKE_" in line]
    for line in markers:
        print(line)
    if result.returncode != 0 or not any("ARENA_SMOKE_PASSED" in line for line in markers):
        print(f"Arena smoke failed (exit {result.returncode}). See {LOG}")
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
