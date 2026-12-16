"""Feature 007 trial tooling (T630, research R18): blind trial packets from the T629 comparison captures, and the oracles that score them.

Three trials are built (SC-009 is skipped by owner decision). The preparer builds packets; fresh namer agents and the owner take them; the preparer never names a tile.

    SC-003  silhouette naming per direction (F006 baseline and looks A, B, C): shuffled grayscale machine silhouettes at the phone-portrait fit-all scale,
            10 trials per machine type. Pass per direction: each type named correctly in >= 9 of its 10 trials.
    SC-005  material prompts per direction (looks A, B, C): 10 region prompts on the dense capture. Guidance: >= 8 of 10 correct.
    SC-008  blind state naming per direction (F006, A, B, C) in grayscale, deuteranopia, protanopia and tritanopia: machine tiles from static reduced-motion
            captures (one stopped machine among running machines included) plus whole-frame stopped-machine naming. Binding: no state named below its F006 rate.
    SC-009  NOT RUN, owner decision 2026-12-08 ("Skip it"), as for F006: no timed-trial pages are built.

Blinding. `build` writes the answer-free packets to --out (inside the repository) and every answer to --keys, which must lie OUTSIDE the repository, together
with a secret salt. All shuffles and the opaque set codes derive from the integer seeds in `seeds.json` AND the salt, so the repository alone cannot reproduce a
key. The direction label never appears in a namer's folder: sets carry per-series opaque codes (`k7q2`), file names are numbers, PNGs are re-encoded from raw
pixels (no text chunks), and F006 key-colour background is replaced by a flat neutral (Art Director note F5 on Issue #825) so the green void does not name the
baseline. Scoring is `score-sc003 | score-sc005 | score-sc008`; the keys are released into the repository only after scoring.

Run from the repository root with the art-pipeline environment:
    uv run --frozen --offline --project tools/art-pipeline python tools/art-pipeline/trials/f007/f007_trials.py build \
        --evidence specs/007-stylized-industrial-visual-reboot/reviews/comparison --out specs/007-stylized-industrial-visual-reboot/reviews/trials-f007 \
        --keys <folder outside the repository> [--regions <sc005 regions json, outside the repository>]
"""
from __future__ import annotations

import argparse
import hashlib
import json
import random
import re
import secrets
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

HERE = Path(__file__).resolve().parent
TRIALS = HERE.parent
ROOT = TRIALS.parent
REPO = HERE.parents[3]
for p in (str(ROOT), str(TRIALS), str(TRIALS / "f006")):
    if p not in sys.path:
        sys.path.insert(0, p)

import final_readability as fr  # noqa: E402

SEEDS_PATH = HERE / "seeds.json"
KEY_RGB = (0, 255, 0)
NEUTRAL_RGB = (42, 47, 58)  # flat replacement of the F006 key background; the F006 HUD/floor mid tone
FILTERS = fr.FILTERS
MACHINES = ["miner", "smelter", "press", "assembler"]
STATES = ["running", "waiting", "missing-input", "storage-full", "paused", "inactive"]
STATE_WORDS = {"running": "running", "waiting": "waiting", "missing input": "missing-input", "missing-input": "missing-input", "storage full": "storage-full",
               "storage-full": "storage-full", "paused": "paused", "inactive": "inactive"}
MATERIALS = ["steel", "copper", "concrete", "iron"]
# direction id (kept only in keys) -> geometry of its matrix cells. F006 exists only in the frozen "same" geometry; looks A to C are judged in their proposed one.
DIRECTIONS = {"F006": "same", "A": "proposed", "B": "proposed", "C": "proposed"}
# R1 re-trial (T663): the F006 control and the shipped look C (R1) from the comparison-r1 re-capture; looks A and B are not re-captured.
SC008_QUOTA_R1 = {"missing-input": 8, "storage-full": 4, "paused": 2, "running": 8, "waiting": 4, "inactive": 4}
PROFILES = {
    "t630": {"directions": DIRECTIONS, "seeds": "seeds.json", "reference": False, "quota": None, "states": ("dense", "partial")},
    "r1": {"directions": {"F006": "same", "C": "proposed"}, "seeds": "seeds-r1.json", "reference": True, "quota": SC008_QUOTA_R1, "states": ("dense", "partial", "waiting")},
}
FORBIDDEN_NAME_PARTS = ["f006", "proposed", "same", "key", "dense", "partial", "onestopped", "reduced", "bodymask", "layout", "look", "stopped"]
CLASS_PORTRAIT = ["emuP", "phoneP-card"]

LETTERS = "abcdefghjkmnpqrstuvwxyz"
DIGITS = "23456789"


def load_seeds(path: Path = SEEDS_PATH) -> dict:
    return json.loads(path.read_text(encoding="utf-8"))


def inside_repo(path: Path) -> bool:
    try:
        path.resolve().relative_to(REPO)
        return True
    except ValueError:
        return False


def write_json(path: Path, data) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8", newline="\n")


def rng_for(seed: int, salt: str, purpose: str) -> random.Random:
    return random.Random(f"{seed}:{salt}:{purpose}")


def set_codes(seed: int, salt: str, series: str, directions: list[str]) -> dict[str, str]:
    """Opaque, series-specific set codes (a letter, a digit, a letter, a digit). A direction has a different code in every series."""
    rng = rng_for(seed, salt, f"codes-{series}")
    codes: dict[str, str] = {}
    used: set[str] = set()
    for d in directions:
        while True:
            c = rng.choice(LETTERS) + rng.choice(DIGITS) + rng.choice(LETTERS) + rng.choice(DIGITS)
            if c not in used:
                used.add(c)
                codes[d] = c
                break
    return codes


# --- evidence access ---------------------------------------------------------------------------------------------------

class Evidence:
    """The T629 comparison folder: matrix cells `<look>-<geo>-<class>-t<text>-<state>.png` (+ `-bodymask.png`, `-layout.json`, `.json`), the frozen F006 cells under
    `F006/`, the SC-010 frames under `motion/` and `fixtures.json`."""

    def __init__(self, root: Path):
        self.root = Path(root)
        self.fixtures = json.loads((self.root / "fixtures.json").read_text(encoding="utf-8"))

    def folder(self, look: str) -> Path:
        """The frozen F006 cells sit in an `F006/` sub folder of the T629 evidence and in the root of a re-capture (comparison-r1), which holds F006 and C side by side."""
        return self.root / "F006" if look == "F006" and (self.root / "F006").is_dir() else self.root

    def stem(self, look: str, geo: str, cls: str, text: str, state: str) -> str:
        return f"{look}-{geo}-{cls}-{text}-{state}"

    def has(self, look: str, geo: str, cls: str, text: str, state: str) -> bool:
        return (self.folder(look) / f"{self.stem(look, geo, cls, text, state)}.png").exists()

    def cell(self, look: str, geo: str, cls: str, text: str, state: str) -> tuple[Image.Image, dict]:
        stem = self.stem(look, geo, cls, text, state)
        d = self.folder(look)
        return Image.open(d / f"{stem}.png").convert("RGB"), json.loads((d / f"{stem}-layout.json").read_text(encoding="utf-8"))

    def mask(self, look: str, geo: str, cls: str, text: str, state: str) -> Image.Image:
        return Image.open(self.folder(look) / f"{self.stem(look, geo, cls, text, state)}-bodymask.png").convert("RGB")

    def sidecar(self, look: str, geo: str, cls: str, text: str, state: str) -> dict:
        return json.loads((self.folder(look) / f"{self.stem(look, geo, cls, text, state)}.json").read_text(encoding="utf-8"))

    def motion(self, look: str, cls: str, kind: str) -> Image.Image:
        return Image.open(self.root / "motion" / f"{look}-same-{cls}-t100-dense-{kind}.png").convert("RGB")

    def slots(self, state: str) -> list[dict]:
        return self.fixtures["states"][state]["slots"]

    def columns(self, look: str, geo: str, cls: str) -> int:
        try:
            return int(self.sidecar(look, geo, cls, "t100", "dense").get("columns", 3))
        except (FileNotFoundError, KeyError, ValueError):
            return 3


def neutralise(img: Image.Image) -> Image.Image:
    """Fresh RGB image from raw pixels (no PNG text chunks). The pure key colour (an F006 background) becomes a flat neutral; nothing else changes."""
    rgb = img.convert("RGB")
    r, g, b = rgb.split()
    key = ImageChops.multiply(ImageChops.multiply(r.point(lambda v: 255 if v == 0 else 0), g.point(lambda v: 255 if v == 255 else 0)), b.point(lambda v: 255 if v == 0 else 0))
    out = Image.new("RGB", rgb.size)
    out.putdata(list(rgb.getdata()))
    out.paste(Image.new("RGB", rgb.size, NEUTRAL_RGB), mask=key)
    return out


def filtered(base: Image.Image, mode: str) -> Image.Image:
    """Grayscale or colour-vision version of an image (the F004 transforms), computed once per distinct colour."""
    data = list(base.convert("RGB").getdata())
    table = {px: fr.checks._transform(px, mode) for px in set(data)}
    out = Image.new("RGB", base.size)
    out.putdata([table[px] for px in data])
    return out


def save_png(img: Image.Image, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    fresh = Image.new("RGB", img.size)
    fresh.putdata(list(img.convert("RGB").getdata()))
    fresh.save(path, format="PNG", compress_level=9)


def nonkey_mask(mask_rgb: Image.Image) -> Image.Image:
    r, g, b = mask_rgb.convert("RGB").split()
    key = ImageChops.multiply(ImageChops.multiply(r.point(lambda v: 255 if v <= 1 else 0), g.point(lambda v: 255 if v >= 254 else 0)), b.point(lambda v: 255 if v <= 1 else 0))
    return ImageChops.invert(key)


def box_of(rect: dict, pad: float = 0.0) -> tuple[int, int, int, int]:
    return (round(rect["x"] - pad), round(rect["y"] - pad), round(rect["x"] + rect["w"] + pad), round(rect["y"] + rect["h"] + pad))


def crop_padded(img: Image.Image, box: tuple[int, int, int, int], fill=NEUTRAL_RGB) -> Image.Image:
    """Crop that may reach outside the image; the outside is filled with a flat neutral."""
    w, h = box[2] - box[0], box[3] - box[1]
    out = Image.new(img.mode, (w, h), fill if img.mode == "RGB" else 0)
    out.paste(img.crop(box), (0, 0))
    return out


# --- SC-003: silhouettes -----------------------------------------------------------------------------------------------

def foreign_share(nonkey: Image.Image, machines: list[dict], index: int) -> float:
    """Share of the opaque pixels inside machine `index`'s body box that lie in another machine's cell and not in its own: a neighbour-bleed estimate."""
    own = machines[index]
    bx = box_of(own["body"])
    crop = crop_padded(nonkey, bx, fill=0)
    total = crop.histogram()[255]
    if total == 0:
        return 1.0
    foreign = Image.new("L", crop.size, 0)
    draw = ImageDraw.Draw(foreign)
    for j, other in enumerate(machines):
        if j != index:
            c = box_of(other["cell"])
            draw.rectangle((c[0] - bx[0], c[1] - bx[1], c[2] - bx[0] - 1, c[3] - bx[1] - 1), fill=255)
    c = box_of(own["cell"])
    draw.rectangle((c[0] - bx[0], c[1] - bx[1], c[2] - bx[0] - 1, c[3] - bx[1] - 1), fill=0)
    return ImageChops.multiply(crop, foreign).histogram()[255] / total


MIN_BODY_SHARE = 0.5  # a silhouette with less than half the median machine area of its type is a defective tile
MAX_TILE_COVERAGE = 0.30  # share of a state tile that may lie outside the frame or under heads-up-display panels


def _edge_cut(mask: Image.Image, box: tuple[int, int, int, int]) -> bool:
    """True when machine pixels inside the body box lie on the outermost row or column of the frame: the capture cut the machine off."""
    w, h = mask.size
    x0, y0, x1, y1 = max(box[0], 0), max(box[1], 0), min(box[2], w), min(box[3], h)
    if x1 <= x0 or y1 <= y0:
        return True  # the whole body box is outside the frame
    edges = []
    if box[0] <= 0:
        edges.append((0, y0, 1, y1))
    if box[2] >= w:
        edges.append((w - 1, y0, w, y1))
    if box[1] <= 0:
        edges.append((x0, 0, x1, 1))
    if box[3] >= h:
        edges.append((x0, h - 1, x1, h))
    return any(mask.crop(e).histogram()[255] > 0 for e in edges)


def silhouette_pool(ev: Evidence, look: str, geo: str) -> list[dict]:
    """Every (frame, machine) silhouette candidate of one look: phone-portrait cells first, then the landscape and tablet cells, each scaled to the look's emuP
    fit-all cell width. Identical silhouettes are flagged `duplicate` and picked last. Sorted so the cleanest (least neighbour bleed) come first within each source tier."""
    ref_w = None
    pool: list[dict] = []
    seen: set[str] = set()
    tiers = [(CLASS_PORTRAIT, ("t100", "t200")), (["emuL", "tabL"], ("t100",)), (["phoneL640"], ("t100", "t200"))]
    for tier, (classes, texts) in enumerate(tiers):
        for cls in classes:
            for text in texts:
                for state in ("dense", "partial"):
                    if not ev.has(look, geo, cls, text, state):
                        continue
                    _, layout = ev.cell(look, geo, cls, text, state)
                    mask = nonkey_mask(ev.mask(look, geo, cls, text, state))
                    machines = layout["machines"]
                    if cls == "emuP" and ref_w is None and machines:
                        ref_w = machines[0]["cell"]["w"]
                    for i, m in enumerate(machines):
                        pool.append({"tier": tier, "stem": ev.stem(look, geo, cls, text, state), "slot": m["slot"], "machine": m["machine"], "cellW": m["cell"]["w"],
                                     "share": foreign_share(mask, machines, i), "clipped": _edge_cut(mask, box_of(m["body"])), "_mask": mask, "_body": m["body"]})
    if ref_w is None:
        ref_w = pool[0]["cellW"] if pool else 1.0
    out = []
    for c in pool:
        sil = crop_padded(c.pop("_mask"), box_of(c.pop("_body")), fill=0)
        scale = ref_w / c["cellW"]
        if abs(scale - 1.0) > 0.005:
            sil = sil.resize((max(1, round(sil.width * scale)), max(1, round(sil.height * scale))), Image.BILINEAR).point(lambda v: 255 if v >= 128 else 0)
        c["silhouette"] = sil
        c["scale"] = round(scale, 4)
        digest = hashlib.sha1(sil.tobytes() + str(sil.size).encode()).hexdigest()
        c["duplicate"] = digest in seen  # the same art renders identically in every instance of a type at one scale; duplicates only fill up to the trial count
        seen.add(digest)
        c["hash"] = digest[:10]
        c.pop("mask", None)
        out.append(c)
    # packet defects (T630 phase 2): a body box that leaves the frame, or far too little machine body, never goes into a packet
    areas: dict[str, list[int]] = {}
    for c in out:
        areas.setdefault(c["machine"], []).append(c["silhouette"].histogram()[255])
    for c in out:
        med = sorted(areas[c["machine"]])[len(areas[c["machine"]]) // 2]
        c["area"] = c["silhouette"].histogram()[255]
        c["defect"] = c["clipped"] or c["area"] < MIN_BODY_SHARE * med
    return out


def pick_silhouettes(pool: list[dict], per_type: int | dict, rng: random.Random, used: set | None = None, used_hashes: set | None = None) -> dict[str, list[dict]]:
    """`per_type` silhouettes of every machine type: phone-portrait tier first, least neighbour bleed first (seeded shuffle breaks ties), then the other tiers.
    Candidates whose (frame, slot) is in `used`, or whose silhouette hash is in `used_hashes` (an identical outline of a reference), come last."""
    chosen: dict[str, list[dict]] = {}
    used = used or set()
    used_hashes = used_hashes or set()
    for machine in MACHINES:
        want = per_type[machine] if isinstance(per_type, dict) else per_type
        if want == 0:
            chosen[machine] = []
            continue
        cands = [c for c in pool if c["machine"] == machine and not c["defect"]]
        rng.shuffle(cands)
        cands.sort(key=lambda c: ((c["stem"], c["slot"]) in used, c["hash"] in used_hashes, c["duplicate"], c["tier"], round(c["share"], 2)))
        if len(cands) < want:
            raise SystemExit(f"only {len(cands)} usable silhouettes of {machine}; {want} needed")
        chosen[machine] = cands[:want]
    return chosen


TILE_COLS_SC003 = 5
SHEET_TILES_SC003 = 10


REFERENCE_PER_TYPE = 2  # labelled example silhouettes per machine type on the reference sheet (R1 method, brief 6.2)


def reference_sheet(refs: dict[str, list[dict]], tw: int, th: int) -> Image.Image:
    """One labelled row per machine type: the type name, then its example silhouettes at the same pixel scale as the numbered tiles."""
    gap, label_w = 8, 150
    n = max(len(v) for v in refs.values())
    sheet = Image.new("RGB", (label_w + n * (tw + gap) + gap, len(MACHINES) * (th + gap) + gap), (200, 200, 200))
    draw = ImageDraw.Draw(sheet)
    for r, m in enumerate(MACHINES):
        y = gap + r * (th + gap)
        draw.rectangle([gap, y, label_w - gap, y + th - 1], fill=(0, 0, 0))
        draw.text((gap + 10, y + th // 2 - 11), m, fill=(255, 255, 255), font=fr._font(22))
        for i, c in enumerate(refs[m]):
            x = label_w + i * (tw + gap)
            tile = Image.new("RGB", (tw, th), (255, 255, 255))
            tile.paste((0, 0, 0), ((tw - c["silhouette"].width) // 2, (th - c["silhouette"].height) // 2), c["silhouette"])
            sheet.paste(tile, (x, y))
    return sheet


def build_sc003(ev: Evidence, out_dir: Path, keys: dict, seeds: dict, salt: str, directions: dict | None = None, reference: bool = False) -> dict:
    """`reference` adds the R1 method: a labelled reference sheet (two example silhouettes per type from the same set, never among the numbered tiles and, where the
    set has enough different outlines, never an identical outline) so the namer matches shapes instead of guessing names."""
    directions = directions or DIRECTIONS
    cfg = seeds["sc003"]
    codes = set_codes(cfg["seed"], salt, "sc003", list(directions))
    key = {"schema": 1, "series": "sc003", "required": cfg["required"], "perType": cfg["perType"], "method": "reference-sheet" if reference else "blind-naming", "sets": {}}
    for d, geo in directions.items():
        rng = rng_for(cfg["seed"], salt, f"sc003-{d}")
        pool = silhouette_pool(ev, d, geo)
        refs: dict[str, list[dict]] = {}
        used: set = set()
        used_hashes: set = set()
        if reference:
            refs = pick_silhouettes(pool, REFERENCE_PER_TYPE, rng_for(cfg["seed"], salt, f"sc003-ref-{d}"))
            used = {(c["stem"], c["slot"]) for lst in refs.values() for c in lst}
            used_hashes = {c["hash"] for lst in refs.values() for c in lst}
        picked = pick_silhouettes(pool, cfg["perType"], rng, used, used_hashes)  # defective candidates are rejected here
        flat = [dict(c, machine=m) for m, lst in picked.items() for c in lst]
        rng.shuffle(flat)
        every = flat + [c for lst in refs.values() for c in lst]
        tw = max(c["silhouette"].width for c in every) + 24
        th = max(c["silhouette"].height for c in every) + 24
        gap, header = 8, 22
        folder = out_dir / "sc003" / codes[d]
        sheets = []
        if reference:
            save_png(reference_sheet(refs, tw, th), folder / "reference.png")
        for s in range(0, len(flat), SHEET_TILES_SC003):
            chunk = flat[s:s + SHEET_TILES_SC003]
            rows = -(-len(chunk) // TILE_COLS_SC003)
            sheet = Image.new("RGB", (TILE_COLS_SC003 * (tw + gap) + gap, rows * (th + header + gap) + gap), (200, 200, 200))
            draw = ImageDraw.Draw(sheet)
            for i, c in enumerate(chunk):
                x, y = gap + (i % TILE_COLS_SC003) * (tw + gap), gap + (i // TILE_COLS_SC003) * (th + header + gap)
                tile = Image.new("RGB", (tw, th), (255, 255, 255))
                tile.paste((0, 0, 0), ((tw - c["silhouette"].width) // 2, (th - c["silhouette"].height) // 2), c["silhouette"])
                sheet.paste(tile, (x, y + header))
                draw.rectangle([x, y, x + 34, y + header - 2], fill=(0, 0, 0))
                draw.text((x + 4, y + 2), str(s + i + 1), fill=(255, 255, 255), font=fr._font(17))
            name = f"sheet_{s // SHEET_TILES_SC003 + 1}.png"
            save_png(sheet, folder / name)
            sheets.append(name)
        key["sets"][codes[d]] = {"direction": d, "geometry": geo,
                                 "references": [{"machine": m, "source": c["stem"], "slot": c["slot"], "hash": c["hash"]} for m, lst in refs.items() for c in lst],
                                 "tiles": [{"number": n + 1, "machine": c["machine"], "source": c["stem"], "slot": c["slot"], "scale": c["scale"],
                                            "neighbourBleed": round(c["share"], 4), "duplicateSilhouette": c["duplicate"], "hash": c["hash"],
                                            "sameOutlineAsReference": c["hash"] in used_hashes} for n, c in enumerate(flat)]}
        (folder / "TASK.md").write_text((SC003_REF_TASK if reference else SC003_TASK).replace("__CODE__", codes[d]).replace("__N__", str(len(flat))).replace("__SHEETS__", str(len(sheets))), encoding="utf-8", newline="\n")
        (folder / "ANSWER-TEMPLATE.md").write_text(answer_template_sc003(codes[d], len(flat)), encoding="utf-8", newline="\n")
    keys["sc003-key.json"] = key
    return {"codes": sorted(codes.values()), "tilesPerSet": len(flat),
            "tilesWithReferenceOutline": {c: sum(t["sameOutlineAsReference"] for t in s["tiles"]) for c, s in key["sets"].items()}}


def answer_template_sc003(code: str, n: int) -> str:
    rows = "\n".join(f"| {i} |  |  |" for i in range(1, n + 1))
    return f"# Answer, silhouette set {code}\n\n## {code}\n\n| number | machine type | certainty and deciding shape feature |\n|---|---|---|\n{rows}\n"


# --- SC-008: state naming ----------------------------------------------------------------------------------------------

TILE_MARGIN = 24
SC008_QUOTA = {"missing-input": 8, "storage-full": 4, "paused": 2, "running": 8}
SC008_COLUMNS = 6


def fixture_slot(ev: Evidence, state: str, slot: int) -> dict:
    return ev.slots(state)[slot]


def kept_stopped_slot(reduced: Image.Image, onestopped: Image.Image, layout: dict, candidates: list[int]) -> int:
    """The one machine that keeps its stopped cue in a one-stopped frame (Art Director note F7: the frame itself does not name it). Among the fixture's stopped
    slots it is the one whose body box differs least between the dense reduced frame and the one-stopped frame (the others lose their cue)."""
    diff = ImageChops.difference(reduced.convert("RGB"), onestopped.convert("RGB")).convert("L")
    best, best_sum = None, None
    by_slot = {m["slot"]: m for m in layout["machines"]}
    for s in candidates:
        crop = crop_padded(diff, box_of(by_slot[s]["body"]), fill=0)
        total = sum(i * n for i, n in enumerate(crop.histogram()))
        if best_sum is None or total < best_sum:
            best, best_sum = s, total
    return best


def tile_coverage(ev: Evidence, look: str, geo: str, frame: str, slot: int) -> float:
    """Share of a state tile (body box plus margin) that lies outside the frame or under a heads-up-display rectangle. Such a tile cannot show the machine or its cue."""
    cls, kind = frame.rsplit("-", 1)
    img, lay = ev.cell(look, "same" if kind == "onestopped" else geo, cls, "t100", "dense" if kind == "onestopped" else kind)
    m = next(x for x in lay["machines"] if x["slot"] == slot)
    b = box_of(m["body"], TILE_MARGIN)
    area = (b[2] - b[0]) * (b[3] - b[1])
    left, top, right, bottom = max(b[0], 0), max(b[1], 0), min(b[2], img.width), min(b[3], img.height)
    if right <= left or bottom <= top:
        return 1.0
    ui = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(ui)
    for q in lay.get("uiRects", []):
        d.rectangle((q["x"], q["y"], q["x"] + q["w"] - 1, q["y"] + q["h"] - 1), fill=255)
    covered = ui.crop((left, top, right, bottom)).histogram()[255]
    return round(1 - ((right - left) * (bottom - top) - covered) / area, 4)


def tile_universe(ev: Evidence, look: str, geo: str, states: tuple = ("dense", "partial")) -> list[dict]:
    """Every machine of the static reduced-motion frames of one look: the matrix cells (dense, partial) at the two phone-portrait classes plus the one-stopped
    frames. Each carries the machine type and the state the frame shows."""
    tiles = []
    for cls in CLASS_PORTRAIT:
        for state in states:
            if not ev.has(look, geo, cls, "t100", state):
                continue
            img, layout = ev.cell(look, geo, cls, "t100", state)
            for m in layout["machines"]:
                fx = fixture_slot(ev, state, m["slot"])
                tiles.append({"frame": f"{cls}-{state}", "img": img, "body": m["body"], "slot": m["slot"], "machine": m["machine"], "state": fx["state"], "kind": "matrix",
                              "upgrade": bool(fx.get("upgrade"))})
        # the one-stopped frame uses the frozen "same" geometry in every look
        if (ev.root / "motion" / f"{look}-same-{cls}-t100-dense-reduced-onestopped.png").exists() and ev.has(look, "same", cls, "t100", "dense"):
            _, layout = ev.cell(look, "same", cls, "t100", "dense")
            reduced = ev.motion(look, cls, "reduced")
            one = ev.motion(look, cls, "reduced-onestopped")
            stopped = [i for i, s in enumerate(ev.slots("dense")) if s["state"] in ("missing-input", "storage-full")]
            kept = kept_stopped_slot(reduced, one, layout, stopped)
            for m in layout["machines"]:
                fx = fixture_slot(ev, "dense", m["slot"])
                state = fx["state"] if m["slot"] == kept else "running"
                tiles.append({"frame": f"{cls}-onestopped", "img": one, "body": m["body"], "slot": m["slot"], "machine": m["machine"], "state": state, "kind": "onestopped",
                              "keptStopped": m["slot"] == kept, "upgrade": bool(fx.get("upgrade"))})
    # fallback tier: the landscape and tablet matrix cells, used only when the phone-portrait tiles are not enough
    for cls in ("emuL", "tabL"):
        for state in ("dense", "partial"):
            if not ev.has(look, geo, cls, "t100", state):
                continue
            img, layout = ev.cell(look, geo, cls, "t100", state)
            for m in layout["machines"]:
                fx = fixture_slot(ev, state, m["slot"])
                tiles.append({"frame": f"{cls}-{state}", "img": img, "body": m["body"], "slot": m["slot"], "machine": m["machine"], "state": fx["state"], "kind": "matrix",
                              "upgrade": bool(fx.get("upgrade")), "fallback": True})
    for t in tiles:
        t["coverage"] = tile_coverage(ev, look, geo, t["frame"], t["slot"])
        t["defect"] = t["coverage"] > MAX_TILE_COVERAGE
    return tiles


def pick_tiles(universe: list[dict], quota: dict[str, int], rng: random.Random, used: set | None = None) -> list[dict]:
    """All stopped and paused tiles up to the quota; the running tiles are a seeded draw that keeps at least two from the one-stopped frames."""
    chosen = []
    used = used or set()
    for state, n in quota.items():
        if n == 0:
            continue
        pool = [t for t in universe if t["state"] == state and not t["defect"]]
        rng.shuffle(pool)
        pool.sort(key=lambda t: ((t["frame"], t["slot"]) in used, bool(t.get("fallback"))))
        if state == "running":
            one = [t for t in pool if t["kind"] == "onestopped"]
            rest = [t for t in pool if t["kind"] != "onestopped"]
            take = one[:2] + rest[: n - min(2, len(one))]
            take = take[:n]
        else:
            take = pool[:n]
        if len(take) < n:
            raise SystemExit(f"only {len(take)} tiles of state {state}; {n} needed")
        chosen += take
    return chosen


def render_tile(t: dict) -> Image.Image:
    img = neutralise(t["img"])
    return crop_padded(img, box_of(t["body"], pad=TILE_MARGIN))


def sheet_with_numbers(tiles: list[Image.Image], order: list[int], mode: str) -> Image.Image:
    tw = max(t.width for t in tiles)
    th = max(t.height for t in tiles)
    gap, header = 8, 22
    cols = SC008_COLUMNS
    rows = -(-len(order) // cols)
    base = Image.new("RGB", (cols * (tw + gap) + gap, rows * (th + header + gap) + gap), fr.BACKGROUND)
    pos = [(gap + (i % cols) * (tw + gap), gap + (i // cols) * (th + header + gap)) for i in range(len(order))]
    for idx, (x, y) in zip(order, pos):
        base.paste(tiles[idx], (x + (tw - tiles[idx].width) // 2, y + header + (th - tiles[idx].height) // 2))
    sheet = filtered(base, mode)
    draw = ImageDraw.Draw(sheet)
    for i, (x, y) in enumerate(pos):
        draw.rectangle([x, y, x + 34, y + header - 2], fill=(0, 0, 0))
        draw.text((x + 4, y + 2), str(i + 1), fill=(255, 255, 255), font=fr._font(17))
        cx = x + tw // 2  # centre ticks: the machine to name is the one under them
        draw.line([cx, y + header - 4, cx, y + header], fill=(255, 255, 255), width=3)
    return sheet


def frame_key(ev: Evidence, look: str, fixture: str) -> dict:
    """The not-running machines of a whole frame: slot, row, column (1-based, `columns` per row) and state."""
    cols = ev.columns(look, "same", "emuP")
    if fixture == "onestopped":
        _, layout = ev.cell(look, "same", "emuP", "t100", "dense")
        stopped = [i for i, s in enumerate(ev.slots("dense")) if s["state"] in ("missing-input", "storage-full")]
        kept = kept_stopped_slot(ev.motion(look, "emuP", "reduced"), ev.motion(look, "emuP", "reduced-onestopped"), layout, stopped)
        stops = [(kept, ev.slots("dense")[kept]["state"])]
    else:
        stops = [(i, s["state"]) for i, s in enumerate(ev.slots("dense")) if s["state"] != "running" and s["cond"] == "occupied"]
    return {"stopped": [{"slot": s, "row": s // cols + 1, "column": s % cols + 1, "state": st, "machine": ev.slots("dense")[s]["machine"]} for s, st in stops], "columns": cols}


def build_sc008(ev: Evidence, out_dir: Path, keys: dict, seeds: dict, salt: str, directions: dict | None = None, quota: dict | None = None,
                states: tuple = ("dense", "partial")) -> dict:
    directions = directions or DIRECTIONS
    quota = quota or SC008_QUOTA
    cfg = seeds["sc008"]
    codes = set_codes(cfg["seed"], salt, "sc008", list(directions))
    key = {"schema": 1, "series": "sc008", "sets": {}, "f006Baseline": cfg["f006Baseline"]}
    counts = {}
    for d, geo in directions.items():
        rng = rng_for(cfg["seed"], salt, f"sc008-{d}")
        picked = pick_tiles(tile_universe(ev, d, geo, states), quota, rng)
        rendered = [render_tile(t) for t in picked]
        folder = out_dir / "sc008" / codes[d]
        entry = {"direction": d, "geometry": geo, "tileFilters": {}, "frames": {}}
        for mode in FILTERS:
            order = list(range(len(picked)))
            rng_for(cfg["seed"], salt, f"sc008-{d}-{mode}").shuffle(order)
            save_png(sheet_with_numbers(rendered, order, mode), folder / f"tiles_{mode}.png")
            entry["tileFilters"][mode] = [{"number": n + 1, "machine": picked[i]["machine"], "state": picked[i]["state"], "frame": picked[i]["frame"], "slot": picked[i]["slot"],
                                           "keptStopped": picked[i].get("keptStopped", False)} for n, i in enumerate(order)]
        # whole frames: each fixture (one-stopped, dense reduced) in each filter, emuP, shuffled and numbered
        items = [(fx, mode) for fx in ("onestopped", "reduced") for mode in FILTERS]
        rng_for(cfg["seed"], salt, f"sc008-{d}-frames").shuffle(items)
        for n, (fx, mode) in enumerate(items, start=1):
            frame = neutralise(ev.motion(d, "emuP", "reduced-onestopped" if fx == "onestopped" else "reduced"))
            save_png(filtered(frame, mode), folder / f"frame_{n:02d}.png")
            entry["frames"][str(n)] = {"fixture": fx, "filter": mode} | frame_key(ev, d, fx)
        key["sets"][codes[d]] = entry
        counts[codes[d]] = len(picked)
        (folder / "TASK.md").write_text(SC008_TASK.replace("__CODE__", codes[d]).replace("__TILES__", str(len(picked))).replace("__FRAMES2__", f"{len(items):02d}").replace("__FRAMES__", str(len(items))), encoding="utf-8", newline="\n")
        (folder / "ANSWER-TEMPLATE.md").write_text(answer_template_sc008(codes[d], len(picked), len(items)), encoding="utf-8", newline="\n")
    keys["sc008-key.json"] = key
    return {"codes": sorted(codes.values()), "tilesPerSheet": sorted(counts.values())}


def answer_template_sc008(code: str, tiles: int, frames: int) -> str:
    parts = [f"# Answer, state set {code}\n"]
    for mode in FILTERS:
        rows = "\n".join(f"| {i} |  |  |  |" for i in range(1, tiles + 1))
        parts.append(f"## {code} / {mode}\n\n| number | machine type | state | certainty and deciding cue |\n|---|---|---|---|\n{rows}\n")
    rows = "\n".join(f"| {i} | none |  |  |  |" for i in range(1, frames + 1))
    parts.append(f"## {code} / frames\n\nOne row per machine that is NOT running. Replace the `none` row for a frame when it has such machines; add rows as needed.\n\n"
                 f"| frame | row | column | state | certainty and deciding cue |\n|---|---|---|---|---|\n{rows}\n")
    return "\n".join(parts)


# --- SC-005: material prompts ------------------------------------------------------------------------------------------

def build_sc005(ev: Evidence, out_dir: Path, keys: dict, seeds: dict, salt: str, regions: dict, directions: dict | None = None) -> dict:
    """regions: {direction: {"frame": [class, text], "regions": [{"box": [x, y, w, h], "material": "steel"|..., "basis": "..."}]}} (authored outside the repository)."""
    directions = directions or DIRECTIONS
    cfg = seeds["sc005"]
    dirs = [d for d in directions if d in regions]
    codes = set_codes(cfg["seed"], salt, "sc005", dirs)
    key = {"schema": 1, "series": "sc005", "required": cfg["required"], "prompts": cfg["prompts"], "sets": {}}
    for d in dirs:
        geo = directions[d]
        spec = regions[d]
        cls, text = spec["frame"]
        frame = neutralise(ev.cell(d, geo, cls, text, "dense")[0])
        regs = list(spec["regions"])
        if len(regs) != cfg["prompts"]:
            raise SystemExit(f"{d}: {len(regs)} regions, {cfg['prompts']} prompts needed")
        rng = rng_for(cfg["seed"], salt, f"sc005-{d}")
        rng.shuffle(regs)
        folder = out_dir / "sc005" / codes[d]
        rows = []
        for n, r in enumerate(regs, start=1):
            x, y, w, h = r["box"]
            zoom_scale = max(2, min(6, 360 // max(w, h)))
            zoom = frame.crop((x, y, x + w, y + h)).resize((w * zoom_scale, h * zoom_scale), Image.NEAREST)
            thumb_scale = 0.3
            thumb = frame.resize((round(frame.width * thumb_scale), round(frame.height * thumb_scale)), Image.BILINEAR)
            tdraw = ImageDraw.Draw(thumb)
            tb = (x * thumb_scale, y * thumb_scale, (x + w) * thumb_scale, (y + h) * thumb_scale)
            tdraw.rectangle(tb, outline=(255, 255, 255), width=3)
            tdraw.rectangle((tb[0] + 3, tb[1] + 3, tb[2] - 3, tb[3] - 3), outline=(0, 0, 0), width=2) if (tb[2] - tb[0]) > 12 and (tb[3] - tb[1]) > 12 else None
            canvas = Image.new("RGB", (max(zoom.width, 360) + thumb.width + 36, max(zoom.height, thumb.height) + 30), fr.BACKGROUND)
            canvas.paste(zoom, (12, 18))
            canvas.paste(thumb, (max(zoom.width, 360) + 24, 18))
            ImageDraw.Draw(canvas).text((12, 2), f"prompt {n}: zoom of the marked region (left), where it sits in the frame (right)", fill=(255, 255, 255), font=fr._font(14))
            save_png(canvas, folder / f"prompt_{n:02d}.png")
            rows.append({"number": n, "box": r["box"], "material": r["material"], "basis": r.get("basis", "")})
        key["sets"][codes[d]] = {"direction": d, "frame": [cls, text], "prompts": rows}
        (folder / "TASK.md").write_text(SC005_TASK.replace("__CODE__", codes[d]).replace("__N__", str(len(rows))), encoding="utf-8", newline="\n")
        (folder / "ANSWER-TEMPLATE.md").write_text(answer_template_sc005(codes[d], len(rows)), encoding="utf-8", newline="\n")
    keys["sc005-key.json"] = key
    return {"codes": sorted(codes.values()), "prompts": cfg["prompts"]}


def answer_template_sc005(code: str, n: int) -> str:
    rows = "\n".join(f"| {i} |  |  |" for i in range(1, n + 1))
    return f"# Answer, material set {code}\n\n## {code}\n\n| prompt | material | certainty and deciding cue |\n|---|---|---|\n{rows}\n"


# --- text of the task files --------------------------------------------------------------------------------------------

VOCAB_TYPES = """| Machine type | What it does in the game |
|---|---|
| `miner` | extracts iron ore from the ground |
| `smelter` | melts iron ore into iron bars |
| `press` | presses iron bars into iron plates |
| `assembler` | assembles iron plates into iron gears |"""

SC003_TASK = """# Task: silhouette naming, set __CODE__

You are an independent reviewer. You were not involved in making any of this art. Open only the files in this folder: `sheet_1.png` to `sheet___SHEETS__.png` and this task. No answer key exists in this folder; do not look for one, and do not read any other folder.

## What you see

__SHEETS__ sheets show __N__ numbered black-on-white silhouettes (10 per sheet, tiles numbered 1 to __N__ across the sheets) of industrial machines from a factory game, at the scale they have on a phone screen in portrait. Each tile is the outline of one machine, rendered solid black. Small fragments of a neighbouring machine may touch the tile border; name the machine that fills the centre of the tile.

## What to do

Name every tile with exactly one machine type from this list:

__VOCAB__

You have no pictures of the machines in colour, only what the game does. Decide from shape: mass, height, projections, openings, stacks, arms, bases. Do not use the tile position, the sheet or the number to guess (the order is random); every type occurs several times.

Fill in `ANSWER-TEMPLATE.md` (copy it to a new file `answer.md` in this folder, or return the completed text in your reply). One row per tile: the number, the machine type, and your certainty (`sure` or `unsure`) with the shape feature that decided it. List the pairs of tiles you could not separate with confidence at the end.
""".replace("__VOCAB__", VOCAB_TYPES)

SC003_REF_TASK = """# Task: silhouette naming with a labelled reference sheet, set __CODE__

You are an independent reviewer. You were not involved in making any of this art. Open only the files in this folder: `reference.png`, `sheet_1.png` to `sheet___SHEETS__.png` and this task. No answer key exists in this folder; do not search for one, and do not read any other folder.

## What you see

`reference.png` is a labelled reference sheet: one row per machine type (`miner`, `smelter`, `press`, `assembler`), each row showing two example silhouettes of that type, black on white, drawn from the same machines and at the same scale as the numbered tiles. The __SHEETS__ sheets `sheet_1.png` to `sheet___SHEETS__.png` show __N__ numbered black-on-white silhouettes (10 per sheet, tiles numbered 1 to __N__ across the sheets) of industrial machines from a factory game, at the scale they have on a phone screen in portrait. Small fragments of a neighbouring machine may touch a tile border; name the machine that fills the centre of the tile.

## What to do

Name every numbered tile with exactly one machine type from this list, using the reference sheet:

__VOCAB__

The reference sheet shows what each type looks like in this set. A numbered tile may be a different example of a type than the two on the sheet (a different size or build stage), so match overall mass, height, projections, openings, stacks, arms and bases, not exact pixels. Do not use the tile position, the sheet or the number to guess (the order is random); every type occurs several times.

Fill in `ANSWER-TEMPLATE.md` (copy it to a new file `answer.md` in this folder, or return the completed text in your reply). One row per tile: the number, the machine type, and your certainty (`sure` or `unsure`) with the shape feature that decided it. List the pairs of tiles you could not separate with confidence at the end, and any reference rows you found hard to tell apart.
""".replace("__VOCAB__", VOCAB_TYPES)

STATE_VOCAB = """| Field | Allowed names |
|---|---|
| Machine type | `miner`, `smelter`, `press`, `assembler` (see the list above) |
| State | `running`, `waiting`, `missing input`, `storage full`, `paused`, `inactive` |

A running machine shows no state cue by design: a machine with no cue is `running`. The other states are shown by a small badge or by the machine's own appearance. You are not told what each cue looks like; decide from shape and brightness first and say when a name rests on a guess about what a glyph means."""

SC008_TASK = """# Task: machine state naming, set __CODE__

You are an independent reviewer. You were not involved in making any of this art. Open only the files in this folder: `tiles_grayscale.png`, `tiles_deuteranopia.png`, `tiles_protanopia.png`, `tiles_tritanopia.png`, `frame_01.png` to `frame___FRAMES2__.png` and this task. No answer key exists in this folder; do not look for one, and do not read any other folder.

The images are deliberately grayscale or colour-vision simulated (deuteranopia, protanopia, tritanopia). Name only what you can see in each image.

## Series 1: tile sheets

Each `tiles_<filter>.png` is a grid of __TILES__ numbered tiles. Each tile is a crop of a factory game screen, centred on one machine (two small ticks under the number chip mark the centre). Neighbouring machines may be partly visible; name the machine under the ticks. **The tile order differs on every sheet**; name each sheet on its own and do not carry numbers over. Name, for every tile, the machine type and its state:

__VOCAB__

__STATE_VOCAB__

## Series 2: whole frames

Each `frame_NN.png` is a whole game screen in portrait. The machines stand in a grid of 4 rows of 3 machines; count rows from the top (1 to 4) and columns from the left (1 to 3) among those 12 machines. Other objects at the edges (a store, plates, the heads-up display) are not machines in the grid. For each frame, list every machine in the grid that is NOT running, with its row, column and state. If every machine in a frame is running, say `none`. Judge every frame on its own; if you recognise a factory from another image, still report only what you can see in this frame.

## Answer

Copy `ANSWER-TEMPLATE.md` to a new file `answer.md` in this folder (or return the completed text in your reply). Use the headings and table columns exactly as in the template: one table per tile sheet and one table for the frames. Give a certainty (`sure` or `unsure`) and the deciding visual cue (shape, glyph, brightness, position) for each row. At the end list the hard tile pairs you could not separate with confidence, and any state name that rests on a guess about what a glyph means.
""".replace("__VOCAB__", VOCAB_TYPES).replace("__STATE_VOCAB__", STATE_VOCAB)

SC005_TASK = """# Task: material prompts, set __CODE__

You are an independent reviewer. You were not involved in making any of this art. Open only the files in this folder: `prompt_01.png` to `prompt___N__.png` and this task. No answer key exists in this folder; do not look for one, and do not read any other folder.

## What you see

Each prompt image shows a screen of an industrial factory game. On the left is a magnified crop of one region of the screen; on the right is the whole screen, small, with the same region marked by a white and black rectangle. The prompts are in random order.

## What to do

For each prompt, name the material that the marked region shows, as a physical surface, with exactly one name from this list:

| Name | Meaning |
|---|---|
| `steel` | |
| `copper` | |
| `concrete` | |
| `iron` | |
| `other` | none of the four; say what you see |

Decide from colour, value structure, edges, wear and texture. Say when two names seem equally likely, and which cue makes you pick one. Do not guess from where the region sits in the factory.

## Answer

Copy `ANSWER-TEMPLATE.md` to a new file `answer.md` in this folder (or return the completed text in your reply): one row per prompt with the material name and your certainty (`sure` or `unsure`) with the deciding cue. At the end list any prompt where you could not separate two of the names.
"""


# --- leak scan ---------------------------------------------------------------------------------------------------------

def leak_scan(out_dir: Path, directions=("F006",)) -> list[str]:
    """Problems that would name a direction or an answer: file names containing a forbidden part, PNG text chunks, key files, task text naming a direction."""
    problems = []
    for p in sorted(Path(out_dir).rglob("*")):
        if p.is_dir():
            continue
        rel = p.relative_to(out_dir).as_posix().lower()
        if p.name == "seeds.json":
            continue
        for part in FORBIDDEN_NAME_PARTS:
            if part in p.name.lower() and p.name.lower() not in ("trial.html", "trials.json"):
                problems.append(f"{rel}: file name contains '{part}'")
        if p.suffix.lower() == ".png":
            with Image.open(p) as im:
                if im.info:
                    problems.append(f"{rel}: PNG carries metadata {sorted(im.info)}")
        elif p.suffix.lower() in (".md", ".html", ".json"):
            text = p.read_text(encoding="utf-8").lower()
            if "set_codes" in text or '"direction"' in text or "geometry" in text and p.name != "trials.json":
                problems.append(f"{rel}: text names a direction or geometry")
            for word in ("f006", "look a", "look b", "look c", "direction a", "direction b", "direction c", "proposed geometry"):
                if word in text and p.name not in ("README.md", "NAMER-PLAN.md"):
                    problems.append(f"{rel}: text contains '{word}'")
    return problems


# --- scoring -----------------------------------------------------------------------------------------------------------

def _cells(line: str) -> list[str]:
    return [c.strip() for c in line.strip().strip("|").split("|")]


def parse_tables(text: str) -> dict[str, list[list[str]]]:
    """Rows of every table, grouped under the preceding `## <heading>` (a row is a line of `|` cells whose first cell is not a header or separator)."""
    out: dict[str, list[list[str]]] = {}
    current = None
    for line in text.splitlines():
        if line.startswith("## "):
            current = line[3:].strip()
            out[current] = []
        elif current is not None and line.startswith("|"):
            cells = _cells(line)
            if cells and cells[0] and not set(cells[0]) <= set("-: ") and not cells[0].lower().startswith(("number", "prompt", "frame")):
                out[current].append(cells)
    return out


def norm_machine(text: str) -> str:
    low = text.lower()
    return next((m for m in MACHINES if m in low), "")


def norm_state(text: str) -> str:
    low = text.lower().strip().replace("`", "")
    for word in sorted(STATE_WORDS, key=len, reverse=True):
        if word in low:
            return STATE_WORDS[word]
    return ""


def norm_material(text: str) -> str:
    low = text.lower()
    return next((m for m in MATERIALS if m in low), "other" if "other" in low else "")


def score_sc003(key: dict, text: str) -> dict:
    """Per set: named type per tile against the key; per type correct/total; pass when every type reaches `required` of `perType`."""
    tables = parse_tables(text)
    result = {"sets": {}, "required": key["required"]}
    for code, s in key["sets"].items():
        rows = {int(r[0]): norm_machine(r[1]) for r in tables.get(code, []) if r[0].isdigit() and len(r) >= 2}
        per = {m: {"correct": 0, "total": 0, "confusions": []} for m in MACHINES}
        for t in s["tiles"]:
            got = rows.get(t["number"])
            per[t["machine"]]["total"] += 1
            if got == t["machine"]:
                per[t["machine"]]["correct"] += 1
            else:
                per[t["machine"]]["confusions"].append({"tile": t["number"], "named": got})
        result["sets"][code] = {"direction": s["direction"], "perType": per,
                                "pass": all(v["correct"] >= key["required"] for v in per.values()) and len(rows) == len(s["tiles"])}
    return result


def score_sc005(key: dict, text: str) -> dict:
    tables = parse_tables(text)
    result = {"sets": {}, "required": key["required"]}
    for code, s in key["sets"].items():
        rows = {int(r[0]): norm_material(r[1]) for r in tables.get(code, []) if r[0].isdigit() and len(r) >= 2}
        wrong = [{"prompt": p["number"], "named": rows.get(p["number"]), "key": p["material"]} for p in s["prompts"] if rows.get(p["number"]) != p["material"]]
        correct = len(s["prompts"]) - len(wrong)
        result["sets"][code] = {"direction": s["direction"], "correct": correct, "prompts": len(s["prompts"]), "confusions": wrong,
                                "pass": correct >= key["required"] and len(rows) == len(s["prompts"])}
    return result


def score_sc008(key: dict, text: str) -> dict:
    """Tile state and machine type per filter and per state; frame series set-equality of (row, column, state). The F006 arm is the same-method control: for every
    direction the per-state rate (all filters pooled and per filter) is compared with the F006 arm and with the recorded F006 SC-005 rate (1.0 on 22/22)."""
    tables = parse_tables(text)
    result = {"sets": {}}
    for code, s in key["sets"].items():
        per_state: dict[str, dict] = {st: {"correct": 0, "total": 0} for st in STATES}
        per_filter: dict[str, dict] = {}
        type_ok = type_total = 0
        confusions = []
        for mode, cells in s["tileFilters"].items():
            rows = {int(r[0]): r for r in tables.get(f"{code} / {mode}", []) if r[0].isdigit() and len(r) >= 3}
            pf = per_filter[mode] = {st: {"correct": 0, "total": 0} for st in STATES}
            for c in cells:
                got = rows.get(c["number"])
                named_state = norm_state(got[2]) if got else ""
                named_machine = norm_machine(got[1]) if got else ""
                for bucket in (per_state, pf):
                    bucket[c["state"]]["total"] += 1
                    bucket[c["state"]]["correct"] += named_state == c["state"]
                type_total += 1
                type_ok += named_machine == c["machine"]
                if named_state != c["state"]:
                    confusions.append({"filter": mode, "tile": c["number"], "named": named_state or None, "key": c["state"], "frame": c["frame"]})
        frames = {}
        frame_rows: dict[int, set] = {}
        for r in tables.get(f"{code} / frames", []):
            if not r[0].isdigit():
                continue
            n = int(r[0])
            frame_rows.setdefault(n, set())
            if len(r) >= 4 and r[1].strip().isdigit() and r[2].strip().isdigit():
                frame_rows[n].add((int(r[1]), int(r[2]), norm_state(r[3])))
        for n, f in s["frames"].items():
            expect = {(x["row"], x["column"], x["state"]) for x in f["stopped"]}
            got = frame_rows.get(int(n))
            frames[n] = {"fixture": f["fixture"], "filter": f["filter"], "correct": got == expect, "named": sorted(got) if got is not None else None, "key": sorted(expect)}
        result["sets"][code] = {"direction": s["direction"], "perState": per_state, "perFilter": per_filter, "machineType": {"correct": type_ok, "total": type_total},
                                "tileConfusions": confusions, "frames": frames, "framesCorrect": sum(f["correct"] for f in frames.values()), "framesTotal": len(frames)}
    f006 = next((v for v in result["sets"].values() if v["direction"] == "F006"), None)
    for v in result["sets"].values():
        v["noStateBelowF006"] = {}
        for st in STATES:
            tot = v["perState"][st]["total"]
            if tot == 0:
                v["noStateBelowF006"][st] = None  # state absent from the T629 fixtures: not measurable
                continue
            rate = v["perState"][st]["correct"] / tot
            base_arm = (f006["perState"][st]["correct"] / f006["perState"][st]["total"]) if f006 and f006["perState"][st]["total"] else None
            baseline = key["f006Baseline"].get(st)
            floors = [x for x in (base_arm, baseline) if x is not None]
            v["noStateBelowF006"][st] = {"rate": round(rate, 4), "f006Arm": base_arm, "f006Recorded": baseline, "ok": all(rate >= f for f in floors)}
        v["pass"] = all(x is None or x["ok"] for x in v["noStateBelowF006"].values()) and v["framesCorrect"] == v["framesTotal"]
    return result


# --- phase 2: defects, supplements, free-form answer parsing and exclusion-aware scoring --------------------------------

SC003_SUPP_TASK = """# Task: silhouette naming, set __CODE__

You are an independent reviewer. You were not involved in making any of this art. Open only the files in this folder: `sheet_1.png` and this task. No answer key exists in this folder; do not look for one, and do not read any other folder.

## What you see

`sheet_1.png` shows __N__ numbered black-on-white silhouettes of industrial machines from a factory game, at the scale they have on a phone screen in portrait. Each tile is the outline of one machine, rendered solid black. Small fragments of a neighbouring machine may touch the tile border; name the machine that fills the centre of the tile. Machine types may repeat, and a type may be missing.

## What to do

Name every tile with exactly one machine type from this list:

__VOCAB__

You have no pictures of the machines in colour, only what the game does. Decide from shape. Fill in `ANSWER-TEMPLATE.md` (copy it to `answer.md`, or return the completed text in your reply): the number, the machine type, certainty (`sure` or `unsure`) and the deciding shape feature.
""".replace("__VOCAB__", VOCAB_TYPES)

SC008_SUPP_TASK = """# Task: machine state naming, set __CODE__

You are an independent reviewer. You were not involved in making any of this art. Open only the files in this folder: `tiles_grayscale.png`, `tiles_deuteranopia.png`, `tiles_protanopia.png`, `tiles_tritanopia.png` and this task. No answer key exists in this folder; do not look for one, and do not read any other folder.

The images are deliberately grayscale or colour-vision simulated (deuteranopia, protanopia, tritanopia). Name only what you can see.

Each `tiles_<filter>.png` is a grid of __TILES__ numbered tiles. Each tile is a crop of a factory game screen, centred on one machine (two small ticks under the number chip mark the centre). Neighbouring machines may be partly visible; name the machine under the ticks. **The tile order differs on every sheet**; name each sheet on its own. Name, for every tile, the machine type and its state:

__VOCAB__

__STATE_VOCAB__

Copy `ANSWER-TEMPLATE.md` to `answer.md` (or return the completed text in your reply), one table per sheet exactly as in the template, with certainty (`sure` or `unsure`) and the deciding cue for each row.
""".replace("__VOCAB__", VOCAB_TYPES).replace("__STATE_VOCAB__", STATE_VOCAB)


def sc003_defect_tiles(ev: Evidence, set_key: dict) -> list[int]:
    pool = {(c["stem"], c["slot"]): c for c in silhouette_pool(ev, set_key["direction"], set_key["geometry"])}
    return [t["number"] for t in set_key["tiles"] if pool[(t["source"], t["slot"])]["defect"]]


def sc008_defect_tiles(ev: Evidence, set_key: dict) -> dict[str, list[int]]:
    d, g = set_key["direction"], set_key["geometry"]
    cache: dict[tuple, float] = {}
    out = {}
    for mode, cells in set_key["tileFilters"].items():
        bad = []
        for c in cells:
            k = (c["frame"], c["slot"])
            if k not in cache:
                cache[k] = tile_coverage(ev, d, g, c["frame"], c["slot"])
            if cache[k] > MAX_TILE_COVERAGE:
                bad.append(c["number"])
        out[mode] = bad
    return out


def build_supp_sc003(ev: Evidence, out_dir: Path, orig_key: dict, seeds: dict, salt: str, orig_codes: list[str], tag: str = "supp1") -> dict:
    cfg = seeds["sc003"]
    codes = set_codes(cfg["seed"], salt, f"sc003-{tag}", orig_codes)
    key = {"schema": 1, "series": "sc003-supp", "required": cfg["required"], "sets": {}}
    for oc in orig_codes:
        s = orig_key["sets"][oc]
        bad = sc003_defect_tiles(ev, s)
        need = {m: sum(1 for t in s["tiles"] if t["number"] in bad and t["machine"] == m) for m in MACHINES}
        used = {(t["source"], t["slot"]) for t in s["tiles"]}
        rng = rng_for(cfg["seed"], salt, f"sc003-{tag}-{oc}")
        picked = pick_silhouettes(silhouette_pool(ev, s["direction"], s["geometry"]), need, rng, used)
        flat = [dict(c, machine=m) for m, lst in picked.items() for c in lst]
        if not flat:
            continue  # nothing defective in this set: no supplement
        rng.shuffle(flat)
        tw, th = max(c["silhouette"].width for c in flat) + 24, max(c["silhouette"].height for c in flat) + 24
        gap, header = 8, 22
        cols = min(TILE_COLS_SC003, len(flat))
        rows = -(-len(flat) // cols)
        sheet = Image.new("RGB", (cols * (tw + gap) + gap, rows * (th + header + gap) + gap), (200, 200, 200))
        draw = ImageDraw.Draw(sheet)
        for i, c in enumerate(flat):
            x, y = gap + (i % cols) * (tw + gap), gap + (i // cols) * (th + header + gap)
            tile = Image.new("RGB", (tw, th), (255, 255, 255))
            tile.paste((0, 0, 0), ((tw - c["silhouette"].width) // 2, (th - c["silhouette"].height) // 2), c["silhouette"])
            sheet.paste(tile, (x, y + header))
            draw.rectangle([x, y, x + 34, y + header - 2], fill=(0, 0, 0))
            draw.text((x + 4, y + 2), str(i + 1), fill=(255, 255, 255), font=fr._font(17))
        folder = out_dir / "sc003" / codes[oc]
        save_png(sheet, folder / "sheet_1.png")
        key["sets"][codes[oc]] = {"direction": s["direction"], "geometry": s["geometry"], "replaces": oc, "replacesTiles": bad,
                                  "tiles": [{"number": n + 1, "machine": c["machine"], "source": c["stem"], "slot": c["slot"], "neighbourBleed": round(c["share"], 4),
                                             "duplicateSilhouette": c["duplicate"]} for n, c in enumerate(flat)]}
        (folder / "TASK.md").write_text(SC003_SUPP_TASK.replace("__CODE__", codes[oc]).replace("__N__", str(len(flat))), encoding="utf-8", newline="\n")
        (folder / "ANSWER-TEMPLATE.md").write_text(answer_template_sc003(codes[oc], len(flat)), encoding="utf-8", newline="\n")
    return key


def build_supp_sc008(ev: Evidence, out_dir: Path, orig_key: dict, seeds: dict, salt: str, orig_codes: list[str], tag: str = "supp1") -> dict:
    cfg = seeds["sc008"]
    codes = set_codes(cfg["seed"], salt, f"sc008-{tag}", orig_codes)
    key = {"schema": 1, "series": "sc008-supp", "sets": {}, "f006Baseline": orig_key["f006Baseline"]}
    for oc in orig_codes:
        s = orig_key["sets"][oc]
        bad = sc008_defect_tiles(ev, s)
        need = {st: 0 for st in SC008_QUOTA}
        for mode, nums in bad.items():  # one tile set serves all four filters: the per-state maximum over the filters
            cells = {c["number"]: c for c in s["tileFilters"][mode]}
            counts = {st: sum(1 for n in nums if cells[n]["state"] == st) for st in SC008_QUOTA}
            need = {st: max(need[st], counts[st]) for st in need}
        used = {(c["frame"], c["slot"]) for c in s["tileFilters"]["grayscale"]}
        rng = rng_for(cfg["seed"], salt, f"sc008-{tag}-{oc}")
        if not any(need.values()):
            continue
        picked = pick_tiles(tile_universe(ev, s["direction"], s["geometry"]), need, rng, used)
        rendered = [render_tile(t) for t in picked]
        folder = out_dir / "sc008" / codes[oc]
        entry = {"direction": s["direction"], "geometry": s["geometry"], "replaces": oc, "replacesTiles": bad, "tileFilters": {}, "frames": {}}
        for mode in FILTERS:
            order = list(range(len(picked)))
            rng_for(cfg["seed"], salt, f"sc008-{tag}-{oc}-{mode}").shuffle(order)
            save_png(sheet_with_numbers(rendered, order, mode), folder / f"tiles_{mode}.png")
            entry["tileFilters"][mode] = [{"number": n + 1, "machine": picked[i]["machine"], "state": picked[i]["state"], "frame": picked[i]["frame"], "slot": picked[i]["slot"],
                                           "keptStopped": picked[i].get("keptStopped", False)} for n, i in enumerate(order)]
        key["sets"][codes[oc]] = entry
        (folder / "TASK.md").write_text(SC008_SUPP_TASK.replace("__CODE__", codes[oc]).replace("__TILES__", str(len(picked))), encoding="utf-8", newline="\n")
        (folder / "ANSWER-TEMPLATE.md").write_text(answer_template_sc008(codes[oc], len(picked), 0).split(f"## {codes[oc]} / frames")[0], encoding="utf-8", newline="\n")
    return key


def _rows(text: str) -> list[tuple[str, list[str]]]:
    """(lower-case heading, cells) for every table row whose first cell is a number (leading zeros and a `#` allowed)."""
    out, heading = [], ""
    for line in text.splitlines():
        if line.lstrip().startswith("#") and not line.startswith("|"):
            heading = line.strip().lower()
        elif line.startswith("|"):
            cells = _cells(line)
            if cells and cells[0].strip("# ").isdigit():
                out.append((heading, cells))
    return out


def parse_sc003_free(text: str) -> dict[int, str]:
    return {int(c[0].strip("# ")): norm_machine(c[1]) for _, c in _rows(text) if len(c) >= 2}


FRAME_ENTRY = re.compile(r"R(\d)\s*C(\d)\s*[:\-]?\s*([A-Za-z -]+?)(?=[;,.(]|$)")


def parse_sc008_free(text: str) -> dict:
    tiles: dict[str, dict[int, tuple[str, str]]] = {m: {} for m in FILTERS}
    frames: dict[int, set] = {}
    refs: dict[int, int] = {}
    for heading, c in _rows(text):
        n = int(c[0].strip("# "))
        if "frame" in heading:
            frames.setdefault(n, set())
            if len(c) >= 4 and c[1].strip().isdigit() and c[2].strip().isdigit():
                frames[n].add((int(c[1]), int(c[2]), norm_state(c[3])))
            elif len(c) >= 2:
                cell = c[1]
                low = cell.lower()
                found = FRAME_ENTRY.findall(cell)
                if found:
                    frames[n] |= {(int(r), int(k), norm_state(st)) for r, k, st in found}
                elif ("same" in low or "identical" in low) and re.search(r"frame\s*0*(\d+)", low):
                    refs[n] = int(re.search(r"frame\s*0*(\d+)", low).group(1))
        else:
            for mode in FILTERS:
                if mode in heading and len(c) >= 3:
                    tiles[mode][n] = (norm_machine(c[1]), norm_state(c[2]))
    for n, r in refs.items():
        frames[n] = set(frames.get(r, set()))
    return {"tiles": tiles, "frames": frames}


def parse_sc005_free(text: str) -> dict[int, str]:
    return {int(c[0].strip("# ")): norm_material(c[1]) for _, c in _rows(text) if len(c) >= 2}


def _upgrade(ev: Evidence, frame: str, slot: int) -> bool:
    kind = frame.rsplit("-", 1)[1]
    return bool(ev.slots("dense" if kind == "onestopped" else kind)[slot].get("upgrade"))


def score_sc003_ex(key: dict, answers: dict[str, dict[int, str]], defects: dict[str, list[int]], supp_key: dict | None = None, supp_answers: dict | None = None,
                   threshold: float = 0.9) -> dict:
    """Per original set: defective tiles are listed and never counted; the replacement tiles of the supplement (if any) are added. Pass: every type reaches `threshold` of its
    valid tiles (a recorded deviation from 9/10 where tiles were excluded)."""
    out = {}
    for code, s in key["sets"].items():
        per = {m: {"correct": 0, "valid": 0, "confusions": []} for m in MACHINES}
        bad = set(defects.get(code, []))
        for t in s["tiles"]:
            if t["number"] in bad:
                continue
            got = answers[code].get(t["number"])
            per[t["machine"]]["valid"] += 1
            if got == t["machine"]:
                per[t["machine"]]["correct"] += 1
            else:
                per[t["machine"]]["confusions"].append({"tile": t["number"], "named": got})
        for sc, ss in ((supp_key or {}).get("sets", {})).items():
            if ss["replaces"] != code:
                continue
            for t in ss["tiles"]:
                got = (supp_answers or {}).get(sc, {}).get(t["number"])
                per[t["machine"]]["valid"] += 1
                if got == t["machine"]:
                    per[t["machine"]]["correct"] += 1
                else:
                    per[t["machine"]]["confusions"].append({"supplementTile": t["number"], "named": got})
        out[code] = {"direction": s["direction"], "excludedDefectTiles": sorted(bad), "perType": per,
                     "pass": all(v["valid"] > 0 and v["correct"] / v["valid"] >= threshold for v in per.values())}
    return out


def score_sc008_ex(ev: Evidence, key: dict, parsed: dict[str, dict], defects: dict[str, dict[str, list[int]]], supp_key: dict | None = None,
                   supp_parsed: dict | None = None) -> dict:
    """State naming with packet defects excluded and the upgrade chevron treated as a cue, not a state (F006 rule): a tile or frame row on an upgrade slot that is named
    waiting or storage full is reported as a chevron confusion and never counted for or against the state. Everything else is scored strictly."""
    result: dict = {}
    for code, s in key["sets"].items():
        per_state = {st: {"correct": 0, "valid": 0} for st in STATES}
        confusions, chevron, excluded = [], [], {}
        machine_ok = machine_total = 0

        def tally(mode, cell, named, src):
            nonlocal machine_ok, machine_total
            machine_total += 1
            machine_ok += named[0] == cell["machine"]
            if _upgrade(ev, cell["frame"], cell["slot"]) and cell["state"] == "running" and named[1] != "running":
                chevron.append({"set": src, "filter": mode, "tile": cell["number"], "named": named[1]})
                return
            per_state[cell["state"]]["valid"] += 1
            if named[1] == cell["state"]:
                per_state[cell["state"]]["correct"] += 1
            else:
                confusions.append({"set": src, "filter": mode, "tile": cell["number"], "named": named[1] or None, "key": cell["state"], "frame": cell["frame"]})

        for mode, cells in s["tileFilters"].items():
            bad = set(defects.get(code, {}).get(mode, []))
            excluded[mode] = sorted(bad)
            for cell in cells:
                if cell["number"] in bad:
                    continue
                tally(mode, cell, parsed[code]["tiles"][mode].get(cell["number"], ("", "")), code)
        for sc, ss in ((supp_key or {}).get("sets", {})).items():
            if ss["replaces"] != code:
                continue
            for mode, cells in ss["tileFilters"].items():
                for cell in cells:
                    tally(mode, cell, (supp_parsed or {}).get(sc, {"tiles": {m: {} for m in FILTERS}})["tiles"][mode].get(cell["number"], ("", "")), sc)
        frames, frame_chevron = {}, []
        for n, f in s["frames"].items():
            skip = {(1, 3), (3, 2)}  # the upgrade slots of the dense fixture (row, column)
            got_all = parsed[code]["frames"].get(int(n))
            got = None if got_all is None else {x for x in got_all if (x[0], x[1]) not in skip}
            if got_all is not None:
                frame_chevron += [{"frame": int(n), "row": x[0], "column": x[1], "named": x[2]} for x in sorted(got_all) if (x[0], x[1]) in skip]
            expect = {(x["row"], x["column"], x["state"]) for x in f["stopped"]}
            frames[n] = {"fixture": f["fixture"], "filter": f["filter"], "correct": got == expect, "named": None if got is None else sorted(got), "key": sorted(expect)}
        result[code] = {"direction": s["direction"], "perState": per_state, "machineType": {"correct": machine_ok, "total": machine_total}, "excludedDefectTiles": excluded,
                        "stateConfusions": confusions, "chevronConfusions": chevron, "chevronNamedOnFrames": frame_chevron, "frames": frames,
                        "framesCorrect": sum(f["correct"] for f in frames.values()), "framesTotal": len(frames)}
    f006 = next((v for v in result.values() if v["direction"] == "F006"), None)
    for v in result.values():
        v["vsF006"] = {}
        for st in STATES:
            tot = v["perState"][st]["valid"]
            if tot == 0:
                v["vsF006"][st] = None
                continue
            rate = v["perState"][st]["correct"] / tot
            arm = (f006["perState"][st]["correct"] / f006["perState"][st]["valid"]) if f006 and f006["perState"][st]["valid"] else None
            rec = key["f006Baseline"].get(st)
            v["vsF006"][st] = {"rate": round(rate, 4), "valid": tot, "f006Arm": None if arm is None else round(arm, 4), "f006Recorded": rec,
                               "ok": all(rate >= x for x in (arm, rec) if x is not None)}
    return result


def score_sc005_ex(key: dict, answers: dict[str, dict[int, str]], threshold: float = 0.8) -> dict:
    out = {}
    for code, s in key["sets"].items():
        valid = [p for p in s["prompts"] if not p.get("exclude")]
        wrong = [{"prompt": p["number"], "named": answers[code].get(p["number"]), "key": p["material"]} for p in valid if answers[code].get(p["number"]) != p["material"]]
        per: dict[str, dict] = {}
        for p in valid:
            per.setdefault(p["material"], {"correct": 0, "valid": 0})
            per[p["material"]]["valid"] += 1
            per[p["material"]]["correct"] += answers[code].get(p["number"]) == p["material"]
        out[code] = {"direction": s["direction"], "valid": len(valid), "correct": len(valid) - len(wrong), "excluded": [{"prompt": p["number"], "reason": p.get("exclude_reason", "")} for p in s["prompts"] if p.get("exclude")],
                     "confusions": wrong, "perMaterial": per, "pass": bool(valid) and (len(valid) - len(wrong)) / len(valid) >= threshold}
    return out


def score_all(evidence: Path, keys_dir: Path, results_dir: Path) -> dict:
    ev = Evidence(evidence)
    read = lambda name: (results_dir / name).read_text(encoding="utf-8")  # noqa: E731
    out: dict = {}
    k3 = json.loads((keys_dir / "sc003-key.json").read_text(encoding="utf-8"))
    sk3 = json.loads((keys_dir / "sc003-supp-key.json").read_text(encoding="utf-8")) if (keys_dir / "sc003-supp-key.json").exists() else None
    ans3 = {c: parse_sc003_free(read(f"sc003-{c}.md")) for c in k3["sets"]}
    sans3 = {c: parse_sc003_free(read(f"sc003-{c}.md")) for c in (sk3 or {}).get("sets", {}) if (results_dir / f"sc003-{c}.md").exists()}
    out["sc003"] = score_sc003_ex(k3, ans3, {c: sc003_defect_tiles(ev, s) for c, s in k3["sets"].items()}, sk3, sans3)
    k8 = json.loads((keys_dir / "sc008-key.json").read_text(encoding="utf-8"))
    sk8 = json.loads((keys_dir / "sc008-supp-key.json").read_text(encoding="utf-8")) if (keys_dir / "sc008-supp-key.json").exists() else None
    p8 = {c: parse_sc008_free(read(f"sc008-{c}.md")) for c in k8["sets"]}
    sp8 = {c: parse_sc008_free(read(f"sc008-{c}.md")) for c in (sk8 or {}).get("sets", {}) if (results_dir / f"sc008-{c}.md").exists()}
    out["sc008"] = score_sc008_ex(ev, k8, p8, {c: sc008_defect_tiles(ev, s) for c, s in k8["sets"].items()}, sk8, sp8)
    k5 = json.loads((keys_dir / "sc005-key.json").read_text(encoding="utf-8"))
    out["sc005"] = score_sc005_ex(k5, {c: parse_sc005_free(read(f"sc005-{c}.md")) for c in k5["sets"]})
    return out


# --- CLI ---------------------------------------------------------------------------------------------------------------

def need_outside(*paths: Path) -> None:
    for p in paths:
        if inside_repo(p):
            raise SystemExit(f"{p} lies inside the repository; answer keys must stay outside it until scoring is finished")


def build_all(evidence: Path, out_dir: Path, keys_dir: Path, regions: dict | None, profile: str = "t630") -> dict:
    need_outside(keys_dir)
    prof = PROFILES[profile]
    ev = Evidence(evidence)
    seeds = load_seeds(HERE / prof["seeds"])
    keys_dir.mkdir(parents=True, exist_ok=True)
    salt_path = keys_dir / "salt.txt"
    if not salt_path.exists():
        salt_path.write_text(secrets.token_hex(16) + "\n", encoding="utf-8")
    salt = salt_path.read_text(encoding="utf-8").strip()
    keys: dict[str, dict] = {}
    summary = {"sc003": build_sc003(ev, out_dir, keys, seeds, salt, prof["directions"], prof["reference"]),
               "sc008": build_sc008(ev, out_dir, keys, seeds, salt, prof["directions"], prof["quota"], prof["states"])}
    if regions:
        summary["sc005"] = build_sc005(ev, out_dir, keys, seeds, salt, regions, prof["directions"])
    for name, data in keys.items():
        write_json(keys_dir / name, data)
    problems = leak_scan(out_dir)
    if problems:
        raise SystemExit("leak scan failed:\n" + "\n".join(problems))
    summary["leakScan"] = "clean"
    return summary


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("build", help="answer-free packets into --out, keys and salt into --keys (outside the repository)")
    b.add_argument("--evidence", type=Path, required=True)
    b.add_argument("--out", type=Path, required=True)
    b.add_argument("--keys", type=Path, required=True)
    b.add_argument("--regions", type=Path, default=None, help="SC-005 region file (holds the material answers; keep it outside the repository)")
    b.add_argument("--profile", choices=sorted(PROFILES), default="t630", help="t630: looks F006, A, B, C; r1: F006 control and look C of comparison-r1 (reference-sheet SC-003, waiting and inactive tiles)")
    for name in ("score-sc003", "score-sc005", "score-sc008"):
        s = sub.add_parser(name)
        s.add_argument("--key", type=Path, required=True)
        s.add_argument("--named", type=Path, nargs="+", required=True, help="completed answer file(s); several namers' files are read together")
    sa = sub.add_parser("score-all", help="score every series from free-form namer replies, with packet defects excluded")
    sa.add_argument("--evidence", type=Path, required=True)
    sa.add_argument("--keys", type=Path, required=True)
    sa.add_argument("--results", type=Path, required=True, help="folder with <series>-<code>.md replies")
    bs = sub.add_parser("build-supplement", help="replacement sets with new opaque codes for the defective tiles of sc003 and sc008 sets")
    bs.add_argument("--evidence", type=Path, required=True)
    bs.add_argument("--out", type=Path, required=True)
    bs.add_argument("--keys", type=Path, required=True)
    bs.add_argument("--series", choices=["sc003", "sc008"], required=True)
    bs.add_argument("--sets", nargs="+", required=True, help="original set codes to replace tiles of")
    args = ap.parse_args(argv)
    if args.cmd == "score-all":
        print(json.dumps(score_all(args.evidence, args.keys, args.results), indent=2))
        return 0
    if args.cmd == "build-supplement":
        need_outside(args.keys)
        ev = Evidence(args.evidence)
        salt = (args.keys / "salt.txt").read_text(encoding="utf-8").strip()
        okey = json.loads((args.keys / f"{args.series}-key.json").read_text(encoding="utf-8"))
        build = build_supp_sc003 if args.series == "sc003" else build_supp_sc008
        key = build(ev, args.out, okey, load_seeds(), salt, args.sets)
        write_json(args.keys / f"{args.series}-supp-key.json", key)
        problems = leak_scan(args.out)
        if problems:
            raise SystemExit("leak scan failed: " + "; ".join(problems))
        print(json.dumps({"codes": sorted(key["sets"]), "tiles": {c: len(v["tiles"]) if "tiles" in v else len(v["tileFilters"]["grayscale"]) for c, v in key["sets"].items()}}, indent=2))
        return 0
    if args.cmd == "build":
        regions = json.loads(args.regions.read_text(encoding="utf-8")) if args.regions else None
        if args.regions:
            need_outside(args.regions)
        print(json.dumps(build_all(args.evidence, args.out, args.keys, regions, args.profile), indent=2))
        return 0
    key = json.loads(args.key.read_text(encoding="utf-8"))
    text = "\n".join(p.read_text(encoding="utf-8") for p in args.named)
    result = {"score-sc003": score_sc003, "score-sc005": score_sc005, "score-sc008": score_sc008}[args.cmd](key, text)
    print(json.dumps(result, indent=2))
    sets = result.get("sets")
    ok = result["pass"] if "pass" in result else all(v["pass"] for v in sets.values())
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
