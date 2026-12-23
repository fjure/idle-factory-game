"""T685: GPU time per drawn frame from the GPU work periods of a trace.

Usage: python -I gpu-per-frame.py <uid> <run.pftrace> [...]
pftrace-gpu.py cuts the time into fixed slices of 16.7 ms. When the GPU starts a little earlier or later, the work of two frames falls into one slice and none into the next, so its p95 and p99 can show twice
the cost of a frame. Here the work periods are joined into frames instead: a pause of more than 4 ms starts a new frame. The mean differs only by the slices without a frame.
"""
import math, re, sys
from pathlib import Path

source = (Path(__file__).resolve().parent / "gpu-by-variant.py").read_text("utf-8").rsplit("main()", 1)[0]
exec(compile(source, "gpu-by-variant.py", "exec"))

for path in sys.argv[2:]:
    work = sorted((s, e, a) for _, s, e, a in periods(path, int(sys.argv[1])))
    frames, spans, last = [], [], None
    for s, e, a in work:
        if last is None or s - last > 4e6:
            frames.append(0.0); spans.append(s)
        frames[-1] += a / 1e6
        last = e if last is None else max(last, e)
    seconds = (work[-1][1] - work[0][0]) / 1e9
    ms = sorted(frames); at = lambda p: ms[math.ceil(len(ms) * p) - 1]
    print(f"{Path(path).stem}\tframes {len(ms)} in {seconds:.1f} s ({len(ms) / seconds:.1f}/s)\tmean {sum(ms) / len(ms):.2f}\tp50 {at(.5):.2f}\tp95 {at(.95):.2f}\tp99 {at(.99):.2f}\tmax {ms[-1]:.2f}")
