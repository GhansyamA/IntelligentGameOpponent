# Setup and Reproduction

## Versions

- Unity Editor 6000.3.10f1 (Unity 6).
- Unity package `com.unity.ml-agents` 4.1.0.
- Project-local Python 3.10.12 at `.python/` and virtual environment `Training/.venv/`.
- `mlagents` and `mlagents-envs` 1.2.0.dev0 from official stable source commit `4cd1badf62d9663fcab12fc278b2dab4d3c9209e`.
- PyTorch 2.8.0, ONNX 1.15.0, TensorBoard 2.20.0.

See `Documentation/environment-assessment.md` for host details and compatibility findings. Dependency pins are in `Training/requirements.in` and `Training/requirements.lock`.

## Open the project

Open `UnityProject/IntelligentGameOpponent` with Unity 6000.3.10f1. The normal human-versus-scripted arena scene is `Assets/Scenes/CombatArena.unity`. The trained-model human-versus-AI player is available at `Training/builds/CombatArenaAI.app`.

## Rebuild standalone players

From the repository root, Unity editor build methods are:

```sh
/Applications/Unity/Hub/Editor/6000.3.10f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -projectPath "$PWD/UnityProject/IntelligentGameOpponent" \
  -executeMethod IntelligentGameOpponent.Editor.ArenaSceneBuilder.BuildPlayableMac
```

Use `BuildTrainingMac` to build the ML-Agents environment, `BuildAiPlayableMac` to package the exported ONNX model with a human-controlled player, and `BuildOpponentEvaluationMac` for the 20-match evaluator on the AI side.

## Train

The CPU baseline run is documented in `Documentation/gate-2-first-trained-ai.md`. For a quick connection/export smoke use `Training/configs/combat-smoke.yaml` (2,000 steps); that run is not a performance result.

## Evaluate

```sh
Training/.venv/bin/python Training/scripts/run_combat_evaluation.py \
  Training/builds/CombatOpponentSideEvaluation.app
```

The evaluator emits one result per match and an aggregate win rate, then exits. See `Documentation/gate-2-first-trained-ai.md` for current results and their limits.

## Opponent strategy classifier

The built-in data player records labeled sessions from four scripted styles. The current dataset has 80 sessions (20 per style):

```sh
Training/.venv/bin/python Training/scripts/run_strategy_data.py
Training/.venv/bin/python Training/scripts/train_strategy_classifier.py
```

The classifier uses only the Python standard library. It saves the forest to `Training/models/opponent-strategy-forest.json` and the held-out metrics to `Training/experiments/strategy-classifier-metrics.json`. `BuildAiPlayableMac` packages that classifier with the baseline and self-play models. The classifier currently displays its prediction in the HUD; the PPO observation vector remains the verified 20-feature version, so policy conditioning on the classifier requires a future retraining run.

## TensorBoard

ML-Agents writes TensorBoard events under each `Training/logs/<run-id>/` directory. Start the local dashboard with:

```sh
Training/.venv/bin/tensorboard --logdir Training/logs --port 6006
```

The in-game HUD shows health, timer, result, session win/loss/draw totals, damage, current AI difficulty, and recognized opponent style. Use **1** for the scripted Easy opponent, **2** for the PPO-initialized self-play model, and **3** for the original PPO baseline.
