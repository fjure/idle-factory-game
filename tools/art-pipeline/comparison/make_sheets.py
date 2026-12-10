"""Comparison sheet generator (T615; research R08 and its plan-review amendments, FR-011, FR-011a, FR-012, FR-013, QA-9).

    python -m comparison.make_sheets <captures-dir> <out-dir> [--fixtures <fixtures.json>] [--commit <sha>] [--extra <dir>]... [--allow-missing]

Reads the capture PNGs and their JSON sidecars (stem `<look>-<geometry>-<class>-t<textScale>-<factoryState>`, validated by `metrics.sidecar`), rejects every
sidecar that does not match its file name, its fixture (seed and, for F006, the pinned capture commit) or the one commit of the direction captures, and
writes one sheet per (class, text scale, factory state): rows F006, A, B and C, columns "same" and "proposed" geometry. It lists the cells that are missing
against the matrix of R08:

* the 70-cell matrix: F006 in the same geometry (4 classes, phoneP-card at 100 % and 200 % text = 5 class variants, x 2 factory states = 10 cells), and each
  direction A, B, C in both geometries (3 x 2 x 10 = 60 cells);
* the 640 x 360 reduced check (UX-5, FR-011a): per direction the dense state only, at 100 % and 200 % text, proposed geometry only (3 x 2 = 6 cells).

F006 has one geometry, so its "proposed" column is not a matrix cell and the sheet marks it n/a. A cell with a rejected sidecar counts as missing.
Exit codes: 0 every matrix cell present and valid, 1 a rejected sidecar or (without --allow-missing) a missing cell, 2 usage or unreadable input.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from metrics.sidecar import GEOMETRIES, stem_of, validate_sidecar

DIRECTIONS = ("A", "B", "C")
ROWS = ("F006",) + DIRECTIONS
# The five class variants of the 70-cell matrix: (class, text scale).
MATRIX_VARIANTS = (("emuP", 100), ("emuL", 100), ("tabL", 100), ("phoneP-card", 100), ("phoneP-card", 200))
REDUCED_CLASS = "phoneL640"
REDUCED_TEXTS = (100, 200)
STATES = ("partial", "dense")
NON_SIDECAR_SUFFIXES = ("-bodymask", "-layout", "-raw")
# T629: whole-site context frames (`rig: "whole-site-context"`, motion/ and context/ folders) are supplements, never cells; the loader skips a stem that carries the rig name.
CONTEXT_RIG = "whole-site-context"
NON_SIDECAR_STEMS = ("baseline-metrics", "index", "fixtures")  # fixtures.json lives next to the captures in reviews/comparison/

CELL_H = 360
CAPTION_H = 22
GAP = 8
BACKGROUND = (30, 30, 34)
MISSING_FILL = (70, 24, 24)
NA_FILL = (44, 44, 48)


def _stem(look: str, geometry: str, cls: str, text: int, state: str) -> str:
    return stem_of({"look": look, "geometry": geometry, "class": cls, "textScale": text, "factoryState": state})


def matrix_cells() -> list[str]:
    """The 70 stems of the capture matrix."""
    cells = []
    for look in ROWS:
        geometries = ("same",) if look == "F006" else GEOMETRIES
        for geometry in geometries:
            for cls, text in MATRIX_VARIANTS:
                for state in STATES:
                    cells.append(_stem(look, geometry, cls, text, state))
    return cells


def reduced_cells() -> list[str]:
    """The 6 stems of the 640 x 360 reduced check: dense state, 100 % and 200 % text, proposed geometry, per direction."""
    return [_stem(look, "proposed", REDUCED_CLASS, text, "dense") for look in DIRECTIONS for text in REDUCED_TEXTS]


def expected_cells() -> list[str]:
    return matrix_cells() + reduced_cells()


def load_captures(directory: Path, fixtures: dict | None = None, commit: str | None = None, extra: tuple[Path, ...] = ()) -> tuple[dict[str, dict], dict[str, list[str]]]:
    """Returns (accepted stem -> sidecar, rejected file name -> problems).

    A capture is accepted only with a PNG, a valid sidecar whose fields give exactly its file name, the seed of its fixture, and the right commit: the pinned
    F006 capture commit of fixtures.json for the F006 look, and one commit (`commit`, or the first one seen) for every direction.
    """
    accepted: dict[str, dict] = {}
    rejected: dict[str, list[str]] = {}
    pngs: dict[str, Path] = {}
    sidecars: dict[str, Path] = {}
    # `extra` directories (T629: the frozen F006 baseline cells that stay where T603 committed them) add cells; the first directory wins a stem.
    for folder in (directory, *extra):
        for p in folder.glob("*.png"):
            if not p.stem.endswith(NON_SIDECAR_SUFFIXES) and CONTEXT_RIG not in p.stem:
                pngs.setdefault(p.stem, p)
        for p in folder.glob("*.json"):
            if p.stem not in NON_SIDECAR_STEMS and not p.stem.endswith(NON_SIDECAR_SUFFIXES) and CONTEXT_RIG not in p.stem:
                sidecars.setdefault(p.stem, p)
    for stem in sorted(pngs):
        if stem not in sidecars:
            rejected[pngs[stem].name] = ["no JSON sidecar"]
    direction_commit = commit
    for stem in sorted(sidecars):
        path = sidecars[stem]
        if stem not in pngs:
            rejected[path.name] = ["sidecar without a PNG"]
            continue
        try:
            side = json.loads(path.read_text(encoding="utf-8"))
        except (OSError, ValueError) as exc:
            rejected[path.name] = [f"unreadable sidecar: {exc}"]
            continue
        if not isinstance(side, dict):
            rejected[path.name] = ["sidecar is not a JSON object"]
            continue
        # Fixtures pin seed and F006 commit; the direction commit is checked below, not against the F006 pin.
        problems = validate_sidecar(side, pngs[stem].name, _fixtures_for(side, fixtures))
        if not problems:
            if side["look"] == "F006":
                pass
            elif direction_commit is None:
                direction_commit = side["commit"]
            elif side["commit"] != direction_commit:
                problems.append(f"commit {side['commit']} differs from the commit of the direction captures ({direction_commit})")
        if problems:
            rejected[path.name] = problems
        else:
            side["_png"] = str(pngs[stem])
            accepted[stem] = side
    return accepted, rejected


def _fixtures_for(side: dict, fixtures: dict | None) -> dict | None:
    """F006 is checked against the pinned capture commit of fixtures.json; a direction capture only for its seed (its commit is checked against the other directions)."""
    if fixtures is None or side.get("look") == "F006":
        return fixtures
    return {**fixtures, "captureCommit": side.get("commit")}


def _font(size: int) -> ImageFont.ImageFont:
    return ImageFont.load_default(size)


def _cell_image(png: Path | None, label: str, kind: str, width: int) -> Image.Image:
    """One grid cell: the capture scaled to CELL_H high, or a placeholder (`missing`, `na`)."""
    canvas = Image.new("RGB", (width, CELL_H + CAPTION_H), BACKGROUND)
    draw = ImageDraw.Draw(canvas)
    if kind == "present" and png is not None:
        with Image.open(png) as source:
            image = source.convert("RGB")
        scale = min(width / image.width, CELL_H / image.height)
        image = image.resize((max(1, round(image.width * scale)), max(1, round(image.height * scale))), Image.LANCZOS)
        canvas.paste(image, ((width - image.width) // 2, 0))
    else:
        fill = MISSING_FILL if kind == "missing" else NA_FILL
        draw.rectangle((0, 0, width - 1, CELL_H - 1), fill=fill)
        text = "MISSING" if kind == "missing" else "n/a"
        draw.text((width // 2, CELL_H // 2), text, fill=(230, 230, 230), font=_font(28), anchor="mm")
    draw.text((4, CELL_H + 3), label, fill=(220, 220, 220), font=_font(14))
    return canvas


def _sheet_cells(cls: str, text: int, state: str) -> list[tuple[str, str, str]]:
    """The grid of one sheet: (row look, geometry, kind) with kind `expected` for a matrix cell and `na` for a cell the matrix does not have."""
    out = []
    reduced = set(reduced_cells())
    matrix = set(matrix_cells())
    for look in ROWS:
        for geometry in GEOMETRIES:
            stem = _stem(look, geometry, cls, text, state)
            out.append((look, geometry, "expected" if stem in matrix or stem in reduced else "na"))
    return out


def sheet_specs() -> list[tuple[str, int, str]]:
    """Every (class, text scale, factory state) that has at least one expected cell."""
    specs = []
    for cls, text in MATRIX_VARIANTS:
        for state in STATES:
            specs.append((cls, text, state))
    for text in REDUCED_TEXTS:
        specs.append((REDUCED_CLASS, text, "dense"))
    return specs


def render_sheet(directory: Path, accepted: dict[str, dict], cls: str, text: int, state: str) -> Image.Image:
    grid = _sheet_cells(cls, text, state)
    sample = next((accepted[s] for s in accepted if accepted[s]["class"] == cls), None)
    aspect = (sample["resolution"]["w"] / sample["resolution"]["h"]) if sample else {"emuP": 0.45, "emuL": 2.22, "tabL": 1.6, "phoneP-card": 0.5625, REDUCED_CLASS: 1.78}[cls]
    width = max(120, round(CELL_H * aspect))
    header = 28
    cols = len(GEOMETRIES)
    sheet = Image.new("RGB", (cols * width + (cols + 1) * GAP, header + len(ROWS) * (CELL_H + CAPTION_H + GAP) + GAP), BACKGROUND)
    draw = ImageDraw.Draw(sheet)
    draw.text((GAP, 6), f"{cls} | text {text} % | {state} | columns: same, proposed geometry | rows: " + ", ".join(ROWS), fill=(240, 240, 240), font=_font(16))
    for index, (look, geometry, kind) in enumerate(grid):
        row, col = divmod(index, cols)
        stem = _stem(look, geometry, cls, text, state)
        if kind == "na":
            cell = _cell_image(None, f"{look} {geometry}: not in the matrix", "na", width)
        elif stem in accepted:
            cell = _cell_image(Path(accepted[stem].get("_png") or directory / f"{stem}.png"), stem, "present", width)
        else:
            cell = _cell_image(None, stem, "missing", width)
        sheet.paste(cell, (GAP + col * (width + GAP), header + GAP + row * (CELL_H + CAPTION_H + GAP)))
    return sheet


def build_report(accepted: dict[str, dict], rejected: dict[str, list[str]]) -> dict:
    expected = expected_cells()
    expected_set = set(expected)
    missing = [stem for stem in expected if stem not in accepted]
    extra = sorted(stem for stem in accepted if stem not in expected_set)
    return {
        "schema": 1,
        "expected": len(expected),
        "matrix": len(matrix_cells()),
        "reduced640x360": len(reduced_cells()),
        "present": len(expected) - len(missing),
        "missing": missing,
        "rejected": rejected,
        "extra": extra,
    }


def make_sheets(directory: Path, out_dir: Path, fixtures: dict | None = None, commit: str | None = None, extra: tuple[Path, ...] = ()) -> dict:
    accepted, rejected = load_captures(directory, fixtures, commit, extra)
    out_dir.mkdir(parents=True, exist_ok=True)
    report = build_report(accepted, rejected)
    sheets = []
    for cls, text, state in sheet_specs():
        name = f"sheet-{cls}-t{text}-{state}.png"
        render_sheet(directory, accepted, cls, text, state).save(out_dir / name)
        sheets.append(name)
    report["sheets"] = sheets
    (out_dir / "index.json").write_text(json.dumps(report, indent=1) + "\n", encoding="utf-8", newline="\n")
    return report


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("captures")
    parser.add_argument("out")
    parser.add_argument("--fixtures")
    parser.add_argument("--commit", help="the commit every direction capture must carry (default: the first one seen)")
    parser.add_argument("--extra", action="append", default=[], help="another directory of captures (repeatable), for example the frozen F006 baseline cells")
    parser.add_argument("--allow-missing", action="store_true", help="list the missing cells but do not fail on them")
    args = parser.parse_args(argv)
    captures = Path(args.captures)
    if not captures.is_dir():
        print(f"not a directory: {captures}", file=sys.stderr)
        return 2
    try:
        fixtures = json.loads(Path(args.fixtures).read_text(encoding="utf-8")) if args.fixtures else None
    except (OSError, ValueError) as exc:
        print(f"unreadable fixtures: {exc}", file=sys.stderr)
        return 2
    extra = tuple(Path(e) for e in args.extra)
    bad = [e for e in extra if not e.is_dir()]
    if bad:
        print(f"not a directory: {bad[0]}", file=sys.stderr)
        return 2
    report = make_sheets(captures, Path(args.out), fixtures, args.commit, extra)
    for name, problems in sorted(report["rejected"].items()):
        print("REJECTED", name, *problems, sep="\n  ")
    for stem in report["missing"]:
        print("MISSING", stem)
    print(f"{report['present']}/{report['expected']} cells present ({report['matrix']} matrix + {report['reduced640x360']} reduced 640x360), "
          f"{len(report['missing'])} missing, {len(report['rejected'])} rejected, {len(report['extra'])} extra; {len(report['sheets'])} sheets")
    if report["rejected"]:
        return 1
    return 0 if args.allow_missing or not report["missing"] else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
