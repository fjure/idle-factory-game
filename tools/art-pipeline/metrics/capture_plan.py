"""Capture plan of the F006 baseline cells (research R08, FR-011, FR-011a, FR-012) for the T603 capture driver.

    python -m metrics.capture_plan <fixtures.json> <plan.json> [--repeat <stem>]
    python -m metrics.capture_plan <fixtures.json> <plan.json> --matrix --commit <sha> [--looks F006,A,B,C] [--repeat <stem>]
    python -m metrics.capture_plan <fixtures.json> <plan.json> --motion --commit <sha>

The plan is the driver's input (`F007BaselineCapturePlayerTests`, environment variable IDLEFACTORY_T603_SPEC). One job per class variant and factory state:
emuP, emuL, tabL, phoneP-card at 100 % and 200 % text (machine card open), phoneL640 at 100 % and 200 % text. `--repeat` adds a second capture of one cell
(stem + "-repeat") for the determinism check; `--repeat all` repeats every cell, a comma list repeats those cells. A repeat is compared and never committed.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

LOOK = "F006"
GEOMETRY = "same"

# class key -> (width, height, dpi, input, text scales, card open, profile description)
CLASSES = {
    "emuP": (1080, 2400, 420.0, "touch", (100,), False, "emulator class, touch 420 dpi (R08)"),
    "emuL": (2400, 1080, 420.0, "touch", (100,), False, "emulator class landscape, touch 420 dpi"),
    "tabL": (2560, 1600, 276.0, "touch", (100,), False, "tablet class, touch 276 dpi (assumed: R08 gives no dpi; the 7 mm rule decides the panel scale)"),
    "phoneP-card": (720, 1280, 320.0, "touch", (100, 200), True, "phone portrait, touch 320 dpi (R08), machine card open"),
    "phoneL640": (640, 360, 160.0, "touch", (100, 200), False, "phone landscape minimum-height class, touch 160 dpi (1 pt per px)"),
}


def stem_of(cls: str, text: int, state: str) -> str:
    return f"{LOOK}-{GEOMETRY}-{cls}-t{text}-{state}"


MATRIX_LOOKS = ("F006", "A", "B", "C")
DIRECTIONS = ("A", "B", "C")
REDUCED_CLASS = "phoneL640"


def matrix_variants() -> list[tuple[str, str, str, int, str]]:
    """(look, geometry, class, text scale, state) of every cell of the R08 matrix and its 640 x 360 reduced check: F006 in the same geometry only, each
    direction in both geometries over the four FR-011 classes (phoneP-card at 100 % and 200 %) and both states (70 cells), plus per direction the reduced
    check (dense state, 100 % and 200 % text, proposed geometry)."""
    cells = []
    for look in MATRIX_LOOKS:
        for geometry in (("same",) if look == "F006" else ("same", "proposed")):
            for cls, spec in CLASSES.items():
                if cls == REDUCED_CLASS:
                    continue
                for text in spec[4]:
                    for state in ("partial", "dense"):
                        cells.append((look, geometry, cls, text, state))
    for look in DIRECTIONS:
        for text in CLASSES[REDUCED_CLASS][4]:
            cells.append((look, "proposed", REDUCED_CLASS, text, "dense"))
    return cells


def build_matrix_plan(fixtures: dict, commit: str, looks: tuple[str, ...] = MATRIX_LOOKS, repeat: str | None = None) -> dict:
    """The T615 plan: one job per cell of `matrix_variants()` for the wanted looks. `commit` is the commit under capture (the F006 cells keep the commit pinned in fixtures.json
    only when they are re-captured from it; pass the F006 baseline commit for those with `--looks F006`)."""
    base = build_plan(fixtures)
    template = {(j["cls"], j["textScale"], j["state"]): j for j in base["jobs"]}
    wanted = set() if not repeat else ({"all"} if repeat == "all" else {r for r in repeat.split(",") if r})
    jobs = []
    for look, geometry, cls, text, state in matrix_variants():
        if look not in looks:
            continue
        job = {**template[(cls, text, state)]}
        job.update(look=look, geometry=geometry, commit=commit, stem=f"{look}-{geometry}-{cls}-t{text}-{state}")
        job["profile"] = f"{look} look, {geometry} geometry; " + job["profile"]
        jobs.append(job)
        if "all" in wanted or job["stem"] in wanted:
            jobs.append({**job, "stem": job["stem"] + "-repeat"})
    missing = wanted - {"all"} - {j["stem"] for j in jobs}
    if missing:
        raise SystemExit(f"--repeat names no cell of the plan: {sorted(missing)}")
    return {"schema": 1, "jobs": jobs}


EXTRA_CELLS = (("F006", "same"), ("C", "proposed"))
EXTRA_CLASSES = ("emuP", "phoneP-card")


def build_extra_plan(fixtures: dict, commit: str, repeat: str | None = None) -> dict:
    """T661 supplement: the empty-factory and the waiting/inactive-machine states for F006 (same geometry) and C (proposed), on emuP and phoneP-card at 100 % text."""
    states = [s for s in ("empty", "waiting") if s in fixtures["states"]]
    base = build_plan(fixtures)
    template = {(j["cls"], j["textScale"]): j for j in base["jobs"] if j["state"] == "dense"}
    wanted = {r for r in (repeat or "").split(",") if r}
    jobs = []
    for state in states:
        fx = fixtures["states"][state]
        for look, geometry in EXTRA_CELLS:
            for cls in EXTRA_CLASSES:
                job = {**template[(cls, 100)]}
                job.update(look=look, geometry=geometry, commit=commit, stem=f"{look}-{geometry}-{cls}-t100-{state}", state=state, seed=fx["seed"], stage=fx["stage"],
                           cardSlot=fx["cardSlot"], slots=fx["slots"], notes=f"fixtures.json seed {fx['seed']}; {fx['occupied']} occupied, stage {fx['stage']}; T661 supplement state {state}")
                job["profile"] = f"{look} look, {geometry} geometry; " + template[(cls, 100)]["profile"]
                jobs.append(job)
                if job["stem"] in wanted:
                    jobs.append({**job, "stem": job["stem"] + "-repeat"})
    return {"schema": 1, "jobs": jobs}


MOTION_FPS = 30
MOTION_FRAMES = 300  # 10 s at 30 fps
STRIP_FRAMES = 60  # 2 s at 30 fps: the APNG strip of the animated process
REDUCED_FRAMES = 301  # frames 0, 150 and 300 = 0, 5 and 10 s (SC-010)
REDUCED_EVERY = 150
MOTION_CLASSES = (("emuP", 100), ("phoneP-card", 100))


def build_motion_plan(fixtures: dict, commit: str) -> dict:
    """The T629 motion plan, dense state, from the real run camera (the driver's `FactoryCamera` with the shipped framing of the class):

    * D7 clips: per look (F006, A, B, C) and per class (emuP, phoneP-card at 100 %), same geometry, reduced motion off, 10 s at 30 fps (300 frames);
    * APNG strips: per direction, emuP, proposed geometry, reduced motion off, 2 s at 30 fps;
    * SC-010: per look and class, same geometry, reduced motion on, frames 0, 5 and 10 s, once with the dense fixture as it is and once as variant "one-stopped"
      (one stopped machine among running machines).
    """
    base = build_plan(fixtures)
    template = {(j["cls"], j["textScale"], j["state"]): j for j in base["jobs"]}
    jobs = []

    def add(look: str, geometry: str, cls: str, text: int, suffix: str, **motion) -> None:
        job = {**template[(cls, text, "dense")]}
        stem = f"{look}-{geometry}-{cls}-t{text}-dense-{suffix}"
        job.update(look=look, geometry=geometry, commit=commit, stem=stem, kind="motion", fps=MOTION_FPS, **motion)
        job["profile"] = f"{look} look, {geometry} geometry, motion {suffix}; " + job["profile"]
        jobs.append(job)

    for look in MATRIX_LOOKS:
        for cls, text in MOTION_CLASSES:
            add(look, "same", cls, text, "motion", frames=MOTION_FRAMES, sampleEvery=1, motionReduced=False, variant="")
    for look in DIRECTIONS:
        add(look, "proposed", "emuP", 100, "strip", frames=STRIP_FRAMES, sampleEvery=1, motionReduced=False, variant="")
    for look in MATRIX_LOOKS:
        for cls, text in MOTION_CLASSES:
            add(look, "same", cls, text, "reduced", frames=REDUCED_FRAMES, sampleEvery=REDUCED_EVERY, motionReduced=True, variant="")
            add(look, "same", cls, text, "reduced-onestopped", frames=REDUCED_FRAMES, sampleEvery=REDUCED_EVERY, motionReduced=True, variant="one-stopped")
    return {"schema": 1, "jobs": jobs}


def build_plan(fixtures: dict, repeat: str | None = None) -> dict:
    jobs = []
    repeat_all = repeat == "all"
    wanted = set() if repeat_all or not repeat else {r for r in repeat.split(",") if r}
    for cls, (w, h, dpi, source, texts, card, profile) in CLASSES.items():
        for text in texts:
            for state in ("partial", "dense"):
                fx = fixtures["states"][state]
                job = {
                    "stem": stem_of(cls, text, state), "look": LOOK, "geometry": GEOMETRY, "cls": cls, "w": w, "h": h, "dpi": dpi, "input": source,
                    "textScale": text, "state": state, "seed": fx["seed"], "stage": fx["stage"], "cardSlot": fx["cardSlot"] if card else -1,
                    "commit": fixtures["captureCommit"], "profile": profile,
                    "route": "Unity 6000.6.0f1 editor Play Mode (batch, GPU), real scene CoreGameFoundation.unity; Game view custom rendering resolution at the class size (a Windows window cannot exceed the 1920x1080 display); shipped RunShellDocument.ApplyDeviceProfile (touch, class dpi) and ApplyTextScale; forced per-slot visuals (T545 method); simulation, animation clock and attention markers frozen; world camera clears to the key colour. Run fixed clocks (OverrideRunCompositionForTests): no simulation advance, so HUD readouts are constant. Deviation: tabL (and every class taller or wider than the display) is not a Windows-player capture, because a Windows window cannot exceed the 1920x1080 host display; owner to confirm this route",
                    "notes": f"fixtures.json seed {fx['seed']}; {fx['occupied']} occupied, stage {fx['stage']}",
                    "slots": fx["slots"],
                }
                jobs.append(job)
                if repeat_all or job["stem"] in wanted:
                    jobs.append({**job, "stem": job["stem"] + "-repeat"})
    missing = wanted - {j["stem"] for j in jobs}
    if missing:
        raise SystemExit(f"--repeat names no cell of the plan: {sorted(missing)}")
    return {"schema": 1, "jobs": jobs}


def main(argv: list[str]) -> int:
    p = argparse.ArgumentParser()
    p.add_argument("fixtures")
    p.add_argument("plan")
    p.add_argument("--repeat")
    p.add_argument("--matrix", action="store_true", help="the T615 comparison matrix (all looks and geometries) instead of the F006 baseline")
    p.add_argument("--commit", help="with --matrix: the commit under capture (a 40-character sha)")
    p.add_argument("--extra-states", action="store_true", help="the T661 supplement: empty-factory and waiting/inactive states (fixtures.json needs them); needs --commit")
    p.add_argument("--motion", action="store_true", help="the T629 motion plan (D7 clips, APNG strips, SC-010 reduced-motion captures); needs --commit")
    p.add_argument("--looks", default=",".join(MATRIX_LOOKS), help="with --matrix: the looks to plan")
    args = p.parse_args(argv)
    fixtures = json.loads(Path(args.fixtures).read_text(encoding="utf-8"))
    if args.motion:
        if not args.commit or len(args.commit) != 40:
            raise SystemExit("--motion needs --commit <40-character sha>")
        plan = build_motion_plan(fixtures, args.commit)
    elif args.extra_states:
        if not args.commit or len(args.commit) != 40:
            raise SystemExit("--extra-states needs --commit <40-character sha>")
        plan = build_extra_plan(fixtures, args.commit, args.repeat)
    elif args.matrix:
        if not args.commit or len(args.commit) != 40:
            raise SystemExit("--matrix needs --commit <40-character sha>")
        looks = tuple(x for x in args.looks.split(",") if x)
        unknown = [x for x in looks if x not in MATRIX_LOOKS]
        if unknown:
            raise SystemExit(f"unknown looks {unknown}; use {MATRIX_LOOKS}")
        plan = build_matrix_plan(fixtures, args.commit, looks, args.repeat)
    else:
        plan = build_plan(fixtures, args.repeat)
    Path(args.plan).write_text(json.dumps(plan, indent=1) + "\n", encoding="utf-8", newline="\n")
    print(f"{len(plan['jobs'])} jobs")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
