"""Verify source artwork without contacting an asset service or running Unity."""
from collections import Counter
from hashlib import sha256
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
MANIFEST = ROOT / "Docs/Atelier/Sources.sha256"
SOURCES = ("Atelier/Objects", "Atelier/Painting", "Atelier/Sparks",
           "Editor/SurfaceSource", "Editor/CloudSource")


def main():
    actual = set()
    for location in SOURCES:
        for file in (ROOT / "Assets/Dawn" / location).rglob("*"):
            if file.suffix.lower() in (".hdr", ".jpg", ".png", ".fbx"):
                actual.add(file.relative_to(ROOT).as_posix())
    stamped = set()
    seen = set()
    census = Counter()
    size = 0
    for row in MANIFEST.read_text("utf-8-sig").splitlines():
        checksum, name = row.split("  ", 1)
        file = ROOT / name
        if name not in actual or name in stamped or ROOT not in file.resolve().parents:
            raise ValueError("Unexpected source " + name)
        stamped.add(name)
        if sha256(file.read_bytes()).hexdigest() != checksum:
            raise ValueError("Mismatched art " + name)
        tag = Path(str(file) + ".meta").read_text("utf-8-sig")
        match = re.search(r"^guid: ([a-f0-9]{32})$", tag, re.M)
        if not match or match[1] in seen:
            raise ValueError("Missing or duplicate Unity GUID " + name)
        seen.add(match[1])
        census[name.split('/')[3]] += 1
        size += file.stat().st_size
    if actual != stamped:
        raise ValueError("Unrecorded source " + repr(sorted(actual - stamped)))
    if not (ROOT / "Assets/Dawn/Atelier/Sparks/LICENSE.txt").is_file():
        raise ValueError("Missing Kenney licence")
    print("WEAVE SOURCES PASS", len(stamped), "images and models", size, "bytes", dict(census))


if __name__ == "__main__":
    main()
