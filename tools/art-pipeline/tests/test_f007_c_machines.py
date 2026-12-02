"""T627 (F007 direction C): the remaining machines under `art-source/f007/prototype/C/machines/`: Smelter, Press, Assembler, the Depot in four fill states, Miner stage 1 and finish tier 1. Tests the mesh-export
checks on every committed GLB, the manifests and hashes, the node contract and the motion data, the shared textures of the T626 Miner, the provenance (reviewedBy stays `{}` until the independent Art Director review
is recorded in its own commit) and, through the Unity render step, the silhouette IoU: the masks that `F007CMachinesRenderTests` renders and commits are recomputed here, pair by pair, against the 0.70 limit and the
committed table. The Blender regeneration test is skipped when Blender is not installed."""
import hashlib
import json
from pathlib import Path

import pytest
from PIL import Image

from art_pipeline import checks_v2 as c2
from art_pipeline import mesh_export as me
from art_pipeline import render_hd as rh
from art_pipeline.provenance import v2_provenance_problems

REPO = Path(__file__).resolve().parents[3]
C = REPO / "art-source" / "f007" / "prototype" / "C"
MACHINES = C / "machines"
MINER = C / "miner"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v3.blend"
NEW = ["smelter", "press", "assembler", "depot-empty", "depot-low", "depot-high", "depot-full", "miner-s1", "miner-t1"]
MOVING = ["smelter", "press", "assembler", "miner-s1", "miner-t1"]
ALL_IDS = ["miner", "miner-s1", "miner-t1", "smelter", "press", "assembler", "depot-empty", "depot-low", "depot-high", "depot-full"]
KEYS = {"smelter": "F003-MACHINE-SMELTER", "press": "F003-MACHINE-PRESS", "assembler": "F003-MACHINE-ASSEMBLER", "depot-empty": "F007-C-DEPOT-EMPTY", "depot-low": "F007-C-DEPOT-LOW",
        "depot-high": "F007-C-DEPOT-HIGH", "depot-full": "F007-C-DEPOT-FULL", "miner-s1": "F007-C-MACHINE-MINER-S1", "miner-t1": "F007-C-MACHINE-MINER-T1"}
LIMIT = 0.70


def asset(machine):
    return "f007-c-" + machine


def manifest(machine):
    return json.loads((MACHINES / machine / "manifest.json").read_text(encoding="utf-8"))


def nodes(machine):
    return json.loads((MACHINES / machine / (asset(machine) + ".nodes.json")).read_text(encoding="utf-8"))


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


@pytest.mark.parametrize("machine", NEW)
def test_the_committed_glb_passes_every_mesh_export_check_with_the_c_limits(machine):
    params = json.loads((MACHINES / "params" / (machine + ".params.json")).read_text(encoding="utf-8"))
    sidecar = json.loads((MACHINES / machine / (asset(machine) + ".mesh-sidecar.json")).read_text(encoding="utf-8"))
    results = me.check_export(params, MACHINES / machine / (asset(machine) + ".glb"), sidecar)
    failing = [(r.name, r.details) for r in results if not r.passed]
    assert failing == [], machine
    assert params["limits"]["maxTriangles"] == 3000 and params["limits"]["maxMaterials"] == 1 and sidecar["shadowCaster"] is False
    report = json.loads((MACHINES / machine / "check-report.json").read_text(encoding="utf-8"))
    assert report["passed"] is True
    names = [r["name"] for r in report["assets"][asset(machine)]]
    assert "reproducibility" in names and "c_node_contract" in names and "c_mesh_memory_within_the_world_art_budget" in names
    assert all(r["passed"] for r in report["assets"][asset(machine)])


@pytest.mark.parametrize("machine", NEW)
def test_the_manifest_lists_the_export_and_every_file_matches_its_hash(machine):
    man = manifest(machine)
    assert man["assetId"] == asset(machine) and man["look"] == "F007-C" and man["key"] == KEYS[machine] and man["route"] == "mesh-export"
    assert man["materials"] == 1 and man["variants"] <= 2 and man["triangles"] <= 3000 and man["shadowCaster"] is False
    for row in man["files"]:
        assert sha(MACHINES / machine / row["file"]) == row["sha256"], row["file"]
    assert {r["file"] for r in man["files"]} >= {asset(machine) + ".fbx", asset(machine) + ".glb", asset(machine) + ".nodes.json", asset(machine) + ".blob.png"}
    for tex in man["sharedTextures"]:
        assert sha(REPO / tex["path"]) == tex["sha256"] and tex["path"].startswith("art-source/f007/prototype/C/miner/export/")


@pytest.mark.parametrize("machine", NEW)
def test_every_manifest_carries_the_one_upgrade_glyph_centre_of_the_driver_and_the_integration_constant(machine):
    anchor = manifest(machine)["upgradeGlyphAnchorF006Px"]
    assert anchor == [14, 3]
    integration = (REPO / "Assets" / "IdleFactory" / "Editor" / "Art" / "F007CArtIntegration.cs").read_text(encoding="utf-8")
    assert "UpgradeGlyphCentreXF006Pixels = %d;" % anchor[0] in integration and "UpgradeGlyphCentreYF006Pixels = %d;" % anchor[1] in integration
    assert "UPGRADE_GLYPH_F006_PX = %s" % anchor in (MACHINES / "pipeline_c_machines.py").read_text(encoding="utf-8")


@pytest.mark.parametrize("machine", NEW)
def test_the_node_contract_and_the_motion_data(machine):
    data = nodes(machine)
    summary = c2.read_gltf_summary(MACHINES / machine / (asset(machine) + ".glb"))
    names = set(summary["nodeNames"])
    assert {"Body", "LampWork", "IndicatorAnchor"} <= names
    if machine in MOVING:
        assert {"Carriage", "Spinner", "RailStart", "RailEnd", "SpinnerPivot"} <= names
        assert summary["primitives"] == 3
        rail = data["rail"]
        assert rail["length"] > 0.3 and rail["sMin"] < rail["sMax"] and 0.0 <= rail["sRest"] <= 1.0
        if machine in ("smelter", "press", "assembler"):
            assert "SpinnerAxis" in names
    else:
        assert not ({"Carriage", "Spinner"} & names) and summary["primitives"] == 1 and data["motion"]["profile"] == "none"
    lo, hi = data["boundsMin"], data["boundsMax"]
    for name, pos in data["nodes"].items():
        assert lo[0] - 0.9 <= pos[0] <= hi[0] + 0.9, (machine, name)
    lamp, indicator = data["nodes"]["LampWork"], data["nodes"]["IndicatorAnchor"]
    assert lo[2] < lamp[2] <= hi[2] and lo[2] < indicator[2] <= hi[2]


def test_every_machine_type_has_its_own_motion_and_the_miner_variants_keep_the_miner_motion_and_pivot():
    profiles = {m: nodes(m)["motion"]["profile"] for m in MOVING}
    assert profiles == {"smelter": "smelter", "press": "press", "assembler": "assembler", "miner-s1": "miner", "miner-t1": "miner"}
    rails = {m: tuple(round(v, 3) for v in nodes(m)["rail"]["start"] + nodes(m)["rail"]["end"]) for m in ("smelter", "press", "assembler")}
    assert len(set(rails.values())) == 3, "no new machine reuses another's rail"
    stage0 = json.loads((MINER / "export" / "f007-c-miner.nodes.json").read_text(encoding="utf-8"))
    for variant in ("miner-s1", "miner-t1"):
        data = nodes(variant)
        assert data["shift"] == stage0["shift"], "the stage and the tier keep the stage 0 pivot"
        for name in ("RailStart", "RailEnd", "SpinnerPivot", "LampWork"):
            assert data["nodes"][name] == pytest.approx(stage0["nodes"][name], abs=1e-6), (variant, name)
        assert data["rail"]["sMin"] == stage0["rail"]["sMin"] and data["rail"]["sMax"] == stage0["rail"]["sMax"]
    assert nodes("miner-t1")["triangles"] == stage0["triangles"], "the finish tier changes materials, not geometry"
    assert nodes("miner-s1")["triangles"] > stage0["triangles"]


def test_the_depot_states_share_the_bunker_lamp_and_pad_and_differ_in_the_heap():
    states = ["depot-empty", "depot-low", "depot-high", "depot-full"]
    tris = [nodes(s)["triangles"] for s in states]
    assert tris[0] < tris[1] and tris[2] <= tris[3] and len(set(tris)) >= 3
    base = nodes(states[0])["nodes"]
    for s in states[1:]:
        assert nodes(s)["nodes"] == base, "the lamp and the indicator anchor are the same in every fill state"
    assert nodes("depot-full")["boundsMax"][2] >= nodes("depot-high")["boundsMax"][2]


def test_the_machines_use_the_miner_swatch_atlas_and_ramp_and_generate_no_texture():
    for machine in NEW:
        prov = json.loads((MACHINES / machine / "provenance.json").read_text(encoding="utf-8"))
        assert prov["generatedTextures"] == [] and "ComfyUI was not used" in prov["trainingDataNote"]
        assert [t["path"].split("/")[-1] for t in prov["sharedTextures"]] == ["f007-c-miner.albedo.png", "f007-c-miner.emissive.png", "f007-c-ramp.png"]
        assert not list((MACHINES / machine).glob("*.albedo.png")) and not list((MACHINES / machine).glob("*ramp*"))


# ---------------------------------------------------------------------------------------------------- silhouette IoU through the Unity render step

W, H = 540, 1205


def mask(machine):
    # Unity reads texture rows bottom-up and 1205 is odd, so the 2 x 2 blocks of the half-resolution mask must start from the bottom row too
    img = Image.open(MACHINES / "reference" / ("silhouette-" + machine + ".png")).convert("L").transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    assert img.size == (W, H)
    return [v > 127 for v in img.getdata()]


def half(m):
    out = []
    for y in range(H // 2):
        for x in range(W // 2):
            i = 2 * y * W + 2 * x
            out.append(m[i] or m[i + 1] or m[i + W] or m[i + W + 1])
    return out


def iou(a, b):
    inter = sum(1 for x, y in zip(a, b) if x and y)
    union = sum(1 for x, y in zip(a, b) if x or y)
    return inter / union if union else 1.0


def type_of(machine):
    return "depot" if machine.startswith("depot") else "miner" if machine.startswith("miner") else machine


@pytest.fixture(scope="module")
def masks():
    return {m: mask(m) for m in ALL_IDS}


def test_the_reference_masks_are_the_render_of_every_machine_and_cover_a_visible_part_of_the_frame(masks):
    for m, data in masks.items():
        assert sum(data) > W * H // 120, m


def test_every_pair_of_machine_types_overlaps_by_at_most_seventy_percent_at_scales_one_and_one_half_and_the_table_matches(masks):
    table = json.loads((MACHINES / "silhouette-iou.json").read_text(encoding="utf-8"))
    assert table["limit"] == LIMIT and table["ids"] == ALL_IDS
    halves = {m: half(v) for m, v in masks.items()}
    for scale, source in (("1.0", masks), ("0.5", halves)):
        worst = {}
        for i, a in enumerate(ALL_IDS):
            for b in ALL_IDS[i + 1:]:
                if type_of(a) == type_of(b):
                    continue
                pair = "/".join(sorted((type_of(a), type_of(b))))
                worst[pair] = max(worst.get(pair, 0.0), iou(source[a], source[b]))
        assert set(worst) == set(table["scales"][scale]["worstPerPair"]), scale
        for pair, value in worst.items():
            assert value <= LIMIT, "%s at scale %s: %.4f" % (pair, scale, value)
            assert value == pytest.approx(table["scales"][scale]["worstPerPair"][pair], abs=1e-4), (pair, scale)
        assert max(worst.values()) == pytest.approx(table["scales"][scale]["worst"], abs=1e-4)


def test_five_machine_types_exist_and_each_has_a_silhouette_of_its_own(masks):
    assert {type_of(m) for m in ALL_IDS} == {"miner", "smelter", "press", "assembler", "depot"}


# ---------------------------------------------------------------------------------------------------- provenance

def test_the_provenance_of_every_machine_is_complete_and_the_review_is_recorded():
    driver = (MACHINES / "pipeline_c_machines.py").read_text(encoding="utf-8")
    for machine in NEW:
        prov = json.loads((MACHINES / machine / "provenance.json").read_text(encoding="utf-8"))
        assert v2_provenance_problems(prov, for_manifest=True) == [], machine
        assert prov["look"] == "F007-C" and prov["pipeline"] == "v2-prototype" and prov["route"] == "mesh-export"
        assert prov["artBibleVersion"] == "none (prototype brief)" and prov["artDirectionBrief"]["path"].endswith("reviews/directions/C.md")
        assert prov["rigVersion"]["version"] == "rig-v3" and sha(RIG) == prov["rigVersion"]["sha256"]
        review = prov["reviewedBy"]
        assert review["verdict"] == "APPROVE_WITH_CONDITIONS" and review["role"].startswith("Art Director") and review["date"] == "2026-12-02"
        assert review["commit"] == "245d19a0f8be43208b982d3ec21d7ab3a61b4f56" and review["remediationCommit"] == "159abff6f3f452c4ff825c22bfedb2beb46e5540" and review["conditions"] == ["F1", "F3", "F6"]
        assert "APPROVED WITH CONDITIONS on 245d19a0" in review["summary"] and review["carried"] == ["F2", "F4", "F5", "F7", "F8"]
        assert [c[:2] for c in review["conditionsResolved"]] == ["F1", "F3", "F6"] and all("fixed in" in c for c in review["conditionsResolved"])
        assert any(g.startswith("Art Director F4") for g in prov["knownGaps"]), machine
        assert prov["knownGaps"] and prov["decisions"] and prov["briefVersion"]
        assert all(g[:80] in driver for g in prov["knownGaps"]) and all(d[:80] in driver for d in prov["decisions"]), "gaps and decisions are generated by the driver"
        assert prov["tools"]["blender"]["version"] and prov["parameters"]["builder"]["sha256"] == sha(MACHINES / "c_machines_build.py")
        for out in prov["outputs"]:
            assert sha(REPO / out["path"]) == out["sha256"], out["path"]
        for src in prov["sources"]:
            assert sha(REPO / src["path"]) == src["sha256"], src["path"]
            if src["path"].endswith((".json", ".py")):
                assert b"\r\n" not in (REPO / src["path"]).read_bytes(), src["path"]


def test_the_carried_review_items_are_in_the_family_known_gaps_the_way_the_b_machines_do():
    expect = {"smelter": ["F2", "F4"], "press": ["F4", "F7"], "assembler": ["F4"], "depot-empty": ["F4", "F8"], "depot-low": ["F4", "F8"], "depot-high": ["F4", "F8"], "depot-full": ["F4", "F8"],
              "miner-s1": ["F4"], "miner-t1": ["F4", "F5"]}
    for machine, ids in expect.items():
        prov = json.loads((MACHINES / machine / "provenance.json").read_text(encoding="utf-8"))
        carried = [g[13:15] for g in prov["knownGaps"] if g.startswith("Art Director F")]
        assert carried == ids, machine
    smelter = json.loads((MACHINES / "smelter" / "provenance.json").read_text(encoding="utf-8"))
    assert any("thin amber sliver" in g and "reads cold" in g for g in smelter["knownGaps"])


def test_the_driver_can_record_the_review_later_without_an_export():
    driver = (MACHINES / "pipeline_c_machines.py").read_text(encoding="utf-8")
    assert "--review-only" in driver and "REVIEWED_BY = {m:" in driver and '"reviewedBy": REVIEWED_BY.get(machine, {})' in driver
    for line in driver.splitlines():
        if ("write_text(" in line and "json.dumps" in line):
            assert 'newline="\\n"' in line, line


def test_the_builder_reuses_the_miner_material_layout_and_names_no_comfyui_step():
    text = (MACHINES / "c_machines_build.py").read_text(encoding="utf-8")
    assert "import miner_mesh_build as mb" in text and "ComfyUI" not in text.replace("no generated texture", "")
    assert "Art/F007/Prototype" not in text


@pytest.mark.skipif(not Path(rh.blender_exe()).exists(), reason="Blender not installed; the committed-output tests above still run")
def test_regenerating_the_smelter_and_the_depot_with_headless_blender_gives_byte_equal_geometry_and_data(tmp_path):
    for machine in ("smelter", "depot-full"):
        out = tmp_path / machine
        assert me.run(MACHINES / "params" / (machine + ".params.json"), out) == 0
        for suffix in (".glb", ".nodes.json", ".blob.png", ".mesh-sidecar.json"):
            name = asset(machine) + suffix
            assert sha(out / name) == sha(MACHINES / machine / name), name
