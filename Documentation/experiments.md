# Experiment Log

## E1 — PPO scripted-opponent baseline

- **Hypothesis:** PPO can learn a combat policy that beats the scripted baseline from either arena side.
- **Configuration:** `Training/configs/combat-ppo.yaml`; 20-value orientation-relative vector observation; discrete branches `[5, 3, 2, 3]`; extrinsic PPO reward; CPU; seed 42; 100,000 steps.
- **Checkpoint/model:** `Training/logs/combat-ppo-canonical-seed42/CombatOpponent/`; ONNX at `Training/logs/combat-ppo-canonical-seed42/CombatOpponent.onnx` and Unity model asset under `Assets/Models/`.
- **Evaluation:** 20 deterministic matches from the training side and 20 from the opponent side against the fixed scripted opponent.
- **Results:** 20/20 wins in each placement. Opponent-side matches dealt 98–100 damage and received 20–25. Mean training reward was −12.881 at 10k steps and −4.071 at 100k.
- **Conclusion:** Gate 2 passes for this opponent and spawn setup. The evaluation is fixed-seed and fixed-style; it does not establish general performance. Next: multiple training seeds, randomized spawn positions, and scripted strategy variants.

## E9 — CPU versus MPS setup benchmark

- **Hypothesis:** MPS might improve PPO-sized optimizer throughput on Apple Silicon.
- **Configuration:** 300 steps, batch size 64, MLP 64→128→2.
- **Results:** CPU 0.499 s (601.6 steps/s); MPS 1.491 s (201.2 steps/s).
- **Conclusion:** Keep CPU as default; this small synthetic benchmark is not a full Unity training comparison.

## E6 — Scripted opponent strategy classification

- **Hypothesis:** Attack rate, dodge rate, movement ratio, average distance, and defence ratio distinguish the four scripted behavior styles.
- **Data:** 80 Unity-collected labeled sessions; 20 each for balanced, aggressive, defensive, and evasive strategies.
- **Method:** Dependency-free Random Forest, seed 42, 41 trees, stratified 80/20 holdout (64 train, 16 test).
- **Result:** 16/16 held-out sessions classified correctly (accuracy 1.0). Metrics are saved to `Training/experiments/strategy-classifier-metrics.json`.
- **Conclusion:** The classifier separates these four generated scripts. This does not establish accuracy on human or unseen opponents. Current use is HUD feedback; the policy observation vector has not been changed.

## E7 — Difficulty policy comparison

- **Easy:** Scripted balanced opponent; lost all 20 matches against the tested PPO policy in the fixed evaluation setup.
- **Medium:** PPO-initialized self-play policy; won 20/20 against the scripted baseline, mean dealt/received damage 74.3/37.1.
- **Hard:** Original PPO baseline; won 20/20 against the scripted baseline, mean dealt/received damage 99.9/23.5.
- **Conclusion:** Policy outcomes and damage statistics distinguish the tested choices, but the sample is fixed and not a human difficulty study.
