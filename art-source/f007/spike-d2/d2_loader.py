"""F007 D2 Unity feasibility spike: load the D2 concept builders without copying them.

`specs/007-stylized-industrial-visual-reboot/mockups/d2/tools/d2_blender.py` is a render script: at import it reads its mode and output folder from the
command line and its last line dispatches the render. This loader reads the committed source, replaces exactly those three places (the argv parse, the
output folder creation and the dispatch) and executes the rest in a fresh namespace. The machine, plinth, depot and site builders therefore run byte for
byte as they did for the D2 concept renders; the spike records the sha256 of the source it ran.

SPIKE ONLY: nothing here is a production asset or a production route.
"""
import hashlib
import os

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
D2_SOURCE = os.path.join(REPO, "specs", "007-stylized-industrial-visual-reboot", "mockups", "d2", "tools", "d2_blender.py")

_ARGV = 'ARGV = sys.argv[sys.argv.index("--") + 1:]\nMODE, OUT = ARGV[0], ARGV[1]\n'
_MAKEDIRS = "os.makedirs(OUT, exist_ok=True)\n"
_DISPATCH = '{"tiles": render_tiles, "scenes": render_scenes, "oldtiles": render_old_tiles}[MODE]()'


def source_sha256():
    with open(D2_SOURCE, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def load(out_dir):
    """Returns the namespace (dict) of d2_blender.py with MODE = "spike" and OUT = out_dir; nothing is rendered."""
    with open(D2_SOURCE, encoding="utf-8") as f:
        src = f.read().replace("\r\n", "\n")
    for needle in (_ARGV, _MAKEDIRS, _DISPATCH):
        if src.count(needle) != 1:
            raise SystemExit("d2_loader.py: d2_blender.py changed, expected exactly one %r" % needle[:40])
    src = src.replace(_ARGV, 'ARGV = ["spike", %r]\nMODE, OUT = ARGV[0], ARGV[1]\n' % out_dir)
    src = src.replace(_MAKEDIRS, "")
    src = src.replace(_DISPATCH, "")
    ns = {"__name__": "d2_blender_spike", "__file__": D2_SOURCE}
    exec(compile(src, D2_SOURCE, "exec"), ns)
    return ns
