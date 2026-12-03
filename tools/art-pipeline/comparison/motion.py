"""Motion evidence and whole-site context frames of the F007 comparison (T629; rubric D7, SC-010, research R08 "Motion", FR-011, QA-9).

    python -m comparison.motion motion <scratch-dir> <dest-dir> <fixtures.json> [--width 216]
    python -m comparison.motion context <png> <dest-dir> --look A|B|C --commit <sha> --source <test name> [--captured-at <utc>]

`motion` reads what the T603/T629 capture driver wrote for a motion plan (`capture_plan --motion`): per job `<stem>-motion.json` and the frame files `<stem>-fNNNN.png`
(full resolution, from the real run camera). Per job it writes into `<dest-dir>` (the `motion/` folder of `reviews/comparison/`):

* kind `motion` (the rubric D7 clip: 300 frames at 30 fps = 10 s, reduced motion off) and `strip` (the APNG strip of the animated process, 60 frames): `<stem>.apng`,
  the frames downscaled to `--width` pixels and reduced to one shared 256-colour palette, 33 ms per frame (30.3 fps), looping; the sidecar records how many frames differ from the previous one, so a still clip is detected;
* kind `reduced` and `reduced-onestopped` (the SC-010 capture, reduced motion on): `<stem>.png`, the first frame at full resolution, and the proof that the frames 0, 5 and 10 s
  are byte-identical (a frozen clock);
* `<stem>.json`, the sidecar, validated by `validate_motion_sidecar`.

`context` copies one whole-site frame of a direction's own world capture rig (not the run camera; `rig: "whole-site-context"`) next to a sidecar. Such a frame is a supplement
for the reader and is never a cell of the comparison matrix (`comparison.make_sheets` does not read the `context/` folder and skips any stem that carries the rig name).
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import sys
from pathlib import Path

from PIL import Image, ImageChops

MOTION_KINDS = ("motion", "strip", "reduced", "reduced-onestopped")
ANIMATED_KINDS = ("motion", "strip")
FRAME_MS = 33  # APNG delays are whole milliseconds: 33 ms = 30.3 fps, which is not below the 30 fps of the contract
MIN_FPS = 30
MIN_CLIP_FRAMES = 300
MAX_TIMING_ERROR_MS = 25  # how far a kept frame may lie from its slot on the 30 fps schedule of the animation clock
MAX_DOWNSCALE_DIFF = 3.0  # mean absolute difference (0..255) between the stored half-size frame and the box-downscaled full-size frame
SHA = re.compile(r"^[0-9a-f]{40}$")
CONTEXT_RIG = "whole-site-context"
RUN_RIG = "real-run-camera"
CONTEXT_CROP = (
    "The whole-site rig frames the full stage-2 site, which the real run camera does not: RunCameraFraming fits only the lattice bounds into the unobstructed rectangle, so the sky, "
    "the gantry and the front kerb, rail and drain lie outside the game's frame for every look (direction C.md section 19.5, owner decision at M2 and T639). This frame is context, never a matrix cell."
)

REQUIRED_MOTION = (
    "schema", "kind", "rig", "look", "geometry", "class", "textScale", "factoryState", "seed", "commit", "buildKind", "device", "resolution", "capturedAt", "profile",
    "buildId", "route", "fps", "frames", "sampleEvery", "reducedMotionEffective", "frameMs", "maxTimingErrorMs", "file", "bytes", "sha256",
)


def sha256_file(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def kind_of(stem: str) -> str:
    """The motion kind of a stem `<look>-<geometry>-<class>-t<text>-dense-<kind>`."""
    for kind in sorted(MOTION_KINDS, key=len, reverse=True):
        if stem.endswith("-dense-" + kind):
            return kind
    raise ValueError(f"not a motion stem: {stem!r}")


def frame_stats(frames: list[Path]) -> dict:
    """How the sequence changes: frames that differ from the previous one, and the largest and mean share of pixels that changed between two neighbours."""
    changed = 0
    shares = []
    previous = None
    for path in frames:
        with Image.open(path) as source:
            image = source.convert("RGB")
        if previous is not None:
            diff = ImageChops.difference(previous, image)
            if diff.getbbox() is not None:
                changed += 1
                mask = diff.convert("L").point(lambda v: 255 if v else 0)
                shares.append(mask.histogram()[255] / (image.width * image.height))
            else:
                shares.append(0.0)
        previous = image
    return {
        "changedFrames": changed,
        "pairs": max(0, len(frames) - 1),
        "maxChangedPixelShare": round(max(shares), 6) if shares else 0.0,
        "meanChangedPixelShare": round(sum(shares) / len(shares), 6) if shares else 0.0,
    }


PALETTE_COLOURS = 256
PALETTE_SAMPLES = 12


def build_apng(frames: list[Path], out: Path, width: int) -> dict:
    """Writes the frames as one looping APNG, downscaled to `width` pixels (Lanczos) and reduced to one shared 256-colour palette (median cut from a sample of the frames, no dithering): a
    full-colour APNG of a lit look is 10 MB and more per clip, the palette version about a quarter of that. The sidecar says so; the full-resolution frames stay in the capture session."""
    images = []
    for path in frames:
        with Image.open(path) as source:
            image = source.convert("RGB")
        height = max(1, round(image.height * width / image.width))
        images.append(image.resize((width, height), Image.LANCZOS))
    step = max(1, len(images) // PALETTE_SAMPLES)
    picked = images[::step]
    sample = Image.new("RGB", (width, images[0].height * len(picked)))
    for index, image in enumerate(picked):
        sample.paste(image, (0, index * images[0].height))
    palette = sample.quantize(colors=PALETTE_COLOURS, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    reduced = [image.quantize(palette=palette, dither=Image.Dither.NONE) for image in images]
    reduced[0].save(out, format="PNG", save_all=True, append_images=reduced[1:], duration=FRAME_MS, loop=0)
    return {
        "width": images[0].width, "height": images[0].height, "frameDurationMs": FRAME_MS, "effectiveFps": round(1000 / FRAME_MS, 2), "frames": len(images),
        "colours": PALETTE_COLOURS, "palette": "one shared palette (median cut over a sample of the frames), no dithering",
    }


def validate_motion_sidecar(side: dict, fixtures: dict | None = None, file_name: str | None = None) -> list[str]:
    """The problems of a motion sidecar (an empty list means valid). A clip is evidence only when it runs at 30 fps or more for 300 frames from one commit, really moves
    (reduced motion off) or really stands still (reduced motion on), and the animation clock advanced as many milliseconds as its frames last."""
    missing = [k for k in REQUIRED_MOTION if k not in side]
    if missing:
        return [f"missing fields: {', '.join(missing)}"]
    problems: list[str] = []
    kind = side["kind"]
    if kind not in MOTION_KINDS:
        return [f"kind {kind!r} not in {MOTION_KINDS}"]
    if side["rig"] != RUN_RIG:
        problems.append(f"rig must be {RUN_RIG!r} (the real run camera), not {side['rig']!r}")
    if not isinstance(side["commit"], str) or not SHA.match(side["commit"]):
        problems.append("commit must be a 40-character lower-case sha")
    if side["factoryState"] != "dense":
        problems.append("motion evidence uses the dense fixture")
    if fixtures is not None:
        state = fixtures.get("states", {}).get(side["factoryState"])
        if state is None or state.get("seed") != side["seed"]:
            problems.append(f"seed {side['seed']} differs from fixtures.json")
    if file_name is not None and Path(file_name).stem != Path(side["file"]).stem:
        problems.append(f"file name {file_name!r} does not match the sidecar file {side['file']!r}")
    stem = f"{side['look']}-{side['geometry']}-{side['class']}-t{side['textScale']}-dense-{kind}"
    if Path(side["file"]).stem != stem:
        problems.append(f"file {side['file']!r} does not match the sidecar fields ({stem!r})")
    if side["fps"] < MIN_FPS:
        problems.append(f"fps {side['fps']} is below {MIN_FPS}")
    kept = (side["frames"] + side["sampleEvery"] - 1) // side["sampleEvery"]
    if len(side["frameMs"]) != kept:
        problems.append(f"{len(side['frameMs'])} frame times for {kept} kept frames")
    if side["maxTimingErrorMs"] > MAX_TIMING_ERROR_MS:
        problems.append(f"a frame lies {side['maxTimingErrorMs']} ms from its slot on the {side['fps']} fps schedule of the animation clock (limit {MAX_TIMING_ERROR_MS} ms)")
    if side.get("downscaleCheckMeanAbsDiff", 0) > MAX_DOWNSCALE_DIFF:
        problems.append(f"the half-size frames differ from the full-size frame by {side['downscaleCheckMeanAbsDiff']} (limit {MAX_DOWNSCALE_DIFF}): the GPU downscale changed the colours")
    if kind in ANIMATED_KINDS:
        if side["reducedMotionEffective"] is not False:
            problems.append("an animated clip is captured with reduced motion off")
        minimum = MIN_CLIP_FRAMES if kind == "motion" else 30
        if side["frames"] < minimum:
            problems.append(f"{kind} has {side['frames']} frames, fewer than {minimum}")
        if side.get("changedFrames", 0) <= 0:
            problems.append("no frame differs from its predecessor: the clip does not move")
        if side.get("apng", {}).get("effectiveFps", 0) < MIN_FPS:
            problems.append("APNG frame rate below 30 fps")
    else:
        if side["reducedMotionEffective"] is not True:
            problems.append("a reduced-motion capture needs reduced motion on")
        if side.get("identicalOver10s") is not True:
            problems.append("the frames 0, 5 and 10 s are not byte-identical")
        if side["frames"] < 301:
            problems.append("a reduced-motion capture spans 10 s (301 frames at 30 fps)")
    return problems


def timing(frame_ms: list[int], fps: int, every: int) -> dict:
    """Where the kept frames lie against the schedule j * every * 1000 / fps ms of the animation clock (the first frame is time zero)."""
    errors = [abs(ms - j * every * 1000.0 / fps) for j, ms in enumerate(frame_ms)]
    return {"maxTimingErrorMs": round(max(errors), 2) if errors else 0.0, "meanTimingErrorMs": round(sum(errors) / len(errors), 2) if errors else 0.0}


STATIC_MAX_CHANNEL_DIFF = 1
STATIC_MAX_PIXELS = 16


def static_drift(frames: list[Path]) -> dict:
    """Largest per-channel difference and the number of differing pixels between the first and every later reduced-motion frame.
    A GPU can dither one pixel by one level between frames of an unchanged scene; that is rendering noise, no motion."""
    with Image.open(frames[0]) as first:
        base = first.convert("RGB")
    biggest, pixels = 0, 0
    for frame in frames[1:]:
        with Image.open(frame) as other:
            diff = ImageChops.difference(base, other.convert("RGB"))
        biggest = max(biggest, max(hi for _, hi in diff.getextrema()))
        mask = ImageChops.lighter(ImageChops.lighter(*[c.point(lambda v: 255 if v else 0) for c in diff.split()[:2]]), diff.split()[2].point(lambda v: 255 if v else 0))
        pixels = max(pixels, mask.histogram()[255])
    return {"maxChannelDiff": biggest, "differingPixels": pixels}


def downscale_check(full: Path, half: Path) -> float:
    """Mean absolute difference between the box-downscaled full-size reference frame and the stored half-size frame (0 = identical)."""
    with Image.open(full) as a, Image.open(half) as b:
        reference = a.convert("RGB")
        stored = b.convert("RGB")
        reduced = reference.resize(stored.size, Image.BOX)
        diff = ImageChops.difference(reduced, stored).convert("L")
        histogram = diff.histogram()
        return round(sum(v * n for v, n in enumerate(histogram)) / (stored.width * stored.height), 4)


def finalize_motion(scratch: Path, dest: Path, fixtures: dict, width: int = 216) -> list[dict]:
    """Turns the driver's motion output into the files of `reviews/comparison/motion/`. Raises SystemExit on a capture that is not valid evidence."""
    dest.mkdir(parents=True, exist_ok=True)
    out = []
    for raw_path in sorted(scratch.glob("*-motion.json")):
        raw = json.loads(raw_path.read_text(encoding="utf-8"))
        stem = raw_path.name[: -len("-motion.json")]
        kind = kind_of(stem)
        frames = [scratch / name for name in raw["frameFiles"].split(",") if name]
        missing = [f.name for f in frames if not f.exists()]
        if missing or not frames:
            raise SystemExit(f"{stem}: frame files missing: {missing or 'none listed'}")
        side = {k: raw[k] for k in (
            "look", "geometry", "class", "textScale", "factoryState", "seed", "commit", "device", "resolution", "capturedAt", "profile", "buildId", "framingRect", "route",
            "notes", "pixelsPerPoint", "dpi", "scaleReason", "columns", "cardOpen", "realStage", "fps", "frames", "sampleEvery") if k in raw}
        side.update(schema=1, kind=kind, rig=raw.get("rig", ""), buildKind="editor-playmode", variant=raw.get("variant", ""),
                    reducedMotionEffective=raw["reducedMotionEffective"], reducedMotionRequested=raw["reducedMotionRequested"],
                    frameMs=[int(v) for v in raw["frameMs"].split(",") if v], durationSeconds=round(raw["frames"] / raw["fps"], 3),
                    storedFrameResolution={"w": raw["frameWidth"], "h": raw["frameHeight"]}, downscale=raw["downscale"], realSeconds=round(raw["realSeconds"], 1))
        side.update(timing(side["frameMs"], raw["fps"], raw["sampleEvery"]))
        full = scratch / f"{stem}-f0000-full.png"
        if raw["downscale"] > 1:
            if not full.exists():
                raise SystemExit(f"{stem}: the full-size reference frame {full.name} is missing")
            side["downscaleCheckMeanAbsDiff"] = downscale_check(full, frames[0])
        if kind in ANIMATED_KINDS:
            target = dest / f"{stem}.apng"
            side["apng"] = build_apng(frames, target, width)
            side.update(frame_stats(frames))
            side["sourceFrames"] = len(frames)
        else:
            target = dest / f"{stem}.png"
            hashes = [sha256_file(f) for f in frames]
            side["frameSha256"] = hashes
            drift = static_drift(frames)
            side.update(drift)
            side["identicalOver10s"] = len(set(hashes)) == 1 or (drift["maxChannelDiff"] <= STATIC_MAX_CHANNEL_DIFF and drift["differingPixels"] <= STATIC_MAX_PIXELS)
            side["sampledAtSeconds"] = [round(int(re.search(r"-f(\d+)\.png$", f.name).group(1)) / raw["fps"], 3) for f in frames]
            (dest / target.name).write_bytes(frames[0].read_bytes())
        side["file"] = target.name
        side["bytes"] = target.stat().st_size
        side["sha256"] = sha256_file(target)
        problems = validate_motion_sidecar(side, fixtures)
        if problems:
            raise SystemExit(f"{stem}: " + "; ".join(problems))
        (dest / f"{stem}.json").write_text(json.dumps(side, indent=2) + "\n", encoding="utf-8", newline="\n")
        out.append(side)
    return out


def finalize_context(png: Path, dest: Path, look: str, commit: str, source: str, captured_at: str, stage: int = 2) -> dict:
    """Copies one whole-site context frame next to its sidecar (`rig: "whole-site-context"`); it is a supplement and never a matrix cell."""
    if look not in ("A", "B", "C"):
        raise SystemExit("a context frame belongs to a direction: A, B or C")
    if not SHA.match(commit):
        raise SystemExit("commit must be a 40-character lower-case sha")
    dest.mkdir(parents=True, exist_ok=True)
    stem = f"{look}-{CONTEXT_RIG}-stage{stage}-dense"
    target = dest / f"{stem}.png"
    target.write_bytes(png.read_bytes())
    with Image.open(target) as image:
        size = {"w": image.width, "h": image.height}
    side = {
        "schema": 1, "rig": CONTEXT_RIG, "isMatrixCell": False, "look": look, "stage": stage, "factoryState": "dense", "commit": commit, "buildKind": "editor-playmode",
        "source": source, "capturedAt": captured_at, "resolution": size, "file": target.name, "bytes": target.stat().st_size, "sha256": sha256_file(target),
        "note": CONTEXT_CROP,
    }
    (dest / f"{stem}.json").write_text(json.dumps(side, indent=2) + "\n", encoding="utf-8", newline="\n")
    return side


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    sub = parser.add_subparsers(dest="command", required=True)
    m = sub.add_parser("motion")
    m.add_argument("scratch")
    m.add_argument("dest")
    m.add_argument("fixtures")
    m.add_argument("--width", type=int, default=216)
    c = sub.add_parser("context")
    c.add_argument("png")
    c.add_argument("dest")
    c.add_argument("--look", required=True)
    c.add_argument("--commit", required=True)
    c.add_argument("--source", required=True)
    c.add_argument("--captured-at", default="")
    args = parser.parse_args(argv)
    if args.command == "motion":
        fixtures = json.loads(Path(args.fixtures).read_text(encoding="utf-8"))
        sides = finalize_motion(Path(args.scratch), Path(args.dest), fixtures, args.width)
        total = sum(s["bytes"] for s in sides)
        print(f"{len(sides)} motion captures, {total} bytes")
        return 0
    side = finalize_context(Path(args.png), Path(args.dest), args.look, args.commit, args.source, args.captured_at)
    print(side["file"], side["bytes"])
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
