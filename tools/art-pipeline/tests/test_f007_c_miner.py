"""T626 (F007 direction C): the committed first machine (Miner, stage 0) under `art-source/f007/prototype/C/miner/`: the `mesh-export` checks on the committed GLB (unit and scale, pivot, triangle
count, material and variant counts, shadow-caster flag, named nodes and draw budget), the manifest, the node data, the ramp structure, the provenance (reviewedBy records the independent Art Director
review) and the generated-text guard. The Blender regeneration test is skipped when Blender 5.2.1 is not installed. The silhouette IoU runs through the Unity render step
(`Assets/IdleFactory/Tests/PlayMode/F007/F007CMinerRenderTests.cs`), not here."""
import hashlib
import json
import os
import struct
from pathlib import Path

import pytest

from art_pipeline import checks_v2 as c2
from art_pipeline import mesh_export as me
from art_pipeline import render_hd as rh
from art_pipeline.provenance import missing_provenance_fields, v2_provenance_problems

REPO = Path(__file__).resolve().parents[3]
MINER = REPO / "art-source" / "f007" / "prototype" / "C" / "miner"
EXPORT = MINER / "export"
ASSET = "f007-c-miner"
PARAMS = MINER / "miner-mesh.params.json"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v3.blend"


@pytest.fixture(scope="module")
def params():
    return json.loads(PARAMS.read_text(encoding="utf-8"))


@pytest.fixture(scope="module")
def manifest():
    return json.loads((MINER / "manifest.json").read_text(encoding="utf-8"))


@pytest.fixture(scope="module")
def sidecar():
    return json.loads((EXPORT / (ASSET + ".mesh-sidecar.json")).read_text(encoding="utf-8"))


@pytest.fixture(scope="module")
def summary():
    return c2.read_gltf_summary(EXPORT / (ASSET + ".glb"))


def test_the_committed_glb_passes_every_mesh_export_check_with_the_c_limits(params, sidecar, summary):
    results = me.check_export(params, EXPORT / (ASSET + ".glb"), sidecar)
    assert all(r.passed for r in results), [(r.name, r.details) for r in results if not r.passed]
    names = {r.name for r in results}
    assert {"mesh_unit_scale", "mesh_pivot", "mesh_triangles", "mesh_materials_variants", "mesh_shadow_caster", "mesh_nodes"} <= names
    assert summary["triangles"] <= 3000 and summary["materials"] == 1 and summary["primitives"] == 3


def test_the_glb_known_answers(summary):
    assert summary["triangles"] == 1556
    assert [round(v, 3) for v in summary["min"]] == [-0.69, 0.0, -1.423]
    assert [round(v, 3) for v in summary["max"]] == [0.69, 1.01, 1.423]      # glTF Y-up: the Miner is 1.01 high, 1.38 wide and 2.85 long; footprint centre and ground at the origin
    assert all(sc == [1, 1, 1] for sc in summary["nodeScales"])
    for node in ("Body", "Carriage", "Spinner", "RailStart", "RailEnd", "SpinnerPivot", "LampWork", "IndicatorAnchor"):
        assert node in summary["nodeNames"], node


def test_the_checks_fail_when_the_asset_breaks_the_budget_the_sidecar_lies_or_a_node_is_missing(params, sidecar, summary):
    by = {r.name: r for r in c2.check_mesh_export(summary, sidecar, {"maxTriangles": 1000})}
    assert not by["mesh_triangles"].passed
    by = {r.name: r for r in c2.check_mesh_export(summary, {**sidecar, "variants": 3}, {"maxVariants": 2})}
    assert not by["mesh_materials_variants"].passed
    by = {r.name: r for r in c2.check_mesh_export(summary, {**sidecar, "shadowCaster": "no"})}
    assert not by["mesh_shadow_caster"].passed
    by = {r.name: r for r in c2.check_mesh_export({**summary, "min": [-0.69, 0.2, -1.423]}, sidecar)}
    assert not by["mesh_pivot"].passed, "a mesh that floats above the ground fails the pivot check"
    assert not c2.check_mesh_nodes(summary, ["Body", "NoSuchNode"]).passed
    assert not c2.check_mesh_nodes(summary, ["Body"], max_primitives=2).passed, "three primitives exceed a budget of two draws"
    assert c2.check_mesh_nodes(summary, params["requiredNodes"], 3).passed


def test_the_shadow_caster_flag_is_off_because_the_blob_is_the_only_shadow(sidecar, manifest):
    assert sidecar["shadowCaster"] is False and manifest["shadowCaster"] is False


def test_the_manifest_row_lists_the_export_and_every_file_matches_its_hash(manifest):
    assert manifest["look"] == "F007-C" and manifest["route"] == "mesh-export" and manifest["pipeline"] == "v2-prototype"
    assert manifest["triangles"] == 1556 and manifest["materials"] == 1 and manifest["variants"] == 2
    assert manifest["unitsPerWorldUnit"] == 1.0
    for row in manifest["files"]:
        assert hashlib.sha256((MINER / row["file"]).read_bytes()).hexdigest() == row["sha256"], row["file"]
    assert {Path(r["file"]).name for r in manifest["files"]} >= {ASSET + ".fbx", ASSET + ".glb", ASSET + ".albedo.png", ASSET + ".emissive.png", ASSET + ".blob.png", "f007-c-ramp.png"}


def test_the_node_data_carries_the_rail_the_pivot_and_the_anchors_inside_the_body(manifest):
    nodes = manifest["nodes"]
    rail = manifest["rail"]
    assert rail["sMin"] == 0.52 and rail["sMax"] == 1.0 and rail["length"] == pytest.approx(1.772, abs=1e-3)
    assert nodes["RailStart"][2] > nodes["RailEnd"][2], "the rail slopes down from the mast head to the bit guide"
    lo, hi = manifest["boundsMin"], manifest["boundsMax"]
    for anchor in ("IndicatorAnchor", "LampWork"):
        x, y, z = manifest["indicatorAnchor"] if anchor == "IndicatorAnchor" else manifest["lampAnchor"]
        assert lo[0] - 0.7 <= x <= hi[0] + 0.7 and lo[1] - 0.01 <= z <= hi[1] + 0.01, anchor      # Blender x/y/z: the anchor lies on the machine's footprint and height


def test_the_swatch_atlas_the_emissive_mask_and_the_ramp_have_the_documented_layout(manifest):
    def size(path):
        data = path.read_bytes()
        assert data[:8] == b"\x89PNG\r\n\x1a\n"
        return struct.unpack(">II", data[16:24])

    sw = manifest["swatches"]
    assert size(EXPORT / (ASSET + ".albedo.png")) == (sw["columns"] * sw["px"], sw["rows"] * sw["px"])
    assert size(EXPORT / (ASSET + ".emissive.png")) == (sw["columns"] * sw["px"], sw["rows"] * sw["px"])
    assert size(EXPORT / "f007-c-ramp.png") == (4, len(manifest["rampRows"]))
    assert manifest["rampRows"] == ["steel", "copper", "concrete", "castiron", "glass"]
    assert 2 * len(sw["order"]) <= sw["columns"] * sw["rows"]


def _y(c):
    return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]


def test_the_ramp_rows_have_the_step_ratios_of_brief_c_section_3(manifest):
    ramp = manifest["ramp"]
    ratios = {name: (_y(r["light"]) / _y(r["mid"]), _y(r["mid"]) / _y(r["shade"])) for name, r in ramp.items()}
    assert 1.2 <= ratios["steel"][0] <= 1.4 and 1.2 <= ratios["steel"][1] <= 1.4                # even steps about 1.3:1
    assert 1.45 <= ratios["copper"][0] <= 1.75                                                   # steep light-to-mid step about 1.6:1
    assert 1.05 <= ratios["concrete"][0] <= 1.2 and 1.05 <= ratios["concrete"][1] <= 1.2         # compressed, about 1.12:1
    assert 1.08 <= ratios["castiron"][0] <= 1.25 and 1.08 <= ratios["castiron"][1] <= 1.25       # dark and narrow, about 1.15:1
    assert ramp["castiron"]["rim"] == max(r["rim"] for r in ramp.values()), "cast iron has the strongest rim"
    assert ramp["concrete"]["rim"] == min(r["rim"] for r in ramp.values()), "concrete has the weakest rim"
    assert all(_y(r["shade"]) > 0.3 for r in ramp.values()), "no band goes to black: the shader additionally floors the result at Y 0.045"


def test_the_check_report_passes_and_records_reproducibility_and_memory():
    report = json.loads((MINER / "check-report.json").read_text(encoding="utf-8"))
    assert report["passed"] is True
    rows = {r["name"]: r for r in report["assets"][ASSET]}
    assert {"mesh_unit_scale", "mesh_pivot", "mesh_triangles", "mesh_materials_variants", "mesh_shadow_caster", "mesh_nodes", "reproducibility", "texture_memory",
            "c_ramp_step_ratios", "c_texture_sizes", "provenance_v2"} <= set(rows) | {"provenance_v2"}
    assert rows["reproducibility"]["passed"] and all(rows["reproducibility"]["details"]["equal"].values())
    mem = rows["texture_memory"]["details"]
    assert mem["bytes"] + mem["meshDataBytes"] < 8 * 1024 * 1024 and mem["setPassMaterials"] == ["body"]


def test_the_provenance_is_complete_names_the_brief_and_stays_unreviewed_until_an_independent_review():
    prov = json.loads((MINER / "provenance.json").read_text(encoding="utf-8"))
    assert [m for m in missing_provenance_fields(prov, "mesh-export", for_manifest=True) if not m.startswith("reviewedBy")] == []
    assert v2_provenance_problems(prov, for_manifest=True) == []
    assert prov["look"] == "F007-C" and prov["pipeline"] == "v2-prototype" and prov["route"] == "mesh-export"
    assert prov["artBibleVersion"] == "none (prototype brief)" and prov["artDirectionBrief"]["path"].endswith("reviews/directions/C.md")
    assert prov["rigVersion"]["version"] == "rig-v3" and hashlib.sha256(RIG.read_bytes()).hexdigest() == prov["rigVersion"]["sha256"]
    assert prov["generatedTextures"] == [] and "ComfyUI was not used" in prov["trainingDataNote"]
    review = prov["reviewedBy"]
    assert review["verdict"] == "APPROVE_WITH_CONDITIONS" and review["role"].startswith("Art Director") and review["date"] == "2026-12-01"
    assert review["commit"] == "b444bdbc1eb2ad21ed31b8d462405c0506ddbcef" and review["session"]
    assert review["conditions"][0]["id"] == "F1" and review["conditions"][0]["resolved"].startswith("ddc2e705")
    assert "not a fidelity proof" in review["silhouetteReference"] and review["knownGaps"] == ["F2", "F4", "F6"]
    assert sum(g.startswith(("F2 ", "F4 ", "F6 ")) for g in prov["knownGaps"]) == 3
    assert prov["knownGaps"] and "Direction B's Miner" in prov["modelReuse"]
    assert "clay" in prov["clayFrameDiagnostic"].lower() and "no score" in prov["clayFrameDiagnostic"].lower()
    for out in prov["outputs"]:
        assert hashlib.sha256((REPO / out["path"]).read_bytes()).hexdigest() == out["sha256"], out["path"]
    for src in prov["sources"]:
        assert hashlib.sha256((REPO / src["path"]).read_bytes()).hexdigest() == src["sha256"], src["path"]


def test_every_hashed_text_file_is_lf_and_every_writer_of_one_forces_lf():
    # T649: git stores *.json and *.py with eol=lf; hashes of CRLF working-tree bytes fail on a fresh checkout.
    prov = json.loads((MINER / "provenance.json").read_text(encoding="utf-8"))
    for entry in prov["outputs"] + prov["sources"]:
        if entry["path"].endswith((".json", ".py")):
            assert b"\r\n" not in (REPO / entry["path"]).read_bytes(), entry["path"] + " has CRLF line endings; its recorded hash would not match git's LF blob"
    writers = [REPO / "tools" / "art-pipeline" / "blender" / "export_mesh.py", REPO / "tools" / "art-pipeline" / "art_pipeline" / "mesh_export.py", MINER / "pipeline_miner.py", MINER / "miner_mesh_build.py"]
    for path in writers:
        for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            if ('"w"' in line and "open(" in line) or (".write_text(" in line and "json.dumps" in line):
                assert 'newline="\\n"' in line, "%s:%d writes text without newline=\"\\n\"" % (path.name, number)


def test_the_driver_carries_the_recorded_review_so_the_provenance_stays_regenerable():
    driver = (MINER / "pipeline_miner.py").read_text(encoding="utf-8")
    assert "REVIEWED_BY = {" in driver and '"reviewedBy": REVIEWED_BY,' in driver
    assert json.loads((MINER / "provenance.json").read_text(encoding="utf-8"))["reviewedBy"]["commit"] in driver


@pytest.mark.skipif(not Path(rh.blender_exe()).exists(), reason="Blender 5.2.1 not installed; the committed-output tests above still run")
def test_regenerating_the_export_with_headless_blender_gives_byte_equal_geometry_and_textures(tmp_path):
    assert me.run(PARAMS, tmp_path) == 0
    for name in (ASSET + ".glb", ASSET + ".albedo.png", ASSET + ".emissive.png", ASSET + ".blob.png", "f007-c-ramp.png", ASSET + ".nodes.json", ASSET + ".mesh-sidecar.json"):
        assert hashlib.sha256((tmp_path / name).read_bytes()).hexdigest() == hashlib.sha256((EXPORT / name).read_bytes()).hexdigest(), name
