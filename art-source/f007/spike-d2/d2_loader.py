"""F007 D2 Unity feasibility spike: load the D2 concept builders without copying them.

`specs/007-stylized-industrial-visual-reboot/mockups/d2/tools/d2_blender.py` is a render script: at import it reads its mode and output folder from the
command line and its last line dispatches the render. This loader reads the committed source, replaces exactly those three places (the argv parse, the
output folder creation and the dispatch) and executes the rest in a fresh namespace. The machine, plinth, depot and site builders therefore run byte for
byte as they did for the D2 concept renders; the spike records the sha256 of the source it ran.

SPIKE ONLY: nothing here is a production asset or a production route.
"""
import hashlib
import re
import os

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
D2_SOURCE = os.path.join(REPO, "specs", "007-stylized-industrial-visual-reboot", "mockups", "d2", "tools", "d2_blender.py")

_ARGV = 'ARGV = sys.argv[sys.argv.index("--") + 1:]\n'          # (Gate A put the D2_LIGHT / D2_CAM switches between this line and MODE, OUT = ...)
_MAKEDIRS = "os.makedirs(OUT, exist_ok=True)\n"
_DISPATCH_RE = re.compile(r'^\{"tiles": render_tiles,[^\n]*\}\[MODE\]\(\)$', re.M)   # the mode dispatch, whatever modes it lists


def source_sha256():
    with open(D2_SOURCE, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def load(out_dir):
    """Returns the namespace (dict) of d2_blender.py with MODE = "spike" and OUT = out_dir; nothing is rendered."""
    with open(D2_SOURCE, encoding="utf-8") as f:
        src = f.read().replace("\r\n", "\n")
    for needle in (_ARGV, _MAKEDIRS):
        if src.count(needle) != 1:
            raise SystemExit("d2_loader.py: d2_blender.py changed, expected exactly one %r" % needle[:40])
    if len(_DISPATCH_RE.findall(src)) != 1:
        raise SystemExit("d2_loader.py: d2_blender.py changed, expected exactly one mode dispatch line")
    src = src.replace(_ARGV, 'ARGV = ["spike", %r]\n' % out_dir)
    src = src.replace(_MAKEDIRS, "")
    src = _DISPATCH_RE.sub("", src)
    ns = {"__name__": "d2_blender_spike", "__file__": D2_SOURCE}
    exec(compile(src, D2_SOURCE, "exec"), ns)
    return ns
