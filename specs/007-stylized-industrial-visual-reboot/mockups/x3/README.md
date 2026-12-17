# F007-X3 mockups — provenance

Owner review page: `index.html`. Playable portrait mockup: `u4.html`. Plan and portrait-only impact list: `plan.md`.

| Output | Made by | Inputs |
|---|---|---|
| `img/KC-L{1..5}-E{0..3}[-F].jpg`, `img/cameras.jpg`, `growth.jpg`, `eras-*.jpg`, `devices.jpg`, left half of `pair-*.jpg` | `tools/x3_blender.py` (Blender 5.2.1, `-b --factory-startup`, `D2_LIGHT=B`), resized by `tools/make_x3_pages.py` | committed D2 and X2 builders (`../d2/tools/d2_blender.py`, `../x2/tools/x2_blender.py`); no external assets |
| `img/target-*.jpg`, right half of `pair-*.jpg` | ComfyUI img2img, `tools/zit_img2img.py`, workflows in `tools/comfy/*.json` | Z-Image-Turbo (Apache-2.0); details per image in `provenance.json`. Art-direction targets only, not production art |
| `u4.html` | `tools/make_x3_pages.py` from `tools/u4v2.template.html` + per-level layouts | layouts from the KC renders |

Rebuild: render the jobs with `x3_blender.py` into a scratch folder (camera set: `KA-L5-E1,KB-L5-E1,KC-L5-E1`; devices: `KC-L3-E1-W1080x1920,KC-L3-E1-W1600x2560`; U4: `KC-L{1..5}-E{0..3}` with and without `-F`), run the five ComfyUI workflows, then `python tools/make_x3_pages.py <render_dir> <comfy_output_dir>`.
