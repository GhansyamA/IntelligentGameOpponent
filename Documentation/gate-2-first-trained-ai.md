# Milestone Gate 2 — First Trained Combat AI

## Result

**Passed for the initial fixed scripted-baseline setup.** A PPO policy trained against the scripted opponent, exported as ONNX, ran inside Unity without the Python trainer, and completed repeated matches. The human-versus-AI build is at `Training/builds/CombatArenaAI.app`.

## Agent design

- **Observations:** 20 normalized values: self/opponent health fractions; local relative X/Z and distance; both facing alignments; both fighters' local X/Z velocity; both attack and dodge cooldowns; each fighter's distances to the four arena edges (represented as X/Z distances); and remaining time.
- **Actions:** four discrete branches with sizes `[5, 3, 2, 3]`: movement (idle/forward/back/left/right), rotation (none/left/right), attack (no/yes), and defence (none/dodge/defend).
- **Rewards:** +10 victory, −10 defeat, ±0.05 per damage point dealt/received, +0.5 only when a dodge actually avoids an attack, and a configurable small inactivity penalty. The values are serialized on `CombatRewardCalculator`.
- **Episode lifecycle:** match terminal results end the training episode and reset both fighters. Inference-only human play leaves the result visible until the player presses **R**.
- **Baseline:** current `ScriptedOpponent`; game rules remain independent of the ML-Agents components.

## Training run

| Item | Value |
|---|---|
| Experiment | `combat-ppo-canonical-seed42` |
| Trainer | PPO, CPU |
| Steps | 100,000 |
| Seed | 42 |
| Python / ML-Agents | Python 3.10.12; ML-Agents trainer 1.2.0.dev0 from official 4.1.0 stable source |
| Unity package | ML-Agents 4.1.0 |
| Wall time | 409.4 seconds |
| Mean episode reward | −12.881 at 10k steps; −4.071 at 100k (high variance) |
| Export | `Training/logs/combat-ppo-canonical-seed42/CombatOpponent.onnx` |
| Unity model asset | `UnityProject/IntelligentGameOpponent/Assets/Models/CombatOpponent.onnx` |

Configuration: `Training/configs/combat-ppo.yaml`. Reproduction command from the project root:

```sh
Training/.venv/bin/mlagents-learn Training/configs/combat-ppo.yaml \
  --env Training/builds/CombatTrainingArena.app \
  --run-id combat-ppo-canonical-seed42 --results-dir Training/logs \
  --torch-device cpu --no-graphics --seed 42 --timeout-wait 120
```

## Inference evaluation

| Agent placement | Matches | Wins | Losses | Draws | Win rate |
|---|---:|---:|---:|---:|---:|
| Training side (south spawn) | 20 | 20 | 0 | 0 | 1.000 |
| Opponent side (north spawn) | 20 | 20 | 0 | 0 | 1.000 |

On the opponent-side evaluation, the policy dealt 98–100 damage and received 20–25 damage per match. The ONNX model was imported into a Unity `ModelAsset`, configured for deterministic inference, and played against the scripted baseline. Logs are under `Training/logs/`; the side-matched evaluator build is `Training/builds/CombatOpponentSideEvaluation.app`.

Unity EditMode tests: 7 passed, 0 failed (`Tests/Unity/editmode-results.xml`). The separate Gate 1 runtime smoke verified human movement/turning, scripted damage, knockout, and reset.

## Limits and next experiments

These 40 matches use fixed initial positions, one deterministic policy, one scripted opponent, and one training seed. They do not establish robustness to varied styles, random positions, or human players. The reward curve is noisy. Before self-play, run multiple seeds against randomized scripted styles and retain match-level win rate, damage, and match duration. Experiment outcomes should be recorded in `Documentation/experiments.md`.
