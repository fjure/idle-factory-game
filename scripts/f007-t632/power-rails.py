"""T685: mean power per power rail of the phone during a W007-D trace (android.power, collect_power_rails).

Usage: python -I power-rails.py <run.pftrace> [<more>.pftrace]
The rails are the phone's own energy counters (whole phone, not only the game). Prints milliwatts per rail, one column per trace.
VSYS_ALL is the whole phone; the other rails are parts of it (and partly of each other), so they are not added up.
"""
import sys
from pathlib import Path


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
            v = None; i += 8
        elif w == 5:
            v = None; i += 4
        else:
            n, i = varint(b, i); v = (i, i + n); i += n
        yield key >> 3, w, v


def rails(path):
    b = Path(path).read_bytes()
    names, data = {}, {}
    for f, w, v in fields(b, 0, len(b)):
        if f != 1 or w != 2:
            continue
        for pf, pw, pv in fields(b, *v):
            if pf != 40 or pw != 2:  # TracePacket.power_rails
                continue
            for rf, rw, rv in fields(b, *pv):
                d = {k: x for k, _, x in fields(b, *rv)} if rw == 2 else {}
                if rf == 1:
                    names[d.get(1, 0)] = " ".join(b[slice(*d[k])].decode() for k in (3, 2) if d.get(k))
                elif rf == 2:
                    data.setdefault(d.get(1, 0), []).append((d.get(2, 0), d.get(3, 0)))
    out = {}
    for i, points in data.items():
        points.sort()
        ms = points[-1][0] - points[0][0]
        if ms > 0:
            out[names.get(i, str(i))] = (points[-1][1] - points[0][1]) / ms  # microwatt seconds per millisecond = milliwatt
    return out


runs = [rails(p) for p in sys.argv[1:]]
print("rail (mW)\t" + "\t".join(Path(p).stem for p in sys.argv[1:]))
for name in sorted(set().union(*runs), key=lambda n: -runs[0].get(n, 0)):
    print(name + "\t" + "\t".join(f"{r.get(name, 0):.0f}" for r in runs))
