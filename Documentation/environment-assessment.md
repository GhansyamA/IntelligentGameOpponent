# Environment and Compatibility Assessment

## Host inspection

| Component | Result |
|---|---|
| macOS | 26.5.1 |
| Architecture | arm64 |
| Chip | Apple M1, 8 CPU cores |
| Memory | 16 GB |
| Available disk at inspection | 48 GiB |
| Unity Hub | Installed |
| Unity editors | 6000.3.10f1 and 6000.4.5f1 |
| Selected editor | 6000.3.10f1 |
| System Python | 3.9.6 (not compatible with ML-Agents 4.x) |
| Project Python | 3.10.12 installed locally under `.python/`; isolated venv in `Training/.venv/` |
| Python manager | uv 0.12.0 |
| Conda / Mamba | Not found |
| Git | 2.50.1 |
| Xcode tools | Command Line Tools at `/Library/Developer/CommandLineTools`; full Xcode not active |
| Metal | Supported on Apple M1 |

## Proposed compatibility pins

- Unity Editor 6000.3.10f1.
- `com.unity.ml-agents` 4.1.0.
- Python 3.10.12.
- Python `mlagents` and `mlagents-envs` from the official `release/4.1.0` branch, locked to commit `4cd1badf62d9663fcab12fc278b2dab4d3c9209e` (`1.2.0.dev0` source package metadata).
- PyTorch 2.8.0 (within the official 2.1.1–2.8.0 range).
- ONNX 1.15.0.
- TensorBoard >=2.14,<3.

The ML-Agents 4.1.0 source supports an explicit `mps` device setting. Automatic selection uses CUDA when present and otherwise CPU, so MPS must be opted into. The project check confirmed MPS built and available, configured the ML-Agents trainer for MPS, and computed a tensor on `mps:0` when run with host GPU access.

An initial 300-step, 64-sample, 64→128→2 MLP optimizer microbenchmark measured 601.6 steps/s on CPU (0.499 s) and 201.2 steps/s on MPS (1.491 s). This small model favors CPU on this host. It is not a full trainer or end-to-end Unity benchmark; use CPU as the default and revisit GPU performance in experiment E9.

## Project structure

```text
IntelligentGameOpponent/
├── UnityProject/IntelligentGameOpponent/Assets/Scripts/
│   ├── Core/ Environment/ Combat/ Agents/
│   ├── Intelligence/ Training/ Evaluation/ UI/
├── Training/{configs,scripts,models,checkpoints,logs,experiments}/
├── Evaluation/{benchmarks,match_results,reports}/
├── Documentation/
├── Tests/{Unity,Python}/
├── DEVELOPMENT_STATUS.md
└── DECISIONS.md
```

## Architecture

```mermaid
flowchart LR
    Input[Human input] --> Action[Action controller]
    Policy[ML-Agents policy] --> Action
    Match[Match lifecycle] --> Rules[Independent game rules]
    Action --> Rules
    Rules --> Observe[Observation collector]
    Rules --> Reward[Reward calculator]
    Observe --> Policy
    Reward --> Policy
    Unity[Unity environment] <--> Trainer[Python PPO trainer]
    Trainer --> Checkpoints[Model checkpoints]
    Checkpoints --> Inference[Unity runtime inference]
    Rules --> Telemetry[Evaluation and match records]
```

Game rules, observations, actions, reward calculations, training, and evaluation are separate responsibilities. Runtime inference will be checked separately from Python training.

## Risks and verification status

- System Python 3.9.6 is unsupported; use the project-local Python 3.10.12 environment.
- ML-Agents' PyPI release omits changes from the 4.x Python source. Both Python packages are pinned to the matching official stable release branch.
- MPS may be available without improving end-to-end training throughput. Compare against CPU before using it by default.
- Unity package import, compilation, and standalone 3DBall communication are verified.
- CPU and MPS PPO smoke runs each completed 256 steps and exported ONNX.
- A separate inference-only Unity player loaded the CPU-trained ONNX and took agent actions without Python.

## Official references

- [ML-Agents installation and version compatibility](https://github.com/Unity-Technologies/ml-agents/blob/develop/com.unity.ml-agents/Documentation~/Installation.md)
- [ML-Agents 4.1.0 trainer device selection](https://github.com/Unity-Technologies/ml-agents/blob/release/4.1.0/ml-agents/mlagents/torch_utils/torch.py)
- [PyTorch MPS backend](https://docs.pytorch.org/docs/stable/notes/mps.html)
