# Technical Decisions

## D001 — Unity 6000.3.10f1

Selected the installed Unity 6 LTS editor for the project. It meets ML-Agents 4.x's Unity 6000.0 minimum and is preferred over the newer installed editor for the initial reproducible setup.

## D002 — Python 3.10.12 in a project-local environment

ML-Agents 4.x documents Python 3.10.1–3.10.12. The system Python is 3.9.6, so Python 3.10.12 is isolated under the project and managed with uv.

## D003 — Stable ML-Agents 4.1.0, CPU baseline

Use the official stable `release/4.1.0` line for both Unity and Python packages. CPU and MPS both completed the 256-step Unity smoke run. Keep CPU as the default: the short MLP microbenchmark measured 601.6 steps/s on CPU and 201.2 steps/s on MPS; the short Unity runs are too brief to establish a representative speed advantage.

## D004 — Separate gameplay, learning interfaces, and evaluation

Game rules remain independent of ML-Agents. Observation collection, actions, rewards, trainer configuration, model inference, and match evaluation have distinct module boundaries to support repeatable experiments and later reuse.
