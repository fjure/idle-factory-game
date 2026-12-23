"""T685: checkpoints with many working Smelters (steam and glow) for w007d-run.ps1 (-SetDir), made from the W005-L set.

Usage: python -I make-smelter-set.py <W005-L set of make-w005l-set.ps1> <out dir> [--level 9] [--miners 0]
--miners 0: 12 Smelters of one level that live from the ore in the store. A higher level burns it faster: level 9 lasts about four minutes, level 30 only seconds, so check the machines=[...] line of the run.
--miners 6: the W005-L levels stay; the first six machines are Miners and the rest Smelters, which work without end. This is the most steam a grown factory can keep up.
Iron bars are sold as they come. The departure lies in the year 2100, so the game credits no offline time (it would use up the ore before the first frame).
"""
import argparse, hashlib, json
from pathlib import Path

ap = argparse.ArgumentParser()
ap.add_argument("source"); ap.add_argument("out"); ap.add_argument("--level", type=int, default=9); ap.add_argument("--miners", type=int, default=0)
a = ap.parse_args()
src, out = Path(a.source), Path(a.out)
d = json.loads((src / "run-checkpoint.data-a.json").read_text("utf-8"))
d["departureUtcMs"] = 4102444800000
run = d["run"]
for i, m in enumerate(run["machines"]):
    m.update(machineId="machine.miner" if i < a.miners else "machine.smelter", level=m["level"] if a.miners else a.level, progressTicks=0)
run["inventory"] = [{"resourceId": "iron.ore", "units": 15900}]
run["autoSell"] = ["iron.bar"]
run["contracts"]["active"] = None
data = json.dumps(d, separators=(",", ":"), ensure_ascii=False).encode()
m = bytearray((src / "run-checkpoint.manifest-a.bin").read_bytes())
m[41:73] = hashlib.sha256(data).digest()
m[131:163] = hashlib.sha256(bytes(m[:131])).digest()
out.mkdir(parents=True, exist_ok=True)
(out / "run-checkpoint.data-a.json").write_bytes(data)
(out / "run-checkpoint.manifest-a.bin").write_bytes(m)
print([(m["machineId"], m["level"]) for m in run["machines"]])
