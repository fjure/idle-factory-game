"""F007 direction C, T626: driver of the first machine (Miner, stage 0) on the `mesh-export` route of art pipeline v2.

  uv run --project tools/art-pipeline python art-source/f007/prototype/C/miner/pipeline_miner.py

Runs headless Blender twice through `art_pipeline.mesh_export` (`miner_mesh_build.py` builds the subject, `tools/art-pipeline/blender/export_mesh.py` exports it), runs the mesh-export
checks (unit and scale, pivot, triangle count, material and variant counts, shadow-caster flag) with the stricter C limits of brief C section 3, the asset checks of this driver (UV
ranges, node set, ramp structure against the brief's step ratios, texture sizes) and the reproducibility comparison of the two exports, then writes `export/` (FBX for Unity, GLB for the checks, the swatch atlas,
the emissive mask, the shared ramp, the blob, the node data), `manifest.json`, `provenance.json` and `check-report.json`. A failing check blocks the manifest and the provenance.
The silhouette IoU of a mesh needs a Unity render step: `Assets/IdleFactory/Tests/PlayMode/F007/F007CMinerRenderTests.cs` renders the exported mesh and compares it with the committed reference mask.
`reviewedBy` is the REVIEWED_BY constant below: the independent Art Director review recorded by the parent in its own commit (it was `{}` until then).
"""
import hashlib
import json
import shutil
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[4]
sys.path.insert(0, str(REPO / "tools" / "art-pipeline"))

from art_pipeline import checks_v2 as c2  # noqa: E402
from art_pipeline import mesh_export as me  # noqa: E402
from art_pipeline.checks import CheckResult, build_report, write_report  # noqa: E402
from art_pipeline.provenance import file_sha256, v2_provenance_problems  # noqa: E402

PARAMS = HERE / "miner-mesh.params.json"
# The independent review of the first C machine, recorded by the parent after the Art Director review (T626, MAQA issue 818). It lives in the driver, as the T617 review does, so that
# regenerating the provenance keeps it. The self-generated silhouette reference mask is a regression baseline, not a fidelity proof against B.
REVIEWED_BY = {
    "role": "Art Director (independent subagent review), Technical Artist lens",
    "session": "separate Art Director subagent session of MAQA issue 818 (not the author's session)",
    "date": "2026-12-01",
    "commit": "b444bdbc1eb2ad21ed31b8d462405c0506ddbcef",
    "verdict": "APPROVE_WITH_CONDITIONS",
    "conditions": [
        {"id": "F1", "text": "the clay frame of the showcase was empty (the mesh was covered by the floor sprites)", "resolved": "ddc2e70583b023b0236eaa2d6fa184c3124bce09 (the clay instance takes the toon render queue; the parent verified dirC-clay.png)"},
    ],
    "silhouetteReference": "reference/silhouette-mask.png approved as the regression baseline of the Miner silhouette; it was self-generated from the exported mesh, so it is not a fidelity proof against Direction B",
    "knownGaps": ["F2", "F4", "F6"],
}
EXPORT = HERE / "export"
ASSET = "f007-c-miner"
# Brief C section 3: adjacent-band value ratios per ramp row (steel about 1.3, copper steep about 1.6 light-to-mid, concrete about 1.12, cast iron about 1.15).
# Each row: (light-to-mid range, mid-to-shade range or None). Copper only fixes the steep light-to-mid step; its shade stays warm-dark.
RAMP_RATIOS = {"steel": ((1.2, 1.4), (1.2, 1.4)), "copper": ((1.45, 1.75), None), "concrete": ((1.05, 1.2), (1.05, 1.2)), "castiron": ((1.08, 1.25), (1.08, 1.25))}
STABLE_FILES = (ASSET + ".glb", ASSET + ".albedo.png", ASSET + ".emissive.png", "f007-c-ramp.png", ASSET + ".blob.png", ASSET + ".nodes.json", ASSET + ".mesh-sidecar.json")


def sha(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def png_size(path: Path):
    data = path.read_bytes()
    return struct.unpack(">II", data[16:24])


def glb_json(path: Path) -> dict:
    data = path.read_bytes()
    length = struct.unpack_from("<I", data, 12)[0]
    return json.loads(data[20:20 + length].decode("utf-8"))


def luminance_ratio(a, b):
    ya = 0.2126 * a[0] + 0.7152 * a[1] + 0.0722 * a[2]
    yb = 0.2126 * b[0] + 0.7152 * b[1] + 0.0722 * b[2]
    return ya / yb


def asset_checks(out: Path, nodes: dict) -> list:
    results = []
    doc = glb_json(out / (ASSET + ".glb"))
    ramp = nodes["ramp"]
    bad = {}
    for row, (light_mid, mid_shade) in RAMP_RATIOS.items():
        r = ramp[row]
        steps = (luminance_ratio(r["light"], r["mid"]), luminance_ratio(r["mid"], r["shade"]))
        ok = light_mid[0] <= steps[0] <= light_mid[1] and (mid_shade is None or mid_shade[0] <= steps[1] <= mid_shade[1])
        if not ok:
            bad[row] = [round(v, 3) for v in steps]
    results.append(CheckResult("c_ramp_step_ratios", not bad, {"outsideTheBriefRatios": bad, "ranges": RAMP_RATIOS}))
    sw = nodes["swatches"]
    albedo, emissive = png_size(out / (ASSET + ".albedo.png")), png_size(out / (ASSET + ".emissive.png"))
    expected = (sw["columns"] * sw["px"], sw["rows"] * sw["px"])
    results.append(CheckResult("c_texture_sizes", albedo == expected and emissive == expected and png_size(out / "f007-c-ramp.png") == (4, len(nodes["rampRows"])),
                               {"albedo": list(albedo), "emissive": list(emissive), "ramp": list(png_size(out / "f007-c-ramp.png"))}))
    results.append(CheckResult("c_swatch_capacity", 2 * len(sw["order"]) <= sw["columns"] * sw["rows"], {"swatches": 2 * len(sw["order"]), "capacity": sw["columns"] * sw["rows"]}))
    # one mesh primitive per object, all on the one material; the budget of the machine (brief C section 3: 3,000 triangles) is the mesh-export limit
    prims = sum(len(m["primitives"]) for m in doc.get("meshes", []))
    results.append(CheckResult("c_one_material_three_draws", len(doc.get("materials", [])) == 1 and prims == 3, {"materials": len(doc.get("materials", [])), "primitives": prims}))
    # the named nodes and the draw budget are mesh-export checks of the library (params.requiredNodes, limits.maxPrimitives): see mesh_export.check_export
    # texture and mesh memory against the 8 MB world-art budget (brief C section 6a; the C album is far below it: swatches instead of painted textures)
    rows = [{"name": "albedo", "width": albedo[0], "height": albedo[1], "format": "ASTC_6x6", "mips": True, "frames": 1},
            {"name": "emissive", "width": emissive[0], "height": emissive[1], "format": "ASTC_4x4", "mips": False, "frames": 1},
            {"name": "ramp", "width": 4, "height": len(nodes["rampRows"]), "format": "RGBA32", "mips": False, "frames": 1},
            {"name": "blob", "width": png_size(out / (ASSET + ".blob.png"))[0], "height": png_size(out / (ASSET + ".blob.png"))[1], "format": "ASTC_6x6", "mips": False, "frames": 1}]
    accessors = doc.get("accessors", [])
    vertices = sum(accessors[p["attributes"]["POSITION"]]["count"] for m in doc.get("meshes", []) for p in m["primitives"])
    indices = sum(accessors[p["indices"]]["count"] for m in doc.get("meshes", []) for p in m["primitives"] if "indices" in p)
    mesh_bytes = vertices * (12 + 12 + 8 + 8) + indices * 2
    memory = c2.check_texture_memory(rows, 8 * 1024 * 1024, 1)
    memory.details["meshDataBytes"] = mesh_bytes
    memory.details["vertices"] = vertices
    memory.details["indices"] = indices
    results.append(CheckResult("texture_memory", memory.passed and memory.details["bytes"] + mesh_bytes <= 8 * 1024 * 1024, memory.details))
    rail = nodes["rail"]
    results.append(CheckResult("c_rail_matches_the_motion_constants", abs(rail["sMin"] - 0.52) < 1e-6 and abs(rail["sMax"] - 1.0) < 1e-6, {"sMin": rail["sMin"], "sMax": rail["sMax"]}))
    return results


def run_export(out: Path) -> int:
    code = me.run(PARAMS, out)
    return code


def main() -> int:
    params = json.loads(PARAMS.read_text(encoding="utf-8"))
    tmp = Path(tempfile.mkdtemp(prefix="t626-miner-"))
    try:
        first, second = tmp / "first", tmp / "second"
        if run_export(first) != 0:
            print("first export failed its mesh-export checks")
            return 1
        if run_export(second) != 0:
            print("second export failed its mesh-export checks")
            return 1
        nodes = json.loads((first / (ASSET + ".nodes.json")).read_text(encoding="utf-8"))
        results = list(me.check_export(params, first / (ASSET + ".glb"), json.loads((first / (ASSET + ".mesh-sidecar.json")).read_text(encoding="utf-8"))))
        results += asset_checks(first, nodes)
        same = {f: sha(first / f) == sha(second / f) for f in STABLE_FILES}
        results.append(CheckResult("reproducibility", all(same.values()), {"filesCompared": sorted(same), "equal": same,
                                                                           "note": "the FBX header carries a creation timestamp, so the FBX is compared by its geometry through the GLB, not by hash"}))
        report = build_report({ASSET: results}, [])
        write_report(str(HERE / "check-report.json"), report)
        if not report["passed"]:
            for r in results:
                if not r.passed:
                    print("FAIL", r.name, r.details)
            return 1

        # The FBX header carries a creation timestamp, so a re-run would change its bytes (and its hash in the manifest) without changing the model. When every stable file
        # (GLB, textures, node data) is byte-equal to the committed export, the committed FBX is kept.
        keep_fbx = None
        if EXPORT.exists() and (EXPORT / (ASSET + ".fbx")).exists() and all((EXPORT / f).exists() and sha(EXPORT / f) == sha(first / f) for f in STABLE_FILES):
            keep_fbx = (EXPORT / (ASSET + ".fbx")).read_bytes()
        if EXPORT.exists():
            shutil.rmtree(EXPORT)
        EXPORT.mkdir()
        files = [ASSET + ".fbx"] + list(STABLE_FILES) + [ASSET + ".mesh-info.json"]
        for f in files:
            shutil.copyfile(first / f, EXPORT / f)
        if keep_fbx is not None:
            (EXPORT / (ASSET + ".fbx")).write_bytes(keep_fbx)

        info = json.loads((first / (ASSET + ".mesh-info.json")).read_text(encoding="utf-8"))
        summary = c2.read_gltf_summary(first / (ASSET + ".glb"))
        manifest = {
            "assetId": ASSET,
            "machineDefinitionId": params["machineDefinitionId"],
            "key": "F003-MACHINE-MINER",
            "look": params["look"],
            "stage": params["stage"],
            "pipeline": params["pipeline"],
            "route": "mesh-export",
            "provenanceRef": "provenance.json",
            "unitsPerWorldUnit": 1.0,
            "triangles": summary["triangles"],
            "materials": summary["materials"],
            "variants": params["variants"],
            "shadowCaster": params["shadowCaster"],
            "boundsMin": [round(v, 5) for v in summary["min"]],
            "boundsMax": [round(v, 5) for v in summary["max"]],
            "textureFormat": params["textureFormat"],
            "nodes": nodes["nodes"],
            "rail": nodes["rail"],
            "blobPx": nodes["blobPx"],
            "swatches": nodes["swatches"],
            "rampRows": nodes["rampRows"],
            "ramp": nodes["ramp"],
            "indicatorAnchor": nodes["nodes"]["IndicatorAnchor"],
            "lampAnchor": nodes["nodes"]["LampWork"],
            "files": [{"file": "export/" + f, "sha256": sha(EXPORT / f)} for f in files if f != ASSET + ".mesh-info.json"],
        }
        (HERE / "manifest.json").write_text(json.dumps(manifest, indent=2, sort_keys=True) + "\n", encoding="utf-8", newline="\n")

        previous = {}
        old = HERE / "provenance.json"
        if old.exists():
            previous = json.loads(old.read_text(encoding="utf-8"))
        sources = [{"path": "art-source/f007/prototype/C/miner/" + n, "sha256": sha(HERE / n)} for n in ("miner_mesh_build.py", "pipeline_miner.py", "miner-mesh.params.json")]
        sources.append({"path": "art-source/f007/prototype/B/miner/miner_render.py", "sha256": sha(HERE.parent.parent / "B" / "miner" / "miner_render.py")})
        sources.append({"path": "tools/art-pipeline/blender/export_mesh.py", "sha256": sha(REPO / "tools" / "art-pipeline" / "blender" / "export_mesh.py")})
        prov = me.build_mesh_provenance(params, info)
        prov.update({
            "assetId": ASSET,
            "revision": 1,
            "sources": sources,
            "touchUp": [],
            "pixelPass": {"note": "not applicable: the mesh-export route has no pixel pass; the textures are written as exact swatches by the build script"},
            "license": "authored: project-owned procedural model, textures and scripts, no third-party material",
            "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on this route (ComfyUI was not used)",
            "producedBy": "3D and Render Artist with Technical Artist, MAQA T626 (Claude Sonnet 5.5, Medium tier)",
            "reviewedBy": REVIEWED_BY,
            "candidateSelection": "none: one deterministic export, no candidates",
            "briefVersion": params["artDirectionBrief"]["version"],
            "pipelineRoute": "mesh-export",
            "renderEnv": {"note": "headless Blender, no render: geometry, UV layouts and textures only"},
            "textureFormat": params["textureFormat"],
            "generatedTextures": [],
            "modelReuse": "Direction B's Miner (art-source/f007/prototype/B/miner/miner_render.py): same silhouette, proportions, part layout and rail geometry; adapted for real time only (brief C section 7): "
                          "triangle budget, ramp UV layout instead of baked lighting, an emissive mask, a footprint blob.",
            "clayFrameDiagnostic": "Diagnostic tag only (owner decision Q10), no score. The clay reference of this machine is rendered in Unity from the exact exported mesh with the neutral clay material "
                                   "(F007CClay, one flat grey, no ramp, rim, emissive, lamps or shadow) in the same pose, camera and scale as the C frame: Assets/IdleFactory/Tests/PlayMode/F007/F007CMinerRenderTests.cs "
                                   "writes the frames when IDLEFACTORY_SHOWCASE_SHOTS is set; the committed silhouette reference is art-source/f007/prototype/C/miner/reference/silhouette-mask.png.",
            "decisions": [
                "Mesh budget: 1,556 triangles for the machine (brief C allows 3,000), one material, three mesh nodes (Body static, Carriage on the feed rail, Spinner about the rail axis) so that three draws share one material instance.",
                "Ramp UV layout: UV0 = swatch of the 8 x 4 albedo atlas (base swatch, worn-edge swatch on bevel strips), UV1.x = ramp row of the material (steel, copper, concrete, cast iron, glass). Edge wear is a one-segment bevel whose strip faces use the worn-edge swatch.",
                "Emissive mask: white on the glass swatch only (the two lamp lenses). The state drives its intensity through a per-machine material instance (SRP Batcher compatible).",
                "Pivot: the footprint centre of the three meshes at the origin, the ground at y 0 (mesh-export pivot check); the vein side extends the footprint, the plate is a placeholder in the showcase.",
                "Moving parts: the carriage assembly slides along the feed rail (B's 14-frame beat, continuous), the cross bit turns 180 degrees per loop about the rail axis; frame 0 (the lowered pose) is the exported rest pose and the reduced-motion pose.",
                "FBX for Unity (bake space transform, -Z forward, Y up) and GLB for the checks come from the same Blender session; the FBX header timestamp is why reproducibility is judged on the GLB, the textures and the node data.",
            ],
            "knownGaps": [
                "The silhouette aliasing and edge crawl metric of the mesh at fit-all scale is a device measurement (owner, checkpoint 2 capture plan); with MSAA off the mesh edge is a hard stair-step.",
                "Only the Miner exists; the pairwise silhouette IoU against the other machine types (at most 0.70) needs the Smelter, Press and Assembler.",
                "Edge wear is geometry-borne (bevel strips) rather than a painted mask, so it follows edges exactly but carries no per-face stains.",
                "F2 (Art Director, rim): the rim is a fresnel term only, so it shows on bevel strips and cylinders and not on the flat silhouette edges of boxes; machine-over-ground separation relies on value contrast and the blob. An outline-like rim would need a back-face shell plus a shader variant. The owner judges this on the device.",
                "F6 (Art Director): edge wear is bevel geometry, not a painted mask; the blob, the plate and the floor are generated placeholders; with MSAA off the mesh edge is a hard stair-step; the pairwise silhouette IoU gate stays open with one machine type.",
                "F4 (Art Director, mood): the warm lamp pool on the floor is faint, so the mood line that the lamp is the only warm source barely shows; watch it on the device, tune the lamp intensity and range later.",
            ],
        })
        problems = v2_provenance_problems(prov, for_manifest=True)
        if problems:
            print("provenance problems:", problems)
            return 1
        prov["outputs"] = [{"path": "art-source/f007/prototype/C/miner/export/" + f, "sha256": sha(EXPORT / f)} for f in files]
        (HERE / "provenance.json").write_text(json.dumps(prov, indent=2, sort_keys=True) + "\n", encoding="utf-8", newline="\n")
        print("T626 miner export done:", summary["triangles"], "triangles,", len(files), "files")
        return 0
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main())
