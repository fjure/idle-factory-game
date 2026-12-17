# F007-X2 Phase 1 mockups (2026-12-17)

Owner page: [index.html](index.html) (German). Interactive interface: [u4.html](u4.html). Programme plan: [plan.md](plan.md).

These are concept mockups. None of them is a Unity render or device evidence.

## Provenance

- `tools/x2_blender.py` runs on Blender 5.2.1 (`-b --factory-startup`). It execs the D2 builders `../d2/tools/d2_blender.py` without their mode dispatch and adds:
  - the C3+ site variants A/B/C;
  - the growth modules for factory levels 1–5;
  - the era 0–3 site materials;
  - an era-3 silhouette addition for each machine family.
- The lighting is D2 light B (`D2_LIGHT=B`).
- Jobs are named `<variant>-L<level>-T<era>-<P|L>`. This round rendered:
  - A, B and C at L5 T1, in P and L;
  - B L1–L4 at T1, P;
  - B L1 at T0, T2 and T3, P;
  - B L5 at T3, P.
- `tools/make_x2_pages.py` (Pillow) turns the raw PNGs into the JPEGs and strips in `img/`. It also writes `u4.html` from `tools/u4.template.html` plus the projected layouts (`B-L3-T1-P`, `B-L5-T1-L`).
- The raw renders are not committed. Re-run both tools to reproduce them.
- Everything is deterministic and procedural from committed code. No generative model, network or external asset is used. The economy numbers in `u4.html` come from the content values the round-X UI lab already used, simplified.
