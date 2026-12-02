# Milestone Gate 1 — Playable Combat Arena

## Result

**Passed.** A human can play the macOS standalone build at `Training/builds/CombatArena.app`. Combat is implemented independently of ML-Agents; the opponent currently uses a scripted baseline.

## Controls

- **WASD:** move
- **Q / E:** turn left / right
- **J** or **left mouse button:** attack
- **Space:** dodge in the current movement direction (or backward while idle)
- **Left / right Shift:** defend
- **R:** reset the match

The HUD displays both health bars, a 120-second timer, player damage totals, and the match result. The arena is enclosed and uses distinguishable player/opponent colors.

## Verification

| Acceptance condition | Evidence |
|---|---|
| Arena loads | Standalone macOS player build succeeded at `Training/builds/CombatArena.app`. |
| Player movement and rotation | Runtime smoke confirmed both position and heading changed. |
| Health and damage | EditMode health/damage tests passed; runtime smoke observed damage from the scripted opponent. |
| Combat cooldowns, dodge and defence | EditMode attack cooldown, dodge cooldown/avoidance, and defence reduction tests passed. |
| Match termination | EditMode knockout test passed; runtime smoke defeated the opponent and observed `PlayerWin`. |
| Match reset | EditMode reset test and runtime reset smoke confirmed full player health and running match state. |
| Scripted opponent | Runtime smoke waited for and observed opponent damage against the player. |
| Critical errors | No compilation errors in the successful build; player smoke exited successfully. |

Unity EditMode result: 6 passed, 0 failed (`Tests/Unity/editmode-results.xml`). The standalone smoke harness source is `UnityProject/IntelligentGameOpponent/Assets/Verification/CombatArena/ArenaRuntimeSmokeMonitor.cs`; its runner is `Training/scripts/run_arena_smoke.py`.

## Limits

Gate 1 validates only the playable game and scripted baseline. Combat PPO has not started. The gate smoke harness is built from a separate verification scene and is not included in the normal playable scene.
