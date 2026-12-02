"""Report versions and execute a small PyTorch/ML-Agents device smoke check."""

from __future__ import annotations

import argparse
from importlib.metadata import PackageNotFoundError, version
from time import perf_counter

import torch
from mlagents.trainers.settings import TorchSettings
from mlagents.torch_utils.torch import set_torch_config


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--device", choices=("cpu", "mps"), default="cpu")
    parser.add_argument("--benchmark-steps", type=int, default=0)
    args = parser.parse_args()

    print(f"Python: {__import__('sys').version.split()[0]}")
    for package in ("torch", "mlagents", "mlagents-envs", "tensorboard", "onnx"):
        try:
            print(f"{package}: {version(package)}")
        except PackageNotFoundError:
            print(f"{package}: not installed")

    print(f"MPS built: {torch.backends.mps.is_built()}")
    print(f"MPS available: {torch.backends.mps.is_available()}")
    if args.device == "mps" and not torch.backends.mps.is_available():
        print("MPS request cannot run on this host/runtime.")
        return 2

    set_torch_config(TorchSettings(device=args.device))
    device = torch.device(args.device)
    x = torch.arange(1, 5, dtype=torch.float32, device=device)
    y = (x * x).sum()
    if device.type == "mps":
        torch.mps.synchronize()
    print(f"ML-Agents trainer device: {device}")
    print(f"Tensor result: {y.item():.1f} on {y.device}")
    if args.benchmark_steps:
        model = torch.nn.Sequential(
            torch.nn.Linear(64, 128),
            torch.nn.Tanh(),
            torch.nn.Linear(128, 2),
        ).to(device)
        optimizer = torch.optim.Adam(model.parameters(), lr=3e-4)
        inputs = torch.rand((64, 64), device=device)
        targets = torch.rand((64, 2), device=device)

        def step() -> None:
            optimizer.zero_grad(set_to_none=True)
            torch.nn.functional.mse_loss(model(inputs), targets).backward()
            optimizer.step()

        for _ in range(10):
            step()
        if device.type == "mps":
            torch.mps.synchronize()
        start = perf_counter()
        for _ in range(args.benchmark_steps):
            step()
        if device.type == "mps":
            torch.mps.synchronize()
        elapsed = perf_counter() - start
        print(
            f"Benchmark: {args.benchmark_steps} PPO-sized MLP optimizer steps "
            f"in {elapsed:.3f}s ({args.benchmark_steps / elapsed:.1f} steps/s)"
        )
    return 0 if y.item() == 30.0 else 1


if __name__ == "__main__":
    raise SystemExit(main())
