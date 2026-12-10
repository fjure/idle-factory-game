"""T632: one table per run directory of w007d-run.ps1 (Abab or Sustained): TimeStats frame pacing, Perfetto GPU time, PSS and GL memory.

Usage: python -I summarize-run.py <run dir> [--uid <app uid>] [--tool-dir scripts/f007-t604]
Reuses summarize-timestats.py and pftrace-gpu.py of T604 (same methods, same limits: 1 ms histogram buckets, nearest-rank percentiles, GPU busy time per
16.667 ms wall-clock bin from power/gpu_work_period). Writes nothing; prints TSV.
"""
import argparse
import json
import re
import subprocess
import sys
from pathlib import Path

ap = argparse.ArgumentParser()
ap.add_argument("dir")
ap.add_argument("--uid", default="")
ap.add_argument("--tool-dir", default=str(Path(__file__).resolve().parent.parent / "f007-t604"))
a = ap.parse_args()
d = Path(a.dir)
tool = Path(a.tool_dir)


def ts(path):
    out = subprocess.run([sys.executable, "-I", str(tool / "summarize-timestats.py"), str(path)], capture_output=True, text=True).stdout.strip().splitlines()
    if len(out) < 2:
        return {}
    cols = out[0].split("\t")
    vals = out[1].split("\t")
    return dict(zip(cols, vals))


def gpu(path):
    if not a.uid or not path.exists():
        return {}
    r = subprocess.run([sys.executable, "-I", str(tool / "pftrace-gpu.py"), str(path), "--uid", a.uid], capture_output=True, text=True)
    try:
        return json.loads(r.stdout)
    except Exception:
        return {}


def mem(path):
    if not path.exists():
        return {}
    t = path.read_text(errors="replace")
    g = lambda pat: (re.search(pat, t).group(1) if re.search(pat, t) else "")
    return {"pss": g(r"TOTAL PSS:\s+(\d+)"), "graphics": g(r"Graphics:\s+(\d+)"), "native": g(r"Native Heap:\s+(\d+)"), "gl_mtrack": g(r"GL mtrack\s+(\d+)"), "egl_mtrack": g(r"EGL mtrack\s+(\d+)")}


names = sorted({p.name.rsplit("-timestats.txt", 1)[0] for p in d.glob("*-timestats.txt")})
print("run\tframes\tdropped\tp50\tp95\tp99\tge33\tge50\tgpu_mean_ms\tgpu_p95_ms\tgpu_p99_ms\tgpu_busy_pct\tpss_kb\tgraphics_kb\tnative_kb\tgl_mtrack_kb\tegl_mtrack_kb")
for n in names:
    s = ts(d / f"{n}-timestats.txt")
    g = gpu(d / f"{n}.pftrace")
    m = mem(d / f"{n}-meminfo.txt")
    gm = g.get("gpu_ms_per_bin", {})
    print("\t".join(str(x) for x in (n, s.get("frames", ""), s.get("dropped", ""), s.get("p50_ms", ""), s.get("p95_ms", ""), s.get("p99_ms", ""), s.get("ge_33ms", ""), s.get("ge_50ms", ""),
                                     gm.get("mean", ""), gm.get("p95", ""), gm.get("p99", ""), g.get("gpu_busy_percent_of_window", ""), m.get("pss", ""), m.get("graphics", ""), m.get("native", ""), m.get("gl_mtrack", ""), m.get("egl_mtrack", ""))))
