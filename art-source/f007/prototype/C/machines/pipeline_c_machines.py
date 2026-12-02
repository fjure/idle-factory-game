"""F007 direction C, T627: driver of the remaining C machines on the `mesh-export` route of art pipeline v2.

  uv run --project tools/art-pipeline python art-source/f007/prototype/C/machines/pipeline_c_machines.py [--only smelter,press] [--review-only]

For every machine of `MACHINES` it writes `params/<id>.params.json`, runs headless Blender twice through `art_pipeline.mesh_export` (`c_machines_build.py` builds the subject, `tools/art-pipeline/blender/export_mesh.py`
exports it), runs the mesh-export checks with the C limits of brief C section 3, this driver's asset checks (one material, the shared swatch and ramp files of the Miner, the node contract, the rail data) and the
reproducibility comparison of the two exports, then writes `<id>/` (FBX for Unity, GLB for the checks, the blob, the node data, `manifest.json`, `provenance.json`, `check-report.json`). A failing check blocks
the manifest and the provenance. Every machine uses the T626 Miner's atlas, emissive mask and ramp (`../miner/export`), whose hashes are recorded as `sharedTextures`; no new texture is generated.
The silhouette IoU of a mesh needs a Unity render step (`Assets/IdleFactory/Tests/PlayMode/F007/F007CMachinesRenderTests.cs` renders every machine in one fixed frame and, with IDLEFACTORY_WRITE_REFERENCE=1, writes
`reference/silhouette-<id>.png` and `silhouette-iou.json`); pytest and the Edit Mode tests recompute the pairwise IoU from those committed masks.
`reviewedBy` is the REVIEWED_BY constant below (`{}` until the independent Art Director review is recorded in its own commit). `--review-only` applies it, and the hashes of the sources, to the committed provenance
without an export: it refuses to run when an output changed.
"""
import hashlib
import json
import shutil
import struct
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[4]
sys.path.insert(0, str(REPO / "tools" / "art-pipeline"))

from art_pipeline import checks_v2 as c2  # noqa: E402
from art_pipeline import mesh_export as me  # noqa: E402
from art_pipeline.checks import CheckResult, build_report, write_report  # noqa: E402
from art_pipeline.provenance import v2_provenance_problems  # noqa: E402

MINER = HERE.parent / "miner"
BRIEF = {"path": "specs/007-stylized-industrial-visual-reboot/reviews/directions/C.md",
         "version": "C-brief draft with the owner answers of 2026-11-29 (checkpoint 1) and 2026-11-30 (T643)"}

# The independent Art Director review of commit 245d19a0 (2026-12-02), recorded in its own commit after it happened (the T618/T622 pattern); the three conditions were fixed in the remediation commit
# 159abff6f3f452c4ff825c22bfedb2beb46e5540, the carried items are merged into every family's knownGaps by `--review-only`.
REVIEWED_COMMIT = "245d19a0f8be43208b982d3ec21d7ab3a61b4f56"
REMEDIATION_COMMIT = "159abff6f3f452c4ff825c22bfedb2beb46e5540"
F1 = ("F1 fixed in 159abff6: the Press glyph lay over the ram and column sweep (about 8.7 percent of the plate). The profile carries ONE glyph centre for all ten machines (CueAnchors is per profile, the indicator path reads it), "
      "so a per-machine override was not possible without plumbing; the render test now caps the Assembler and the Miner family at 4 percent of the plate and names the Press as the one exception at 10 percent, the numbers were re-run.")
F3 = "F3 fixed in 159abff6: the stopped Smelter shows only a thin amber sliver and reads cold; the generated knownGap now says so and that the lamps-on running state carries the heat read."
F6 = "F6 fixed in 159abff6: the builder wrote _ClayColor 0.5 against the committed 0.75; F007CArtIntegration.ClayGrey is now 0.75 and an Edit Mode test compares it with F007CClay.mat."
REVIEW_SUMMARY = "Art Director in review (Medium/Sonnet) with Technical Art lens, 2026-12-02: APPROVED WITH CONDITIONS on 245d19a0."
REVIEWED_BY = {m: {"role": "Art Director (independent reviewer, Technical Artist secondary lens)", "session": "separate Art Director session (Medium/Sonnet)", "commit": REVIEWED_COMMIT,
                   "date": "2026-12-02", "verdict": "APPROVE_WITH_CONDITIONS", "summary": REVIEW_SUMMARY, "conditions": ["F1", "F3", "F6"], "conditionsResolved": [F1, F3, F6],
                   "remediationCommit": REMEDIATION_COMMIT, "carried": ["F2", "F4", "F5", "F7", "F8"]}
               for m in ("smelter", "press", "assembler", "depot-empty", "depot-low", "depot-high", "depot-full", "miner-s1", "miner-t1")}
# Carried, non-blocking items, per family (the T622 pattern); appended to the knownGaps by `--review-only`.
CARRIED = {
    "F2": "Art Director F2 (carried, non-blocking): the Smelter sets its emissive tint on the view's own material instance (the shared toon material gives a pale yellow mouth), which is one more material instance per Smelter view; re-check the SetPass count in T628.",
    "F4": "Art Director F4 (carried, non-blocking): the T626 findings F2, F4 and F6 (rim only on bevels, faint lamp pool, edge wear as geometry) stay open.",
    "F5": "Art Director F5 (carried, non-blocking): finish tier 1 is a finish change only (same shape as stage 0); the owner confirms on the device that colour alone reads as a tier.",
    "F7": "Art Director F7 (carried, non-blocking): the Press loop holds the ram at the top for a fifth of the loop and dwells at the bottom, so evenly spaced whole-frame samples repeat poses; the contact-sheet samples now use the phases 0, 4.5, 6 and 10.5.",
    "F8": "Art Director F8 (carried, non-blocking): the evidence that Depot HIGH and FULL separate at fit-all is pixel counts (3489 px between HIGH and FULL, 652 px of silhouette beyond HIGH) and captures; the owner judges it on the device.",
}
REVIEW_GAPS = {"smelter": ["F2", "F4"], "press": ["F4", "F7"], "assembler": ["F4"], "depot": ["F4", "F8"], "miner-s1": ["F4"], "miner-t1": ["F4", "F5"]}

# machine id -> (asset id, F007 key of the machine, machine definition id, stage, finish tier, motion profile)
MACHINES = {
    "smelter": ("f007-c-smelter", "F003-MACHINE-SMELTER", "smelter", 0, 0, "smelter"),
    "press": ("f007-c-press", "F003-MACHINE-PRESS", "press", 0, 0, "press"),
    "assembler": ("f007-c-assembler", "F003-MACHINE-ASSEMBLER", "assembler", 0, 0, "assembler"),
    "depot-empty": ("f007-c-depot-empty", "F007-C-DEPOT-EMPTY", "depot", 0, 0, "none"),
    "depot-low": ("f007-c-depot-low", "F007-C-DEPOT-LOW", "depot", 0, 0, "none"),
    "depot-high": ("f007-c-depot-high", "F007-C-DEPOT-HIGH", "depot", 0, 0, "none"),
    "depot-full": ("f007-c-depot-full", "F007-C-DEPOT-FULL", "depot", 0, 0, "none"),
    "miner-s1": ("f007-c-miner-s1", "F007-C-MACHINE-MINER-S1", "miner", 1, 0, "miner"),
    "miner-t1": ("f007-c-miner-t1", "F007-C-MACHINE-MINER-T1", "miner", 0, 1, "miner"),
}
MOVING = {"smelter", "press", "assembler", "miner-s1", "miner-t1"}
#: The one upgrade glyph centre of look C in F006 art pixels from the footprint pivot (y up); the profile constant `F007CArtIntegration.UpgradeGlyphCentre*` and every manifest carry the same value (a test compares them).
UPGRADE_GLYPH_F006_PX = [14, 3]
STABLE = (".glb", ".nodes.json", ".blob.png", ".mesh-sidecar.json")

GAPS = {
    "smelter": ["The glow of the mouth is the amber emissive lens swatch (a flat mask, no flicker); its brightness follows the lamp level of the machine state, so a stopped smelter dims. Real heat shimmer, sparks and smoke are effect-path work (T628).",
                "The vent cap on the stack and the sliding door are the two moving parts. The door rest pose (frame 0, the stopped and reduced-motion still) leaves only a thin amber sliver of the mouth open, so a stopped Smelter reads cold; the heat read is carried by the lamps-on running state (the amber mouth at lamp level 1, 226 px in the render test), not by the rest pose."],
    "press": ["The ram, the flywheel and the columns are plain geometry; there is no deformation and no steam or spark effect (effect path, T628).",
              "The flywheel stands on the left side of the frame and is partly hidden by the back frame at the 30 degree view; its spokes are the only readable turn cue."],
    "assembler": ["The pick arm and the turntable are generic (no recipe-specific item is shown on the belt or the turntable); item sprites belong to the world integration (T628).",
                  "The gantry beam and the rear posts are thin at fit-all scale; the trolley travel is readable but small."],
    "depot": ["The heap is a low-poly cone with a lighter cap and four lumps; it is not a physical pile and has no per-item stacking.",
              "HIGH and FULL are told apart by the heap above the rim, the overspill lumps on the plinth and the lit full lamp on the kerb; the owner judges the separation on the device at fit-all."],
    "miner-s1": ["Stage 1 adds the twin stack, the canopy, the rear radiator, a side skirt and a mast lamp on the same footprint and motion as stage 0; the stage badge of the future production art may replace the added parts."],
    "miner-t1": ["Finish tier 1 changes materials only (copper and oxide on the engine, mast, bumper, kerb and trims); geometry and silhouette equal stage 0 by design, so the tier shows as colour, not as shape."],
}
COMMON_GAPS = [
    "Every machine shares the Miner's swatch atlas and ramp (no per-machine texture): tints and ramp rows are the ones of brief C section 3.",
    "The silhouette aliasing and edge crawl metric at fit-all scale is a device measurement (owner, checkpoint 2); with MSAA off the mesh edge is a hard stair-step.",
    "Open from T626 and not touched here: F2 (the rim is a fresnel term, so it shows on bevels and cylinders only), F4 (the lamp pool on the floor is faint), F6 (edge wear is bevel geometry, no painted mask; blob, plate and floor are placeholders).",
]
DECISIONS = [
    "One material, one atlas: every C machine is Body (static), optionally Carriage and Spinner, all on the Miner's material, so a profile of ten machines still draws with one SetPass per machine type.",
    "Per-machine motion: Smelter door slides on the front face and the vent cap turns (60 degree symmetry); Press ram drops vertically and the flywheel turns (90 degree symmetry); Assembler trolley travels along x and the turntable turns (90 degree symmetry). No machine reuses the Miner's feed rail motion.",
    "Rest pose = frame 0 = the exported pose: reduced motion and every non-running state hold it (checkpoint-2 finding 2); the Depot has no motion.",
    "Depot fill states are four exports of one bunker: the heap height, the overspill and the full lamp differ; the bunker, its lamp and its indicator pad are identical.",
    "Miner stage 1 and finish tier 1 keep the stage 0 pivot (the recorded shift of the stage 0 export) so that they replace the Miner on the same plate.",
]


def sha(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def glb_json(path: Path) -> dict:
    data = path.read_bytes()
    length = struct.unpack_from("<I", data, 12)[0]
    return json.loads(data[20:20 + length].decode("utf-8"))


def required_nodes(machine: str):
    base = ["Body", "LampWork", "IndicatorAnchor"]
    if machine in MOVING:
        base += ["Carriage", "Spinner", "RailStart", "RailEnd", "SpinnerPivot"]
        if machine in ("smelter", "press", "assembler"):
            base += ["SpinnerAxis"]
    return base


def params_for(machine: str) -> dict:
    asset, key, definition, stage, tier, _motion = MACHINES[machine]
    return {
        "assetId": asset, "machineDefinitionId": definition, "machine": machine, "key": key, "look": "F007-C", "pipeline": "v2-prototype", "stage": stage, "finishTier": tier,
        "builder": "art-source/f007/prototype/C/machines/c_machines_build.py", "variants": 2, "shadowCaster": False, "lods": 1, "blobMargin": 0.35,
        "limits": {"maxTriangles": 3000, "maxMaterials": 1, "maxVariants": 2, "maxPrimitives": 3 if machine in MOVING else 1},
        "requiredNodes": required_nodes(machine),
        "textureFormat": {"android": "ASTC_6x6 (the Miner's albedo swatches), ASTC_4x4 (its emissive mask), uncompressed RGBA32 (its ramp, 4 x 5); ASTC_6x6 blob",
                          "windows": "BC7 (the Miner's albedo swatches and emissive mask), uncompressed RGBA32 (its ramp, 4 x 5); BC7 blob"},
        "artDirectionBrief": BRIEF, "artBibleVersion": "none (prototype brief)", "generatedTextures": [],
    }


def asset_checks(machine: str, out: Path, nodes: dict) -> list:
    asset = MACHINES[machine][0]
    doc = glb_json(out / (asset + ".glb"))
    results = []
    prims = sum(len(m["primitives"]) for m in doc.get("meshes", []))
    results.append(CheckResult("c_one_material_one_draw_per_part", len(doc.get("materials", [])) == 1 and prims == (3 if machine in MOVING else 1), {"materials": len(doc.get("materials", [])), "primitives": prims}))
    names = {n.get("name") for n in doc.get("nodes", [])}
    moving_nodes = {"Carriage", "Spinner"}
    results.append(CheckResult("c_node_contract", set(required_nodes(machine)) <= names and (machine in MOVING or not (names & moving_nodes)), {"nodes": sorted(n for n in names if n)}))
    accessors = doc.get("accessors", [])
    uv_ok = True
    for mesh in doc.get("meshes", []):
        for prim in mesh["primitives"]:
            for attr in ("TEXCOORD_0", "TEXCOORD_1"):
                if attr not in prim["attributes"]:
                    uv_ok = False
    results.append(CheckResult("c_both_uv_sets_present", uv_ok, {"note": "the UVs are swatch and ramp centres by construction (build script), so they lie inside 0..1"}))
    vertices = sum(accessors[p["attributes"]["POSITION"]]["count"] for m in doc.get("meshes", []) for p in m["primitives"])
    indices = sum(accessors[p["indices"]]["count"] for m in doc.get("meshes", []) for p in m["primitives"] if "indices" in p)
    mesh_bytes = vertices * (12 + 12 + 8 + 8) + indices * 2
    results.append(CheckResult("c_mesh_memory_within_the_world_art_budget", mesh_bytes <= 8 * 1024 * 1024, {"meshDataBytes": mesh_bytes, "vertices": vertices, "indices": indices}))
    if machine in MOVING:
        rail = nodes["rail"]
        motion = nodes["motion"]
        results.append(CheckResult("c_rail_has_length_and_the_rest_pose_is_on_the_rail", rail["length"] > 0.3 and 0.0 <= motion["sRest"] <= 1.0 and 0.0 <= motion["sMin"] < motion["sMax"] <= 1.0, {"rail": rail, "motion": motion}))
    return results


def shared_textures() -> list:
    files = ["f007-c-miner.albedo.png", "f007-c-miner.emissive.png", "f007-c-ramp.png"]
    return [{"path": "art-source/f007/prototype/C/miner/export/" + f, "sha256": sha(MINER / "export" / f)} for f in files]


def build_machine(machine: str) -> int:
    asset, key, definition, stage, tier, motion = MACHINES[machine]
    params_path = HERE / "params" / (machine + ".params.json")
    params = params_for(machine)
    params_path.parent.mkdir(exist_ok=True)
    params_path.write_text(json.dumps(params, indent=2, sort_keys=True) + "\n", encoding="utf-8", newline="\n")
    tmp = Path(tempfile.mkdtemp(prefix="t627-" + machine + "-"))
    try:
        first, second = tmp / "first", tmp / "second"
        for out in (first, second):
            if me.run(params_path, out) != 0:
                print("export of " + machine + " failed its mesh-export checks")
                return 1
        nodes = json.loads((first / (asset + ".nodes.json")).read_text(encoding="utf-8"))
        sidecar = json.loads((first / (asset + ".mesh-sidecar.json")).read_text(encoding="utf-8"))
        results = list(me.check_export(params, first / (asset + ".glb"), sidecar))
        results += asset_checks(machine, first, nodes)
        same = {asset + s: sha(first / (asset + s)) == sha(second / (asset + s)) for s in STABLE}
        results.append(CheckResult("reproducibility", all(same.values()), {"filesCompared": sorted(same), "equal": same,
                                                                           "note": "the FBX header carries a creation timestamp, so the FBX is compared by its geometry through the GLB, not by hash"}))
        report = build_report({asset: results}, [])
        folder = HERE / machine
        folder.mkdir(exist_ok=True)
        write_report(str(folder / "check-report.json"), report)
        if not report["passed"]:
            for r in results:
                if not r.passed:
                    print("FAIL", machine, r.name, r.details)
            return 1

        files = [asset + ".fbx"] + [asset + s for s in STABLE] + [asset + ".mesh-info.json"]
        keep_fbx = None
        if (folder / (asset + ".fbx")).exists() and all((folder / (asset + s)).exists() and sha(folder / (asset + s)) == sha(first / (asset + s)) for s in STABLE):
            keep_fbx = (folder / (asset + ".fbx")).read_bytes()
        for f in files:
            shutil.copyfile(first / f, folder / f)
        if keep_fbx is not None:
            (folder / (asset + ".fbx")).write_bytes(keep_fbx)

        info = json.loads((first / (asset + ".mesh-info.json")).read_text(encoding="utf-8"))
        summary = c2.read_gltf_summary(first / (asset + ".glb"))
        manifest = {
            "assetId": asset, "machineId": machine, "machineDefinitionId": definition, "key": key, "look": params["look"], "stage": stage, "finishTier": tier, "pipeline": params["pipeline"],
            "route": "mesh-export", "provenanceRef": "provenance.json", "unitsPerWorldUnit": 1.0, "triangles": summary["triangles"], "materials": summary["materials"], "variants": params["variants"],
            "shadowCaster": params["shadowCaster"], "boundsMin": [round(v, 5) for v in summary["min"]], "boundsMax": [round(v, 5) for v in summary["max"]],
            "nodes": nodes["nodes"], "motion": nodes["motion"], "rail": nodes.get("rail"), "blobPx": nodes["blobPx"], "sharedTextures": shared_textures(),
            "indicatorAnchor": nodes["nodes"]["IndicatorAnchor"], "upgradeGlyphAnchorF006Px": UPGRADE_GLYPH_F006_PX, "lampAnchor": nodes["nodes"]["LampWork"],
            "files": [{"file": f, "sha256": sha(folder / f)} for f in files if not f.endswith(".mesh-info.json")],
        }
        (folder / "manifest.json").write_text(json.dumps(manifest, indent=2, sort_keys=True) + "\n", encoding="utf-8", newline="\n")

        sources = [{"path": "art-source/f007/prototype/C/machines/" + n, "sha256": sha(HERE / n)} for n in ("c_machines_build.py", "pipeline_c_machines.py", "params/" + machine + ".params.json")]
        sources.append({"path": "art-source/f007/prototype/C/miner/miner_mesh_build.py", "sha256": sha(MINER / "miner_mesh_build.py")})
        sources.append({"path": "art-source/f007/prototype/C/miner/export/f007-c-miner.nodes.json", "sha256": sha(MINER / "export" / "f007-c-miner.nodes.json")})
        sources.append({"path": "tools/art-pipeline/blender/export_mesh.py", "sha256": sha(REPO / "tools" / "art-pipeline" / "blender" / "export_mesh.py")})
        prov = me.build_mesh_provenance(params, info)
        family = "depot" if machine.startswith("depot-") else machine
        prov.update({
            "assetId": asset, "revision": 1, "sources": sources, "touchUp": [],
            "pixelPass": {"note": "not applicable: the mesh-export route has no pixel pass; the textures are the Miner's exact swatches"},
            "license": "authored: project-owned procedural model and scripts, no third-party material",
            "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on this route (ComfyUI was not used)",
            "producedBy": "3D and Render Artist with Technical Artist, MAQA T627 (Claude Sonnet 5.5, Medium tier)",
            "reviewedBy": REVIEWED_BY.get(machine, {}), "candidateSelection": "none: one deterministic export, no candidates", "briefVersion": BRIEF["version"], "pipelineRoute": "mesh-export",
            "renderEnv": {"note": "headless Blender, no render: geometry, UV layouts and node data only; the textures are the T626 Miner's"},
            "sharedTextures": shared_textures(), "generatedTextures": [],
            "modelReuse": "Direction B's Miner via the T626 C Miner (stage 1 and finish tier 1 only); the Smelter, Press, Assembler and Depot are new models with their own silhouettes and motions.",
            "clayFrameDiagnostic": "Diagnostic tag only (owner decision Q10), no score. The clay frame is rendered in Unity from the exact exported mesh with F007CClay by F007CMachinesRenderTests (IDLEFACTORY_SHOWCASE_SHOTS).",
            "decisions": DECISIONS, "knownGaps": GAPS[family] + COMMON_GAPS,
        })
        problems = v2_provenance_problems(prov, for_manifest=True)
        if problems:
            print("provenance problems:", problems)
            return 1
        prov["outputs"] = [{"path": "art-source/f007/prototype/C/machines/" + machine + "/" + f, "sha256": sha(folder / f)} for f in files]
        (folder / "provenance.json").write_text(json.dumps(prov, indent=2, sort_keys=True) + "\n", encoding="utf-8", newline="\n")
        print("T627", machine, "export done:", summary["triangles"], "triangles")
        return 0
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


def review_only() -> int:
    """Applies REVIEWED_BY and the current source hashes to the committed provenance without an export; refuses when an output changed."""
    for machine in MACHINES:
        folder = HERE / machine
        path = folder / "provenance.json"
        prov = json.loads(path.read_text(encoding="utf-8"))
        for out in prov["outputs"]:
            if sha(REPO / out["path"]) != out["sha256"]:
                print("an output changed, this is not a review-only run:", out["path"])
                return 1
        for src in prov["sources"]:
            src["sha256"] = sha(REPO / src["path"])
        prov["reviewedBy"] = REVIEWED_BY.get(machine, {})
        family = "depot" if machine.startswith("depot-") else machine
        gaps = [g for g in prov["knownGaps"] if not g.startswith("Art Director F")]
        prov["knownGaps"] = gaps + [CARRIED[f] for f in REVIEW_GAPS[family]]
        path.write_text(json.dumps(prov, indent=2, sort_keys=True) + "\n", encoding="utf-8", newline="\n")
    print("T627 review metadata applied to", len(MACHINES), "provenance files")
    return 0


def main(argv) -> int:
    if "--review-only" in argv:
        return review_only()
    only = list(MACHINES)
    if "--only" in argv:
        only = argv[argv.index("--only") + 1].split(",")
    for machine in only:
        code = build_machine(machine)
        if code != 0:
            return code
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
