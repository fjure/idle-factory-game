"""Tests for the T630 F007 trial tooling: blind packets from synthetic comparison evidence, leak scan, key placement and the oracles."""
import json
import sys
from pathlib import Path

import pytest
from PIL import Image, ImageDraw

F007_DIR = Path(__file__).resolve().parents[1] / "trials" / "f007"
sys.path.insert(0, str(F007_DIR))

import f007_trials as ft  # noqa: E402

TYPES = ["smelter", "press", "miner", "assembler", "miner", "press", "smelter", "assembler", "miner", "smelter", "press", "assembler"]
DENSE_STATES = ["missing-input", "missing-input", "running", "storage-full", "running", "running", "running", "running", "running", "storage-full", "running", "paused"]
KEY = (0, 255, 0)


def _fixtures():
    dense = [{"cond": "occupied", "machine": TYPES[i], "state": DENSE_STATES[i], "level": 2, "upgrade": False} for i in range(12)]
    partial = [{"cond": "occupied", "machine": TYPES[i], "state": "missing-input" if i == 7 else "running", "level": 2, "upgrade": False} if i in (0, 1, 5, 6, 7)
               else {"cond": "empty", "machine": "", "state": "", "level": 0, "upgrade": False} for i in range(12)]
    return {"schema": 1, "states": {"dense": {"slots": dense}, "partial": {"slots": partial}}}


def _layout(w, h, slots, scale=1.0):
    ms = []
    for s in slots:
        col, row = s % 3, s // 3
        x, y = (20 + col * 60) * scale, (30 + row * 50) * scale
        ms.append({"slot": s, "machine": TYPES[s], "cell": {"x": x, "y": y + 10 * scale, "w": 56 * scale, "h": 30 * scale, "name": ""},
                   "body": {"x": x, "y": y, "w": 56 * scale, "h": 46 * scale, "name": ""}})
    return {"schema": 1, "width": w, "height": h, "machines": ms}


def _draw_machine(draw, m, shape_seed):
    b = m["body"]
    x0, y0, x1, y1 = b["x"] + 6, b["y"] + 6, b["x"] + b["w"] - 6, b["y"] + b["h"] - 6
    kind = TYPES[m["slot"]]
    if kind == "miner":
        draw.rectangle((x0, y1 - 14, x1, y1), fill=(120, 120, 130))
    elif kind == "press":
        draw.rectangle((x0, y0, x0 + 8, y1), fill=(120, 120, 130))
        draw.rectangle((x1 - 8, y0, x1, y1), fill=(120, 120, 130))
    elif kind == "smelter":
        draw.ellipse((x0, y0, x1, y1), fill=(150, 90, 60))
    else:
        draw.polygon([(x0, y1), (x1, y1), ((x0 + x1) // 2, y0)], fill=(60, 140, 130))


def _frame(w, h, layout, bg, badges=()):
    img = Image.new("RGB", (w, h), bg)
    d = ImageDraw.Draw(img)
    for m in layout["machines"]:
        _draw_machine(d, m, 0)
    for slot, colour in badges:
        m = next(x for x in layout["machines"] if x["slot"] == slot)
        b = m["body"]
        d.rectangle((b["x"] + 30, b["y"] + 2, b["x"] + 44, b["y"] + 16), fill=colour)
    return img


def make_evidence(root: Path) -> Path:
    root.mkdir(parents=True)
    (root / "F006").mkdir()
    (root / "motion").mkdir()
    fx = _fixtures()
    (root / "fixtures.json").write_text(json.dumps(fx), encoding="utf-8")
    for look, geo in ft.DIRECTIONS.items():
        folder = root / "F006" if look == "F006" else root
        bg = KEY if look == "F006" else (50, 55, 70)
        for cls, (w, h, scale) in {"emuP": (240, 640, 1.0), "phoneP-card": (160, 427, 2 / 3), "emuL": (640, 240, 1.0), "tabL": (700, 400, 1.2), "phoneL640": (320, 180, 0.5)}.items():
            for text in ("t100", "t200"):
                if cls in ("emuL", "tabL") and text == "t200":
                    continue
                for state, slots in (("dense", range(12)), ("partial", (0, 1, 5, 6, 7))):
                    if cls == "phoneL640" and state == "partial":
                        continue
                    stem = f"{look}-{geo}-{cls}-{text}-{state}"
                    lay = _layout(w, h, slots, scale)
                    # layouts are 3 columns wide; shift each text size a little so the rasters differ
                    img = _frame(w, h, lay, bg)
                    mask = _frame(w, h, lay, KEY)
                    img.save(folder / f"{stem}.png")
                    mask.save(folder / f"{stem}-bodymask.png")
                    (folder / f"{stem}-layout.json").write_text(json.dumps(lay), encoding="utf-8")
                    (folder / f"{stem}.json").write_text(json.dumps({"columns": 3, "look": look}), encoding="utf-8")
        # motion frames: reduced (all cues) and one-stopped (only slot 3 keeps its cue); the dense same-geometry layout is the reference
        lay = _layout(240, 640, range(12))
        cues = [(0, (230, 80, 60)), (1, (230, 80, 60)), (3, (240, 180, 40)), (9, (240, 180, 40)), (11, (240, 240, 240))]
        _frame(240, 640, lay, bg, cues).save(root / "motion" / f"{look}-same-emuP-t100-dense-reduced.png")
        _frame(240, 640, lay, bg, [(0, (230, 80, 60))]).save(root / "motion" / f"{look}-same-emuP-t100-dense-reduced-onestopped.png")
        for cls in ("phoneP-card",):
            lay2 = _layout(160, 427, range(12), 2 / 3)
            _frame(160, 427, lay2, bg, cues).save(root / "motion" / f"{look}-same-{cls}-t100-dense-reduced.png")
            _frame(160, 427, lay2, bg, [(0, (230, 80, 60))]).save(root / "motion" / f"{look}-same-{cls}-t100-dense-reduced-onestopped.png")
        # the "same" dense cells (needed for the geometry of motion frames) already exist for F006; for A to C add them
        if geo != "same":
            for cls, (w, h, scale) in {"emuP": (240, 640, 1.0), "phoneP-card": (160, 427, 2 / 3)}.items():
                stem = f"{look}-same-{cls}-t100-dense"
                lay = _layout(w, h, range(12), scale)
                _frame(w, h, lay, bg).save(root / f"{stem}.png")
                _frame(w, h, lay, KEY).save(root / f"{stem}-bodymask.png")
                (root / f"{stem}-layout.json").write_text(json.dumps(lay), encoding="utf-8")
                (root / f"{stem}.json").write_text(json.dumps({"columns": 3}), encoding="utf-8")
    return root


REGIONS = {d: {"frame": ["emuP", "t100"], "regions": [{"box": [10 + 4 * i, 40, 30, 20], "material": ft.MATERIALS[i % 4]} for i in range(10)]} for d in ("A", "B", "C")}


@pytest.fixture(scope="module")
def packet(tmp_path_factory):
    base = tmp_path_factory.mktemp("f007b")
    ev = make_evidence(base / "ev")
    out, keys = base / "out", base / "keys"
    summary = ft.build_all(ev, out, keys, REGIONS)
    return ev, out, keys, summary


def test_seeds_file_has_only_integers_and_limits():
    seeds = ft.load_seeds()
    assert seeds["sc003"]["perType"] == 10 and seeds["sc003"]["required"] == 9
    assert seeds["sc005"]["prompts"] == 10 and seeds["sc005"]["required"] == 8
    text = json.dumps(seeds).lower()
    for forbidden in ("answers", "material\"", "stopped\""):
        assert forbidden not in text
    assert "sc009" not in text  # SC-009 is not run (owner decision 2026-12-08)


def test_build_refuses_a_keys_folder_inside_the_repository(tmp_path):
    ev = make_evidence(tmp_path / "ev")
    with pytest.raises(SystemExit):
        ft.build_all(ev, tmp_path / "out", ft.REPO / "specs" / "tmp-keys", None)


def test_no_sc009_pages_are_built(packet):
    _, out, _, summary = packet
    assert "sc009" not in summary and not (out / "sc009").exists()


def test_sc003_has_ten_trials_per_type_in_four_sets(packet):
    _, out, keys, _ = packet
    key = json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))
    assert len(key["sets"]) == 4 and {s["direction"] for s in key["sets"].values()} == set(ft.DIRECTIONS)
    for code, s in key["sets"].items():
        counts = {m: sum(1 for t in s["tiles"] if t["machine"] == m) for m in ft.MACHINES}
        assert counts == {m: 10 for m in ft.MACHINES}
        assert [t["number"] for t in s["tiles"]] == list(range(1, 41))
        assert sorted(p.name for p in (out / "sc003" / code).glob("sheet_*.png")) == [f"sheet_{i}.png" for i in range(1, 5)]
        assert (out / "sc003" / code / "TASK.md").exists() and (out / "sc003" / code / "ANSWER-TEMPLATE.md").exists()


def test_sc003_silhouettes_are_black_and_white_only(packet):
    _, out, keys, _ = packet
    code = next(iter(json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))["sets"]))
    img = Image.open(out / "sc003" / code / "sheet_1.png").convert("RGB")
    colours = {c for _, c in img.getcolors(1 << 20)}
    assert all(r == g == b for r, g, b in colours)  # grayscale only


def test_sc003_shuffle_is_not_grouped_by_type(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))
    for s in key["sets"].values():
        first_ten = [t["machine"] for t in s["tiles"][:10]]
        assert len(set(first_ten)) > 1


def test_sc008_sheets_and_frames_exist_per_direction_and_filter(packet):
    _, out, keys, _ = packet
    key = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    assert len(key["sets"]) == 4
    for code, s in key["sets"].items():
        for mode in ft.FILTERS:
            assert (out / "sc008" / code / f"tiles_{mode}.png").exists()
            assert len(s["tileFilters"][mode]) == sum(ft.SC008_QUOTA.values())
        assert len(s["frames"]) == 8 and all((out / "sc008" / code / f"frame_{int(n):02d}.png").exists() for n in s["frames"])
        states = [c["state"] for c in s["tileFilters"]["grayscale"]]
        assert {st: states.count(st) for st in set(states)} == ft.SC008_QUOTA
        assert any(c["keptStopped"] for c in s["tileFilters"]["grayscale"])  # a one-stopped frame tile is in the set


def test_sc008_every_filter_has_its_own_shuffle(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    for s in key["sets"].values():
        orders = [tuple((c["frame"], c["slot"]) for c in s["tileFilters"][m]) for m in ft.FILTERS]
        assert len(set(orders)) == len(orders)


def test_one_stopped_frame_key_names_the_kept_machine(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    for s in key["sets"].values():
        for f in s["frames"].values():
            if f["fixture"] == "onestopped":
                assert [(x["slot"], x["state"]) for x in f["stopped"]] == [(0, "missing-input")]
                assert (f["stopped"][0]["row"], f["stopped"][0]["column"]) == (1, 1)
            else:
                assert {x["slot"] for x in f["stopped"]} == {0, 1, 3, 9, 11}


def test_f006_key_colour_background_is_neutralised_in_every_packet_image(packet):
    _, out, _, _ = packet
    for png in out.rglob("*.png"):
        img = Image.open(png).convert("RGB")
        assert (0, 255, 0) not in {c for _, c in img.getcolors(1 << 24)} or "sc003" in png.parts, png  # silhouettes are black and white; no pure key in any other image


def test_sc005_prompts_per_look_exclude_the_f006_baseline(packet):
    _, out, keys, _ = packet
    key = json.loads((keys / "sc005-key.json").read_text(encoding="utf-8"))
    assert {s["direction"] for s in key["sets"].values()} == {"A", "B", "C"}
    for code, s in key["sets"].items():
        assert len(s["prompts"]) == 10
        assert len(list((out / "sc005" / code).glob("prompt_*.png"))) == 10


def test_packets_leak_neither_directions_nor_answers_and_keys_stay_outside(packet):
    _, out, keys, _ = packet
    assert ft.leak_scan(out) == []
    assert not ft.inside_repo(keys)
    assert not list(out.rglob("*key*")) and not list(out.rglob("salt*"))
    code_sets = [set(p.name for p in (out / s).iterdir()) for s in ("sc003", "sc008", "sc005")]
    assert all(len(c) in (4, 3) for c in code_sets)
    assert not (code_sets[0] & code_sets[1])  # a direction has a different code in each series


def test_leak_scan_flags_a_named_file_and_png_metadata(tmp_path):
    (tmp_path / "set").mkdir()
    Image.new("RGB", (2, 2)).save(tmp_path / "set" / "A-proposed-dense.png")
    img = Image.new("RGB", (4, 4))
    from PIL.PngImagePlugin import PngInfo
    meta = PngInfo()
    meta.add_text("look", "F006")
    img.save(tmp_path / "set" / "t01.png", pnginfo=meta)
    problems = ft.leak_scan(tmp_path)
    assert any("contains 'proposed'" in p for p in problems) and any("PNG carries metadata" in p for p in problems)


def test_build_is_deterministic_for_one_salt(tmp_path):
    ev = make_evidence(tmp_path / "ev")
    keys = tmp_path / "keys"
    ft.build_all(ev, tmp_path / "o1", keys, REGIONS)
    ft.build_all(ev, tmp_path / "o2", keys, REGIONS)
    a = sorted(p.relative_to(tmp_path / "o1").as_posix() for p in (tmp_path / "o1").rglob("*.png"))
    b = sorted(p.relative_to(tmp_path / "o2").as_posix() for p in (tmp_path / "o2").rglob("*.png"))
    assert a == b
    assert (tmp_path / "o1" / a[0]).read_bytes() == (tmp_path / "o2" / a[0]).read_bytes()


def test_set_codes_depend_on_the_salt():
    a = ft.set_codes(7030, "salt-a", "sc003", list(ft.DIRECTIONS))
    b = ft.set_codes(7030, "salt-b", "sc003", list(ft.DIRECTIONS))
    assert a != b and len(set(a.values())) == 4


# --- oracles -----------------------------------------------------------------------------------------------------------

def _sc003_answer(key, wrong=0):
    lines = []
    for code, s in key["sets"].items():
        lines += [f"## {code}", "", "| number | machine type | certainty |", "|---|---|---|"]
        swapped = 0
        for t in s["tiles"]:
            name = t["machine"]
            if t["machine"] == "press" and swapped < wrong:
                name, swapped = "miner", swapped + 1
            lines.append(f"| {t['number']} | {name} | sure |")
    return "\n".join(lines)


def test_score_sc003_passes_perfect_and_one_miss_and_fails_two_misses(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))
    assert all(v["pass"] for v in ft.score_sc003(key, _sc003_answer(key))["sets"].values())
    assert all(v["pass"] for v in ft.score_sc003(key, _sc003_answer(key, wrong=1))["sets"].values())
    two = ft.score_sc003(key, _sc003_answer(key, wrong=2))["sets"]
    assert not any(v["pass"] for v in two.values())
    assert all(v["perType"]["press"]["correct"] == 8 for v in two.values())


def test_score_sc003_missing_rows_fail(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))
    assert not any(v["pass"] for v in ft.score_sc003(key, "")["sets"].values())


def _sc008_answer(key, state_override=None, frames_ok=True):
    lines = []
    for code, s in key["sets"].items():
        for mode, cells in s["tileFilters"].items():
            lines += [f"## {code} / {mode}", "", "| number | machine type | state | cue |", "|---|---|---|---|"]
            for c in cells:
                st = (state_override or {}).get((s["direction"], c["state"]), c["state"])
                lines.append(f"| {c['number']} | {c['machine']} | {st.replace('-', ' ')} | glyph |")
        lines += [f"## {code} / frames", "", "| frame | row | column | state | cue |", "|---|---|---|---|---|"]
        for n, f in s["frames"].items():
            if not f["stopped"] or not frames_ok:
                lines.append(f"| {n} | none |  |  |  |")
            for x in f["stopped"] if frames_ok else []:
                lines.append(f"| {n} | {x['row']} | {x['column']} | {x['state'].replace('-', ' ')} | badge |")
    return "\n".join(lines)


def test_score_sc008_perfect_naming_passes_every_direction(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    result = ft.score_sc008(key, _sc008_answer(key))
    assert all(v["pass"] for v in result["sets"].values())
    assert all(v["framesCorrect"] == 8 for v in result["sets"].values())
    assert all(v["noStateBelowF006"]["waiting"] is None for v in result["sets"].values())  # absent from the fixtures


def test_score_sc008_flags_a_state_below_the_f006_arm(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    result = ft.score_sc008(key, _sc008_answer(key, state_override={("A", "paused"): "inactive"}))
    a = next(v for v in result["sets"].values() if v["direction"] == "A")
    f = next(v for v in result["sets"].values() if v["direction"] == "F006")
    assert not a["pass"] and not a["noStateBelowF006"]["paused"]["ok"] and a["noStateBelowF006"]["paused"]["rate"] == 0.0
    assert f["pass"]


def test_score_sc008_wrong_frames_fail(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    result = ft.score_sc008(key, _sc008_answer(key, frames_ok=False))
    assert all(v["framesCorrect"] == 0 and not v["pass"] for v in result["sets"].values())


def test_score_sc005_threshold_is_eight_of_ten(packet):
    _, _, keys, _ = packet
    key = json.loads((keys / "sc005-key.json").read_text(encoding="utf-8"))

    def answer(wrong):
        lines = []
        for code, s in key["sets"].items():
            lines += [f"## {code}", "", "| prompt | material | cue |", "|---|---|---|"]
            for i, p in enumerate(s["prompts"]):
                lines.append(f"| {p['number']} | {'other' if i < wrong else p['material']} | x |")
        return "\n".join(lines)

    assert all(v["pass"] for v in ft.score_sc005(key, answer(2))["sets"].values())
    assert not any(v["pass"] for v in ft.score_sc005(key, answer(3))["sets"].values())


# --- phase 2: tile rejection and supplements ---------------------------------------------------------------------------

def _blank_mask(ev_root: Path, look: str, stem: str, slot: int):
    folder = ev_root / "F006" if look == "F006" else ev_root
    lay = json.loads((folder / f"{stem}-layout.json").read_text(encoding="utf-8"))
    body = next(m["body"] for m in lay["machines"] if m["slot"] == slot)
    img = Image.open(folder / f"{stem}-bodymask.png")
    ImageDraw.Draw(img).rectangle(ft.box_of(body, 3), fill=KEY)
    img.save(folder / f"{stem}-bodymask.png")


def test_silhouette_with_too_little_body_is_rejected_and_never_picked(tmp_path):
    ev_root = make_evidence(tmp_path / "ev")
    _blank_mask(ev_root, "A", "A-proposed-emuP-t100-dense", 5)
    pool = ft.silhouette_pool(ft.Evidence(ev_root), "A", "proposed")
    blank = next(c for c in pool if c["stem"].endswith("emuP-t100-dense") and c["slot"] == 5)
    assert blank["defect"] and not all(c["defect"] for c in pool)
    import random
    picked = ft.pick_silhouettes(pool, 5, random.Random(1))
    assert not any(c["defect"] for lst in picked.values() for c in lst)


def test_silhouette_cut_by_the_frame_edge_is_rejected(tmp_path):
    ev_root = make_evidence(tmp_path / "ev")
    img = Image.open(ev_root / "A-proposed-emuP-t100-dense-bodymask.png")
    lay = json.loads((ev_root / "A-proposed-emuP-t100-dense-layout.json").read_text(encoding="utf-8"))
    body = next(m["body"] for m in lay["machines"] if m["slot"] == 2)
    ImageDraw.Draw(img).rectangle((int(body["x"]) + 8, 0, int(body["x"]) + 12, 8), fill=(10, 10, 10))  # machine pixels on the top frame row inside slot 2's box
    img.save(ev_root / "A-proposed-emuP-t100-dense-bodymask.png")
    c = next(c for c in ft.silhouette_pool(ft.Evidence(ev_root), "A", "proposed") if c["stem"].endswith("emuP-t100-dense") and c["slot"] == 2)
    assert c["clipped"] is False or c["defect"]  # box starts at y=30: not on the frame edge, so the plain case stays valid
    assert ft._edge_cut(Image.new("L", (20, 20), 255), (5, -3, 15, 10))  # a box on the top edge with machine pixels there is cut


def test_tile_under_ui_or_outside_the_frame_is_rejected(tmp_path):
    ev_root = make_evidence(tmp_path / "ev")
    lay_path = ev_root / "A-proposed-emuP-t100-dense-layout.json"
    lay = json.loads(lay_path.read_text(encoding="utf-8"))
    body = next(m["body"] for m in lay["machines"] if m["slot"] == 0)
    lay["uiRects"] = [{"x": body["x"] - 30, "y": body["y"] - 30, "w": body["w"] + 60, "h": body["h"] + 60, "name": "panel"}]
    lay_path.write_text(json.dumps(lay), encoding="utf-8")
    ev = ft.Evidence(ev_root)
    assert ft.tile_coverage(ev, "A", "proposed", "emuP-dense", 0) > 0.9
    assert ft.tile_coverage(ev, "A", "proposed", "emuP-dense", 11) <= ft.MAX_TILE_COVERAGE
    universe = ft.tile_universe(ev, "A", "proposed")
    bad = [t for t in universe if t["frame"] == "emuP-dense" and t["slot"] == 0]
    assert bad and all(t["defect"] for t in bad)
    import random
    chosen = ft.pick_tiles(universe, ft.SC008_QUOTA, random.Random(3))
    assert not any(t["defect"] for t in chosen)


def test_supplement_sets_replace_defective_tiles_under_new_codes(tmp_path):
    ev_root = make_evidence(tmp_path / "ev")
    out, keys = tmp_path / "out", tmp_path / "keys"
    ft.build_all(ev_root, out, keys, REGIONS)
    k3 = json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))
    code = next(c for c, s in k3["sets"].items() if s["direction"] == "B")
    victim = k3["sets"][code]["tiles"][0]
    _blank_mask(ev_root, "B", victim["source"], victim["slot"])
    ev = ft.Evidence(ev_root)
    seeds, salt = ft.load_seeds(), (keys / "salt.txt").read_text(encoding="utf-8").strip()
    supp = ft.build_supp_sc003(ev, out, k3, seeds, salt, [code])
    (new_code, s), = supp["sets"].items()
    assert new_code != code and s["replaces"] == code and 1 in s["replacesTiles"]
    assert len(s["tiles"]) == len(s["replacesTiles"])
    assert not {(t["source"], t["slot"]) for t in s["tiles"]} & {(victim["source"], victim["slot"])}
    assert (out / "sc003" / new_code / "sheet_1.png").exists() and (out / "sc003" / new_code / "TASK.md").exists()
    # state supplement: a tile under a panel is replaced by a clean tile of the same state
    k8 = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    c8 = next(c for c, v in k8["sets"].items() if v["direction"] == "B")
    orig_cov = ft.tile_coverage
    ft.tile_coverage = lambda e, l, g, frame, slot: 0.9 if (frame, slot) == ("emuP-dense", 0) else orig_cov(e, l, g, frame, slot)
    try:
        supp8 = ft.build_supp_sc008(ev, out, k8, seeds, salt, [c8])
    finally:
        ft.tile_coverage = orig_cov
    (new8, s8), = supp8["sets"].items()
    assert new8 != c8 and new8 != new_code and s8["replaces"] == c8
    assert len(s8["tileFilters"]["grayscale"]) == 1 and all((out / "sc008" / new8 / f"tiles_{m}.png").exists() for m in ft.FILTERS)
    assert ft.leak_scan(out) == []


def test_free_form_answers_parse_in_the_shapes_namers_used():
    text = """### tiles_grayscale
| Tile | Machine | State | Certainty | Cue |
|---|---|---|---|---|
| 1 | smelter | missing input | unsure | x |
## Series 2: frames
| Frame | Not-running machines | Certainty | Cue |
|---|---|---|---|
| 01 | R1C1 missing input; R2C1 storage full | sure | x |
| 02 | identical to frame 01 | same | same |
| 03 | none | sure | x |
"""
    p = ft.parse_sc008_free(text)
    assert p["tiles"]["grayscale"][1] == ("smelter", "missing-input")
    assert p["frames"][1] == {(1, 1, "missing-input"), (2, 1, "storage-full")} and p["frames"][2] == p["frames"][1] and p["frames"][3] == set()
    assert ft.parse_sc003_free("| # | Type | C | F |\n|---|---|---|---|\n| 7 | press | sure | x |") == {7: "press"}
    assert ft.parse_sc005_free("| Prompt | Material |\n|---|---|\n| 01 | Copper |") == {1: "copper"}


def test_exclusions_are_never_counted_as_misses_and_chevron_is_a_cue():
    key3 = {"sets": {"x": {"direction": "A", "tiles": [{"number": i + 1, "machine": m} for i, m in enumerate(ft.MACHINES * 10)]}}}
    answers = {i + 1: m for i, m in enumerate(ft.MACHINES * 10)}
    answers[1] = "press"  # a miss on a defective tile
    res = ft.score_sc003_ex(key3, {"x": answers}, {"x": [1]})["x"]
    assert res["perType"]["miner"] == {"correct": 9, "valid": 9, "confusions": []} and res["pass"] and res["excludedDefectTiles"] == [1]
    answers[5] = "press"  # a real miss: 9/10 valid miners is still >= 0.9, two misses are not
    answers[9] = "press"
    assert not ft.score_sc003_ex(key3, {"x": answers}, {"x": [1]})["x"]["pass"]
    key5 = {"sets": {"c": {"direction": "C", "prompts": [{"number": 1, "material": "steel"}, {"number": 2, "material": "copper", "exclude": True, "exclude_reason": "mixed"},
                                                         {"number": 3, "material": "iron"}, {"number": 4, "material": "steel"}, {"number": 5, "material": "steel"}]}}}
    r = ft.score_sc005_ex(key5, {"c": {1: "steel", 2: "other", 3: "steel", 4: "steel", 5: "steel"}})["c"]
    assert r["valid"] == 4 and r["correct"] == 3 and not r["pass"] and r["excluded"][0]["prompt"] == 2


# --- R1 re-trial (T663): flat F006 folder, reference sheet, waiting and inactive tiles ----------------------------------

R1_DIRS = ft.PROFILES["r1"]["directions"]
R1_REGIONS = {"C": {"frame": ["emuP", "t100"], "regions": [{"box": [10 + 4 * i, 40, 30, 20], "material": ft.MATERIALS[i % 4]} for i in range(10)]}}


def make_evidence_r1(root: Path) -> Path:
    """A comparison-r1 shaped folder: F006 and C cells side by side in one folder (no `F006/` sub folder) plus the `waiting` supplement frames."""
    make_evidence(root)
    flat = root / "F006"
    for p in list(flat.iterdir()):
        p.rename(root / p.name)
    flat.rmdir()
    fx = json.loads((root / "fixtures.json").read_text(encoding="utf-8"))
    states = ["waiting"] * 3 + ["inactive"] * 3 + ["running"] * 6
    fx["states"]["waiting"] = {"slots": [{"cond": "occupied", "machine": TYPES[i], "state": states[i], "level": 2, "upgrade": False} for i in range(12)]}
    (root / "fixtures.json").write_text(json.dumps(fx), encoding="utf-8")
    for look, geo in R1_DIRS.items():
        bg = KEY if look == "F006" else (50, 55, 70)
        for cls, (w, h, scale) in {"emuP": (240, 640, 1.0), "phoneP-card": (160, 427, 2 / 3)}.items():
            stem = f"{look}-{geo}-{cls}-t100-waiting"
            lay = _layout(w, h, range(12), scale)
            _frame(w, h, lay, bg).save(root / f"{stem}.png")
            _frame(w, h, lay, KEY).save(root / f"{stem}-bodymask.png")
            (root / f"{stem}-layout.json").write_text(json.dumps(lay), encoding="utf-8")
            (root / f"{stem}.json").write_text(json.dumps({"columns": 3, "look": look}), encoding="utf-8")
    return root


@pytest.fixture(scope="module")
def packet_r1(tmp_path_factory):
    base = tmp_path_factory.mktemp("f007r1")
    ev = make_evidence_r1(base / "ev")
    out, keys = base / "out", base / "keys"
    summary = ft.build_all(ev, out, keys, R1_REGIONS, profile="r1")
    return ev, out, keys, summary


def test_evidence_finds_f006_in_the_root_when_there_is_no_sub_folder(packet_r1):
    root, _, _, _ = packet_r1
    ev = ft.Evidence(root)
    assert ev.folder("F006") == ev.root and ev.has("F006", "same", "emuP", "t100", "dense")


def test_r1_profile_builds_two_sets_per_series_and_a_single_c_material_set(packet_r1):
    _, out, keys, summary = packet_r1
    for name, n in (("sc003-key.json", 2), ("sc008-key.json", 2), ("sc005-key.json", 1)):
        key = json.loads((keys / name).read_text(encoding="utf-8"))
        assert len(key["sets"]) == n
    assert {s["direction"] for s in json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))["sets"].values()} == {"F006", "C"}
    assert {s["direction"] for s in json.loads((keys / "sc005-key.json").read_text(encoding="utf-8"))["sets"].values()} == {"C"}
    assert summary["leakScan"] == "clean" and ft.leak_scan(out) == []


def test_r1_seeds_differ_from_the_t630_seeds_and_hold_only_integers():
    old, new = ft.load_seeds(), ft.load_seeds(ft.HERE / "seeds-r1.json")
    assert all(old[s]["seed"] != new[s]["seed"] for s in ("sc003", "sc005", "sc008"))
    assert "answers" not in json.dumps(new).lower()


def test_sc003_reference_sheet_is_labelled_and_its_silhouettes_are_never_numbered_tiles(packet_r1):
    _, out, keys, _ = packet_r1
    key = json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))
    assert key["method"] == "reference-sheet"
    for code, s in key["sets"].items():
        assert (out / "sc003" / code / "reference.png").exists()
        assert len(s["references"]) == ft.REFERENCE_PER_TYPE * len(ft.MACHINES)
        assert {r["machine"] for r in s["references"]} == set(ft.MACHINES)
        ref_cells = {(r["source"], r["slot"]) for r in s["references"]}
        assert not ref_cells & {(t["source"], t["slot"]) for t in s["tiles"]}
        counts = {m: sum(1 for t in s["tiles"] if t["machine"] == m) for m in ft.MACHINES}
        assert counts == {m: 10 for m in ft.MACHINES}
        task = (out / "sc003" / code / "TASK.md").read_text(encoding="utf-8")
        assert "reference.png" in task and "reference sheet" in task


def test_sc003_reference_sheet_has_the_type_names_only_as_pixels(packet_r1):
    _, out, keys, _ = packet_r1
    code = next(iter(json.loads((keys / "sc003-key.json").read_text(encoding="utf-8"))["sets"]))
    img = Image.open(out / "sc003" / code / "reference.png").convert("RGB")
    assert all(r == g == b for _, (r, g, b) in img.getcolors(1 << 20)) and not img.info


def test_pick_silhouettes_avoids_used_outlines_when_the_pool_allows():
    import random
    base = Image.new("L", (4, 4), 255)

    def cand(h, dup=False):
        return {"machine": "miner", "defect": False, "stem": "s%s" % h, "slot": 0, "duplicate": dup, "tier": 0, "share": 0.0, "hash": h, "silhouette": base}
    pool = [cand("a"), cand("b"), cand("c")] + [{**cand("z"), "machine": m} for m in ("smelter", "press", "assembler")]
    got = ft.pick_silhouettes(pool, {"miner": 2, "smelter": 1, "press": 1, "assembler": 1}, random.Random(1), used_hashes={"a"})
    assert {c["hash"] for c in got["miner"]} == {"b", "c"}


def test_r1_sc008_includes_waiting_and_inactive_tiles(packet_r1):
    _, out, keys, _ = packet_r1
    key = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    for code, s in key["sets"].items():
        states = [c["state"] for c in s["tileFilters"]["grayscale"]]
        assert {st: states.count(st) for st in set(states)} == ft.SC008_QUOTA_R1
        assert len(s["frames"]) == 8 and all((out / "sc008" / code / f"tiles_{m}.png").exists() for m in ft.FILTERS)
        assert "TASK.md" in {p.name for p in (out / "sc008" / code).iterdir()}


def test_r1_scoring_counts_waiting_and_inactive_against_the_f006_baseline(packet_r1):
    root, _, keys, _ = packet_r1
    ev = ft.Evidence(root)
    key = json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))
    parsed = {}
    for code, s in key["sets"].items():
        tiles = {m: {c["number"]: (c["machine"], c["state"]) for c in s["tileFilters"][m]} for m in ft.FILTERS}
        parsed[code] = {"tiles": tiles, "frames": {int(n): {(x["row"], x["column"], x["state"]) for x in f["stopped"]} for n, f in s["frames"].items()}}
    res = ft.score_sc008_ex(ev, key, parsed, {c: {m: [] for m in ft.FILTERS} for c in key["sets"]})
    for v in res.values():
        assert v["perState"]["waiting"]["valid"] == 16 and v["perState"]["inactive"]["valid"] == 16
        assert v["vsF006"]["waiting"]["ok"] and v["vsF006"]["inactive"]["ok"] and v["framesCorrect"] == v["framesTotal"]


def test_sc008_task_names_the_last_frame_file_with_its_zero_padded_name(packet):
    _, out, keys, _ = packet
    code = next(iter(json.loads((keys / "sc008-key.json").read_text(encoding="utf-8"))["sets"]))
    task = (out / "sc008" / code / "TASK.md").read_text(encoding="utf-8")
    assert "`frame_08.png`" in task and "frame_8.png" not in task and (out / "sc008" / code / "frame_08.png").exists()
