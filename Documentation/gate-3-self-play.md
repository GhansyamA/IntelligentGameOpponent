# Milestone Gate 3 — Self-Play and Historical Opponents

## Result

**Self-play pipeline validated; no performance improvement over the PPO scripted-opponent baseline was measured.** The original PPO policy remains the recommended human-opponent model.

## Implementation and verification

- Built a two-agent Unity scene with shared `CombatOpponent` behavior and team IDs 0 and 1.
- Coordinated match-finish rewards and reset so both policies receive the terminal result while only one side resets the shared arena.
- Enabled ML-Agents self-play settings for historical snapshots, latest-policy sampling, opponent swaps, Elo tracking, and checkpoint retention.
- The 2,000-step self-play smoke connected both teams, completed episodes, logged Elo, and exported ONNX.
- Full 100,000-step runs completed with saved model snapshots and trainer Elo output.

## Baseline comparison

Both policies were tested for 20 deterministic opponent-side matches against the same scripted opponent and fixed initial positions.

| Policy | Seed / init | Wins | Losses | Draws | Win rate | Mean damage dealt | Mean damage received |
|---|---|---:|---:|---:|---:|---:|---:|
| PPO scripted baseline | 42, trained from scratch | 20 | 0 | 0 | 1.000 | 99.9 | 23.5 |
| Self-play, from scratch | 42 | 0 | 20 | 0 | 0.000 | 0.0 | 95.3 |
| Self-play, initialized from PPO | 43, `--initialize-from combat-ppo-canonical-seed42` | 20 | 0 | 0 | 1.000 | 74.3 | 37.1 |

The from-scratch self-play policy collapsed against the scripted baseline. Initializing from the successful PPO model preserved a perfect win rate in this narrow test, but reduced damage dealt and increased damage received. Self-play therefore did not improve this baseline in the tested budget.

The PPO-initialized run's mean Elo remained 1200.0 against its mirrored policy pool. The from-scratch run ended at 1194.4. These ratings are specific to the league and are not cross-comparable performance scores.

## Artifacts

- Main config: `Training/configs/combat-self-play.yaml`.
- Smoke config: `Training/configs/combat-self-play-smoke.yaml`.
- Environment: `Training/builds/CombatSelfPlayArena.app`.
- From-scratch run: `Training/logs/combat-self-play-seed42/`.
- PPO-initialized run: `Training/logs/combat-self-play-from-ppo-seed42/`.
- Side-matched evaluation: `Training/logs/combatselfplayevaluation-evaluation.log`.

## Limits and next action

This comparison uses one seed per run, fixed spawn positions, one scripted strategy, and 20 matches. It does not establish general robustness. Keep the original PPO policy as the current preferred model. Before extending the league, add strategy variants and spawn randomization, then evaluate over multiple seeds and larger match sets.
