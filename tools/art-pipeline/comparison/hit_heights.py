"""T661: adds the measured engine hit height to the sidecars of a comparison directory.

    python -m comparison.hit_heights <comparison-dir> <hit-heights.txt>

The layout `cell` rectangle of a capture is the plate footprint on the lattice, NOT the hit shape the engine uses for a tap. `hit-heights.txt` is the T659 engine measurement
(`test-results/f007-t659/hit-heights.txt`, lines `T659 <class> text<scale> ...: engineHitHeight=<pt> pt ... plateFootprintHeight=<pt> pt`). For every sidecar this adds
`hitHeightPt` (the engine value of the LAST line of its class and text scale; null when the class has no measurement), `hitHeightBelowFloor` and `plateFootprintHeightPt`. Earlier,
different values of the same class (before the T659 teardown fix restored the Game view resolution) are listed as `hitHeightSupersededValues`.
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

LINE = re.compile(r"T659 (?P<cls>\S+) text(?P<text>\d+)[^:]*:.*?belowFloor=(?P<below>True|False).*?engineHitHeight=(?P<hit>[\d.]+) pt.*?plateFootprintHeight=(?P<plate>[\d.]+) pt")
FLOOR_PT = 44.0


def parse(path: Path) -> dict[tuple[str, int], list[dict]]:
    out: dict[tuple[str, int], list[dict]] = {}
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        m = LINE.search(line)
        if m:
            out.setdefault((m["cls"], int(m["text"])), []).append({"hit": float(m["hit"]), "plate": float(m["plate"]), "below": m["below"] == "True"})
    return out


def main(argv: list[str]) -> int:
    if len(argv) != 2:
        print(__doc__)
        return 2
    table = parse(Path(argv[1]))
    changed = 0
    for path in sorted(Path(argv[0]).glob("*.json")):
        if path.stem.endswith("-layout") or path.stem in ("fixtures", "baseline-metrics"):
            continue
        side = json.loads(path.read_text(encoding="utf-8"))
        if "class" not in side:
            continue
        key = ("phoneP-card" if side["class"] == "phoneP-card" else side["class"], side["textScale"])
        rows = table.get(key)
        if rows is None:
            side["hitHeightPt"] = None
            side["plateFootprintHeightPt"] = None
            side["hitHeightBelowFloor"] = None
        else:
            last = rows[-1]
            side["hitHeightPt"] = last["hit"]
            side["plateFootprintHeightPt"] = last["plate"]
            side["hitHeightBelowFloor"] = last["below"]
            others = sorted({r["hit"] for r in rows} - {last["hit"]})
            if others:
                side["hitHeightSupersededValues"] = others
        side.pop("hitHeightOtherValues", None)
        side["hitHeightNote"] = "engine tap height (T659); the layout 'cell' rectangle is the plate footprint, not the hit shape"
        path.write_text(json.dumps(side, indent=2) + "\n", encoding="utf-8", newline="\n")
        changed += 1
    print(f"{changed} sidecars updated")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
