"""T604: minimal protobuf walker for a Perfetto trace holding ftrace events (no trace_processor needed).

Decodes power/gpu_work_period (FtraceEvent field 488 on this build: gpu_id, uid, start_time_ns, end_time_ns,
total_active_duration_ns) for one uid and reports GPU active time: total, utilization of the window, and per-bin
(default one 60 Hz frame, 16.667 ms) percentiles of the GPU active time. Also lists gpu_frequency-shaped events.

Usage: python -I pftrace-gpu.py <trace.pftrace> --uid <app uid> [--bin-ms 16.667]
Limits: gpu_work_period is the GPU's busy time attributed to the uid by the driver, not a per-draw or per-pass trace, and the
bins are wall-clock bins, not frame boundaries. Overdraw is not available from this data.
"""
import json
import math
import sys
from collections import Counter

WORK_FIELD = 488


def varint(b, i):
    r = s = 0
    while True:
        c = b[i]; i += 1
        r |= (c & 0x7F) << s
        if not c & 0x80:
            return r, i
        s += 7


def fields(b, i=0, end=None):
    end = len(b) if end is None else end
    while i < end:
        key, i = varint(b, i)
        f, w = key >> 3, key & 7
        if w == 0:
            v, i = varint(b, i)
        elif w == 1:
            v = int.from_bytes(b[i:i + 8], "little"); i += 8
        elif w == 5:
            v = int.from_bytes(b[i:i + 4], "little"); i += 4
        elif w == 2:
            n, i = varint(b, i); v = (i, i + n); i += n
        else:
            raise ValueError("wire type %d" % w)
        yield f, w, v


def pct(sorted_vals, p):
    if not sorted_vals:
        return None
    return sorted_vals[min(len(sorted_vals) - 1, math.ceil(len(sorted_vals) * p) - 1)]


def main():
    path = sys.argv[1]
    uid = int(sys.argv[sys.argv.index("--uid") + 1])
    bin_ms = float(sys.argv[sys.argv.index("--bin-ms") + 1]) if "--bin-ms" in sys.argv else 1000.0 / 60
    b = open(path, "rb").read()
    counts = Counter()
    work = []
    freqs = Counter()
    for f, w, v in fields(b):
        if f != 1:
            continue
        for pf, pw, pv in fields(b, *v):
            if pf != 1 or pw != 2:
                continue
            for bf, bw, bv in fields(b, *pv):
                if bf != 2 or bw != 2:
                    continue
                for ef, ew, ev in fields(b, *bv):
                    if ew != 2:
                        continue
                    counts[ef] += 1
                    vals = {sf: sv for sf, sw, sv in fields(b, *ev) if sw == 0}
                    if ef == WORK_FIELD and vals.get(2) == uid and 3 in vals and 4 in vals:
                        work.append((vals[3], vals[4], vals.get(5, 0)))
                    elif set(vals) == {1, 2} and vals[2] > 1000:
                        freqs[(ef, vals[2])] += 1
    out = {"trace": path.replace("\\", "/").split("/")[-1], "ftrace_event_counts_by_field": dict(counts), "uid": uid, "periods": len(work)}
    if work:
        work.sort()
        t0 = work[0][0]; t1 = work[-1][1]
        span = t1 - t0
        active = sum(x[2] for x in work)
        nb = max(1, int(span / (bin_ms * 1e6)))
        bins = [0.0] * nb
        for s, e, a in work:  # spread each period's active time over the bins it overlaps, proportional to overlap
            if e <= s:
                continue
            for k in range(int((s - t0) / (bin_ms * 1e6)), min(nb - 1, int((e - 1 - t0) / (bin_ms * 1e6))) + 1):
                lo = max(s, t0 + k * bin_ms * 1e6); hi = min(e, t0 + (k + 1) * bin_ms * 1e6)
                if hi > lo:
                    bins[k] += a * (hi - lo) / (e - s)
        ms = sorted(v / 1e6 for v in bins)
        out.update({
            "window_s": round(span / 1e9, 2),
            "active_ms_total": round(active / 1e6, 1),
            "gpu_busy_percent_of_window": round(100.0 * active / span, 2),
            "bin_ms": round(bin_ms, 3),
            "bins": nb,
            "gpu_ms_per_bin": {"mean": round(sum(ms) / len(ms), 3), "p50": round(pct(ms, .5), 3), "p95": round(pct(ms, .95), 3), "p99": round(pct(ms, .99), 3), "max": round(ms[-1], 3)},
        })
    out["gpu_frequency_shaped_events"] = {"%d:%d" % k: v for k, v in freqs.most_common(8)}
    print(json.dumps(out))


main()
