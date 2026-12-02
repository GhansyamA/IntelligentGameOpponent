# Development Status

## Current state

The Unity prototype covers the playable arena, trained PPO opponent, PPO-initialized self-play comparison, scripted strategy dataset, strategy classifier, and in-game difficulty/HUD source wiring. The current working tree is the Unity project at `UnityProject/IntelligentGameOpponent`.

## Completed work

- Gate 1 playable arena, standalone build, and runtime smoke.
- Gate 2: 100,000-step PPO policy, ONNX export, Unity inference, and 20/20 wins against the fixed scripted baseline from both arena sides.
- Gate 3: two self-play runs and comparison. PPO-initialized self-play retained 20/20 wins but had worse damage metrics than baseline PPO.
- 80 labeled sessions (20 each for balanced, aggressive, defensive, evasive) at `Training/experiments/strategy-sessions.jsonl`.
- Dependency-free Random Forest: 64/16 train/holdout split, seed 42, 41 trees, 16/16 holdout accuracy. Results and model are in `Training/experiments/strategy-classifier-metrics.json` and `Training/models/opponent-strategy-forest.json`.
- Unity source for live strategy classification in the HUD, session W/L/D display, and Easy/Medium/Hard selection. The classifier is feedback only; it is not part of policy observations because existing models expect 20 features.
- Editor menu entry: **Intelligent Game Opponent → Build Human vs Trained AI (macOS)**.

## Verification and limits

- Last recorded Unity EditMode suite passed 7/7 before the newest classifier/HUD source changes. Those latest C# changes have not been compiled or tested in the active Editor yet.
- `Training/builds/CombatArenaAI.app` is the verified Gate 2 build; it predates the difficulty selector and classifier HUD. Rebuild it from the Unity Editor menu above to get the latest source.
- The classifier's 100% score is on a small holdout drawn from the same scripted data generators; it does not establish generalization to human play.
- No PPO retraining or long evaluation runs are required to open and inspect the Unity project.

## Relevant reports and models

- Reports: `Documentation/gate-1-playable-game.md`, `Documentation/gate-2-first-trained-ai.md`, `Documentation/gate-3-self-play.md`, `Documentation/experiments.md`, `Documentation/setup.md`, `Documentation/architecture.md`.
- PPO baseline: `Training/logs/combat-ppo-canonical-seed42/CombatOpponent.onnx`.
- PPO-initialized self-play: `Training/logs/combat-self-play-from-ppo-seed42/CombatOpponent.onnx`.
- Unity assets: `UnityProject/IntelligentGameOpponent/Assets/Models/`.

## Remaining beyond this prototype

- Compile and run the updated Unity EditMode suite, then rebuild the macOS player.
- For classifier-informed AI behavior, expand/retrain policies with classifier features and repeat evaluation. Existing 20-feature models cannot consume them unchanged.
- A general framework across multiple game genres and evaluation with human players remain future work.

## Environment

- Unity Editor 6000.3.10f1; ML-Agents Unity package 4.1.0.
- Python 3.10.12; `mlagents` / `mlagents-envs` 1.2.0.dev0; torch 2.8.0; ONNX 1.15.0; TensorBoard 2.20.0.
