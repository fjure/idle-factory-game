"""T655 (F007 R1, "V2 colours, V1 light" on look C): the colour ramps under `art-source/f007/prototype/C/r1/`.

The ramps are rebuilt from A's per-material palette ramps by a pure-Python script (no Blender, no generative model). These tests check that the committed files are exactly what the script writes, that the
palette the script reads is the byte-equal copy of A's palette (so the cleanup T666 can remove the rest of A), the structure of the ramp rows (cast iron darker, warmer and rougher than steel; brick for the
smelter body; teal for the assembler plate), the LF endings of the hashed JSON, and that the files Unity imports are byte-equal to the exports."""
import hashlib
import importlib.util
import json
import struct
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[3]
R1 = REPO / "art-source" / "f007" / "prototype" / "C" / "r1"
EXPORT = R1 / "export"
A_PALETTE = REPO / "art-source" / "f007" / "prototype" / "A" / "palette-f007-a.json"
UNITY_MESH = REPO / "Assets" / "IdleFactory" / "Art" / "F007" / "Production" / "C" / "Mesh"
SETS = ("base", "miner", "smelter", "assembler")


@pytest.fixture(scope="module")
def generator():
    spec = importlib.util.spec_from_file_location("r1_ramps", R1 / "r1_ramps.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


@pytest.fixture(scope="module")
def ramps():
    return json.loads((EXPORT / "r1-ramps.json").read_text(encoding="utf-8"))


def lum(c):
    return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def test_the_committed_files_are_exactly_what_the_script_writes(generator):
    files = generator.generate()
    assert set(files) == {"f007-c-r1-%s-ramp.png" % s for s in SETS} | {"r1-ramps.json", "../manifest.json"}
    for name, data in files.items():
        assert (EXPORT / name).read_bytes() == data, name + " differs from a fresh generation: run python art-source/f007/prototype/C/r1/r1_ramps.py"


def test_the_manifest_hashes_match_the_files_and_the_inputs():
    manifest = json.loads((R1 / "manifest.json").read_text(encoding="utf-8"))
    for row in manifest["files"]:
        assert sha(R1 / row["file"]) == row["sha256"], row["file"]
    assert manifest["inputs"]["palette"]["sha256"] == sha(R1 / "palette-f007-a.json")
    assert manifest["generatorSha256"] == sha(R1 / "r1_ramps.py")
    assert manifest["inputs"]["minerAlbedo"]["sha256"] == sha(REPO / manifest["inputs"]["minerAlbedo"]["file"])
    assert "no generative model" in manifest["license"]


def test_the_a_palette_lives_in_the_r1_folder_and_equals_the_original_while_a_still_exists():
    copy = R1 / "palette-f007-a.json"
    assert copy.exists(), "T666 removes the rest of A: the palette R1 reads must live outside A"
    if A_PALETTE.exists():
        assert copy.read_bytes() == A_PALETTE.read_bytes(), "the copy is byte-equal to A's palette"
    data = json.loads(copy.read_text(encoding="utf-8"))
    assert data["paletteId"] == "f007-a-prototype-palette"


def test_every_ramp_png_is_four_by_five_and_every_multiplier_fits_the_gain(ramps, generator):
    for s in SETS:
        data = (EXPORT / ("f007-c-r1-%s-ramp.png" % s)).read_bytes()
        assert data[:8] == b"\x89PNG\r\n\x1a\n"
        assert struct.unpack(">II", data[16:24]) == (4, 5)
        for row in ramps["sets"][s].values():
            assert all(0.0 <= v <= generator.GAIN for m in row["multipliers"] for v in m)
    assert ramps["gain"] == generator.GAIN


def test_the_rows_use_the_a_ramps_the_machines_need(ramps):
    base, miner, smelter, assembler = (ramps["sets"][s] for s in SETS)
    assert miner["steel"]["ramp"] == "copper" and miner["copper"]["ramp"] == "copper_hi" and miner["castiron"]["ramp"] == "iron"
    assert lum(miner["copper"]["targets"][2]) > lum(miner["steel"]["targets"][2]), "the Miner's accent copper is brighter than its body copper"
    assert [base[r]["ramp"] for r in ("steel", "copper", "concrete", "castiron", "glass")] == ["steel", "copper", "concrete", "iron", "glass"]
    assert smelter["concrete"]["ramp"] == "brick" and smelter["steel"]["ramp"] == "steel"
    assert assembler["steel"]["ramp"] == "teal" and assembler["concrete"]["ramp"] == "concrete"
    brick_light = smelter["concrete"]["targets"][2]
    assert brick_light[0] > brick_light[2], "brick is warm"
    teal_light = assembler["steel"]["targets"][2]
    assert teal_light[1] > teal_light[0], "teal has green above red"


def test_cast_iron_is_darker_warmer_and_rougher_than_steel(ramps):
    steel = ramps["sets"]["base"]["steel"]
    iron = ramps["sets"]["base"]["castiron"]
    for band in range(4):
        assert lum(iron["targets"][band]) < lum(steel["targets"][band]), "band %d is darker" % band
        assert iron["targets"][band][0] > iron["targets"][band][2], "band %d is warm" % band
        assert steel["targets"][band][0] < steel["targets"][band][2], "band %d of steel is cool" % band
    iron_span = lum(iron["targets"][2]) / lum(iron["targets"][0])
    steel_span = lum(steel["targets"][2]) / lum(steel["targets"][0])
    assert iron_span < steel_span, "rougher: narrower steps"
    assert lum(iron["targets"][3]) / lum(iron["targets"][2]) < 1.1, "rougher: no bright polish strip"
    assert iron["rim"] > steel["rim"], "the strongest rim weight"
    assert iron["rim"] == 1.0


def test_the_copper_row_keeps_its_steep_light_to_mid_step_and_concrete_stays_compressed(ramps):
    copper = ramps["sets"]["base"]["copper"]["targets"]
    concrete = ramps["sets"]["base"]["concrete"]["targets"]
    steel = ramps["sets"]["base"]["steel"]["targets"]
    assert lum(copper[2]) / lum(copper[1]) >= 1.4
    assert lum(concrete[2]) / lum(concrete[0]) < lum(steel[2]) / lum(steel[0])


def test_the_json_files_are_lf_and_the_unity_copies_are_byte_equal_to_the_exports():
    for name in ("r1-ramps.json",):
        assert b"\r" not in (EXPORT / name).read_bytes()
    assert b"\r" not in (R1 / "manifest.json").read_bytes()
    for s in SETS:
        name = "f007-c-r1-%s-ramp.png" % s
        unity = UNITY_MESH / name
        assert unity.exists(), "run the F007CArtIntegration import step: " + name
        assert unity.read_bytes() == (EXPORT / name).read_bytes(), name
