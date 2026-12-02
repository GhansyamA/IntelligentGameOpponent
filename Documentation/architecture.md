# Architecture and Reuse Boundaries

The prototype separates combat rules from policy code so the learned agent can be replaced without rewriting health, movement, attacks, or match termination.

| Responsibility | Current module | Reuse boundary |
|---|---|---|
| Combat rules | `Scripts/Combat/ArenaCombatant`, `CombatantHealth` | Unity components; no ML-Agents dependency |
| Match lifecycle/reset | `Scripts/Core/ArenaMatchManager` | Owns spawn, timer, outcomes, reset, and match-finished event |
| Human actions | `Scripts/Agents/PlayerCombatInput` | Maps keyboard input into combatant mechanics |
| Learned observations/actions/rewards | `CombatObservationCollector`, `CombatActionController`, `CombatRewardCalculator`, `CombatMlAgent` | Combat-specific adapter around ML-Agents `Agent` |
| Scripted baseline and styles | `ScriptedOpponent` | Replaceable opponent policy for training and difficulty selection |
| Telemetry and evaluation | `Scripts/Evaluation` | JSONL match records, batch evaluation, and style classifier |
| Training configuration | `Training/configs/*.yaml` | External ML-Agents PPO/self-play configuration |
| Model selection | `AIDifficultyController` | Selects scripted, self-play, or PPO policy assets |
| Presentation | `Scripts/UI/ArenaHUD` | Displays match state, session totals, difficulty, and style classification |

The existing implementation supports repeatable combat episodes and standalone inference. General-purpose interfaces for arbitrary games and a second environment have not been implemented; the current boundary is a documented extraction point, not a claimed cross-genre framework.

## Training and evaluation

Python ML-Agents handles PPO/self-play training and checkpoint export. Unity loads ONNX models through `BehaviorParameters` for standalone inference. Evaluation is a separate Unity scene that records match outcomes and damage without requiring a live trainer. TensorBoard reads the event logs written by ML-Agents.

## Current limits

- Strategy recognition runs from live opponent telemetry and is shown in the HUD. The current PPO model does not receive the classifier output as an observation; changing that input shape requires retraining and re-evaluation.
- Difficulty policies are selected from the scripted baseline, PPO-initialized self-play checkpoint, and original PPO baseline. The measured results are fixed-opponent experiments, not user-calibrated difficulty guarantees.
- Cross-environment reuse and the human study remain future work.
