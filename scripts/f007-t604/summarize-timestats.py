"""T604: summarize SurfaceFlinger TimeStats dumps (dumpsys SurfaceFlinger --timestats -dump) for the game's SurfaceView layer.

Usage: python -I summarize-timestats.py <*-timestats.txt> ...
present2present histogram buckets are 1 ms lower bounds; percentiles use nearest rank (as F004 T410 / F006 B4).
Columns: frames, dropped, avg_fps (SurfaceFlinger's own), intervals, p50/p95/p99 ms, ge_33 (>= 33 ms, one missed 60 Hz present or worse),
ge_50, histogram. Also the frame-timeline style "late" counters when present.
"""
import math
import re
import sys
from pathlib import Path

PACKAGE = "com.DefaultCompany.idlefactorygame"


def field(text, name):
    m = re.search(rf"(?m)^{re.escape(name)} = ([^\r\n]+)", text)
    return m.group(1).strip() if m else ""


def pct(buckets, p):
    n = sum(buckets.values())
    if not n:
        return ""
    rank = math.ceil(n * p)
    for ms, c in sorted(buckets.items()):
        rank -= c
        if rank <= 0:
            return ms


def summarize(path):
    dump = Path(path).read_text(errors="replace")
    blocks = re.split(r"(?=layerName = )", dump)
    layers = [b for b in blocks if re.match(rf"layerName = .*SurfaceView\[{re.escape(PACKAGE)}", b)]
    if not layers:
        return None
    block = max(layers, key=lambda b: int(field(b, "totalFrames") or 0))
    hist = re.search(r"present2present histogram is as below:\s*([^\r\n]+)", block)
    buckets = {int(ms): int(c) for ms, c in re.findall(r"(\d+)ms=(\d+)", hist.group(1))} if hist else {}
    return {
        "file": Path(path).name, "frames": field(block, "totalFrames"), "dropped": field(block, "droppedFrames"), "avg_fps": field(block, "averageFPS"),
        "intervals": sum(buckets.values()), "p50": pct(buckets, .5), "p95": pct(buckets, .95), "p99": pct(buckets, .99),
        "ge_33": sum(c for ms, c in buckets.items() if ms >= 33), "ge_50": sum(c for ms, c in buckets.items() if ms >= 50),
        "late_present": field(block, "lateAcquireFrames"), "histogram": " ".join(f"{ms}ms={c}" for ms, c in sorted(buckets.items())),
    }


print("file\tframes\tdropped\tavg_fps\tintervals\tp50_ms\tp95_ms\tp99_ms\tge_33ms\tge_50ms\thistogram")
for a in sys.argv[1:]:
    r = summarize(a)
    if not r:
        print(Path(a).name, "no SurfaceView layer", sep="\t")
    else:
        print("\t".join(str(r[k]) for k in ("file", "frames", "dropped", "avg_fps", "intervals", "p50", "p95", "p99", "ge_33", "ge_50", "histogram")))
