"""Pack local Unity stills and the short film into the reading copy or the standalone book."""
import argparse
import base64
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[1]
HERE = Path(__file__).resolve().parent
DOCS = ROOT / "Docs"
BUILDS = ROOT / "Builds"
LOCALES = "ZH EN JA KO RU ES FR DE".split()
NAMES = (
    "LakeDawn LakeDusk LakeMoon LakeLights LakeMap LakeDoor LakeOverlook LakeBehind "
    "LakeSummit LakeIsle LakeCarp LakeShore LakeFalls LakeWish EarlyDawn EarlyFalls "
    "WispUp WispDown WispChime Choose LakeTable Crews Invite Rejoin TableRules FullHall FullLake FullLights"
).split()
NAMES += ["LakeClay" + str(i) for i in range(3)]
NAMES += ["LakeHunt" + c for c in "ABCD"]
NAMES += ["Locale" + c for c in LOCALES]
NAMES += [f"{age}Mask{k}{side}" for age in ("Old", "") for k in range(1, 6) for side in ("", "R")]
REEL = "LakeTour.mp4"


def pack(offline):
    page = (HERE / "Cloudmere.template.html").read_text(encoding="utf-8")
    files = {n: "Preview/" + n + (".png" if n == "LakeMap" else ".jpg") for n in NAMES}
    files["Reel"] = "Preview/" + REEL
    assert len(files) == len(NAMES) + 1 and page.count("__MEDIA__") == 1
    mime = {".jpg": "image/jpeg", ".png": "image/png", ".mp4": "video/mp4"}
    missing = [s for s in files.values() if not (DOCS / s).is_file()]
    if missing:
        raise FileNotFoundError(", ".join(missing))
    if offline:
        for key, rel in files.items():
            path = DOCS / rel
            data = base64.b64encode(path.read_bytes()).decode("ascii")
            files[key] = "data:" + mime[path.suffix] + ";base64," + data
    page = page.replace("__MEDIA__", json.dumps(files, ensure_ascii=False, separators=(",", ":")))
    out = BUILDS / "云栖泽-改版实景.html" if offline else DOCS / "云栖泽游记.html"
    out.parent.mkdir(exist_ok=True, parents=True)
    out.write_text(page, encoding="utf-8", newline="\n")
    print(f"{out.name}  {len(files) - 1} stills + 1 film  {out.stat().st_size:,} bytes")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--linked-only", action="store_true")
    args = cli.parse_args()
    pack(False)
    if not args.linked_only:
        pack(True)
