"""T685: GPU time per variant of one W007-D session (w007d-run.ps1 -Phase Sustained -ExtraOptions "... variants=all,-Vapour").

Usage: python -I gpu-by-variant.py <run.pftrace> <w007d-result.txt> --uid <app uid>
Reads the GPU work periods of the app from the trace (as pftrace-gpu.py) with the boot time of their ftrace event, cuts them into the windows the driver printed (boot_ns=a..b), leaves out the first two seconds
of each window (the switch) and prints GPU milliseconds per 60 Hz frame for every window and the mean per variant.
"""
import math, re, sys
from collections import defaultdict
from pathlib import Path

FRAME = 1e9 / 60


def varint(b, i):
    r = s = 0
    while True:
        c = b[i]; i += 1
        r |= (c & 0x7F) << s
        if not c & 0x80:
            return r, i
        s += 7


def fields(b, i, end):
    while i < end:
        key, i = varint(b, i)
        w = key & 7
        if w == 0:
            v, i = varint(b, i)
        elif w == 1:
            v = 0; i += 8
        elif w == 5:
            v = 0; i += 4
        else:
            n, i = varint(b, i); v = (i, i + n); i += n
        yield key >> 3, w, v


def periods(path, uid):
    b = Path(path).read_bytes(); out = []
    for f, w, v in fields(b, 0, len(b)):
        if f != 1 or w != 2:
            continue
        for pf, pw, pv in fields(b, *v):
            if pf != 1 or pw != 2:
                continue
            for bf, bw, bv in fields(b, *pv):
                if bf != 2 or bw != 2:
                    continue
                stamp, work = 0, None
                for ef, ew, ev in fields(b, *bv):
                    if ef == 1 and ew == 0:
                        stamp = ev
                    elif ef == 488 and ew == 2:
                        d = {sf: sv for sf, sw, sv in fields(b, *ev) if sw == 0}
                        if d.get(2) == uid and 3 in d and 4 in d:
                            work = d
                if work:
                    out.append((stamp, work[3], work[4], work.get(5, 0)))
    return out


def main():
    uid = int(sys.argv[sys.argv.index("--uid") + 1])
    work = periods(sys.argv[1], uid)
    # The periods carry a raw clock; an event is written right after its period ends, so the smallest distance is the offset of the two clocks.
    offset = min(stamp - end for stamp, _, end, _ in work)
    found = defaultdict(list)
    for name, number, a, b in re.findall(r"variant (\S+) window (\d+) boot_ns=(\d+)\.\.(\d+)", Path(sys.argv[2]).read_text("utf-8")):
        a, b = int(a) + 2_000_000_000, int(b)
        n = int((b - a) / FRAME); bins = [0.0] * n
        for _, s, e, active in work:
            s += offset; e += offset
            if e <= s or e <= a or s >= b:
                continue
            for k in range(max(0, int((s - a) / FRAME)), min(n - 1, int((e - 1 - a) / FRAME)) + 1):
                lo, hi = max(s, a + k * FRAME), min(e, a + (k + 1) * FRAME)
                if hi > lo:
                    bins[k] += active * (hi - lo) / (e - s) / 1e6
        ms = sorted(bins); at = lambda p: ms[min(n - 1, math.ceil(n * p) - 1)]
        row = (sum(ms) / n, at(.95), at(.99)); found[name].append(row)
        print(f"window {number}\t{name}\tmean {row[0]:.2f}\tp95 {row[1]:.2f}\tp99 {row[2]:.2f}")
    print()
    for name, rows in found.items():
        m = [sum(r[i] for r in rows) / len(rows) for i in range(3)]
        spread = max(r[0] for r in rows) - min(r[0] for r in rows)
        print(f"{name}\tn={len(rows)}\tmean {m[0]:.2f}\tp95 {m[1]:.2f}\tp99 {m[2]:.2f}\tspread of the means {spread:.2f}")


main()
