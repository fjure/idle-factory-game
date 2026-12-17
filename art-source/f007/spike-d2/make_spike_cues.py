"""F007 D2 Unity feasibility spike (SPIKE ONLY): two cue sprites for the spike scene, derived from existing project sprites (no new art source).

  python art-source/f007/spike-d2/make_spike_cues.py

  * `d2spike-cue-locked.png`: the F007 upgrade badge (26 x 26) with its chevron removed and the F003 UI padlock icon in its place: the padlock cue of a locked bay.
  * `d2spike-cue-upgrade.png`: the F007 upgrade badge with a 1 px light outline, for more contrast on the dark hall floor (review 2026-12-17).
  * `d2spike-pool.png` (Gate A, V05): the warm floor pool under a running machine, the cheap alternative to a real lamp: a 256 x 128 radial falloff
    ((1 - r^2)^1.5) in the B variant's pool colour and alpha (`gate_a_variants.json`), drawn as an alpha-blended sprite on the ground.
All go to `Assets/IdleFactory/DevTools/SpikeD2/Environment/`; the Unity builder copies the upgrade badge's import settings to the two cues.
"""
import json
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[3]
BADGE = REPO / "Assets/IdleFactory/Art/F007/Prototype/Indicators/f007-ind-upgrade_00.png"
LOCK = REPO / "Assets/IdleFactory/Art/F004/ui-icons/f003-ui-icon-lock_00.png"
OUT = REPO / "Assets/IdleFactory/DevTools/SpikeD2/Environment"
OUTLINE = (236, 230, 214, 255)


def lum(px):
    return (px[0] + px[1] + px[2]) / 3


def main():
    badge = Image.open(BADGE).convert("RGBA")
    w, h = badge.size
    px = badge.load()
    # the badge fill: the most common opaque dark colour
    counts = {}
    for y in range(h):
        for x in range(w):
            p = px[x, y]
            if p[3] == 255 and lum(p) < 120:
                counts[p] = counts.get(p, 0) + 1
    fill = max(counts, key=counts.get)

    locked = badge.copy()
    lp = locked.load()
    for y in range(3, h - 3):
        for x in range(3, w - 3):
            if lp[x, y][3] > 0 and lum(lp[x, y]) >= 120:
                lp[x, y] = fill
    icon = Image.open(LOCK).convert("RGBA").resize((18, 18), Image.LANCZOS)
    locked.alpha_composite(icon, ((w - 18) // 2, (h - 18) // 2))
    locked.save(OUT / "d2spike-cue-locked.png")

    up = Image.new("RGBA", (w + 2, h + 2), (0, 0, 0, 0))
    a = badge.split()[3]
    for dx in (0, 1, 2):
        for dy in (0, 1, 2):
            ring = Image.new("RGBA", (w, h), OUTLINE)
            ring.putalpha(a)
            up.alpha_composite(ring, (dx, dy))
    up.alpha_composite(badge, (1, 1))
    up.save(OUT / "d2spike-cue-upgrade.png")
    print("cues written", fill)
    local = json.load(open(Path(__file__).with_name("gate_a_variants.json"), encoding="utf-8"))["variants"]["B"]["localLight"]
    h = local["pool"].lstrip("#")
    rgb = tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
    pool = Image.new("RGBA", (256, 128))
    pp = pool.load()
    for y in range(128):
        for x in range(256):
            r = ((x + 0.5 - 128) / 128) ** 2 + ((y + 0.5 - 64) / 64) ** 2
            a = max(0.0, 1.0 - r) ** 1.5 * local["poolAlpha"]      # r is the squared radius: (1 - r^2)^1.5, flat enough to show around the plinth
            pp[x, y] = rgb + (int(round(255 * a)),)
    pool.save(OUT / "d2spike-pool.png")
    print("pool written", rgb, local["poolAlpha"])


if __name__ == "__main__":
    main()
