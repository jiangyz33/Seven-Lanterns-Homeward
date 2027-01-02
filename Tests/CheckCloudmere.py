"""Verify this release's linked book, optional offline copy and world identity.

Python 3.10+ with no third-party packages. With ffprobe, also check both films.
The gallery can be rebuilt with PackCloudmere.py before running this test.
"""
import argparse
import ast
import base64
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
from urllib.parse import unquote

sys.dont_write_bytecode = True
from PackCloudmere import BUILDS, DOCS, NAMES, REEL, ROOT


def check(condition, detail):
    if not condition:
        raise ValueError(detail)


def clip(path, size):
    with path.open("rb") as data:
        check(path.stat().st_size > 500000 and data.read(8).endswith(b"ftyp"), path)
    if not shutil.which("ffprobe"):
        return
    proc = subprocess.run(["ffprobe", "-loglevel", "error", "-print_format", "json",
                           "-show_streams", str(path)], capture_output=True, check=True)
    tracks = json.loads(proc.stdout)["streams"]
    video, = [t for t in tracks if t["codec_type"] == "video"]
    audio, = [t for t in tracks if t["codec_type"] == "audio"]
    check((video["width"], video["height"]) == size and video["codec_name"] == "h264", path)
    check(video["avg_frame_rate"] == "30/1" and int(video["nb_frames"]) == 1080, path)
    check(audio["channels"] == 2 and audio["codec_name"] == "aac", path)
    check(all(abs(float(t["duration"])-36) < .1 for t in (video, audio)), path)


def book(offline):
    template = (ROOT/"Tests/Cloudmere.template.html").read_text("utf-8")
    linked = (DOCS/"云栖泽游记.html").read_text("utf-8")
    before, after = template.split("__MEDIA__")
    check(linked.startswith(before) and linked.endswith(after), "Rebuild the linked book")
    media = json.loads(linked[len(before):-len(after)])
    check(set(media) == set(NAMES) | {"Reel"} and len(NAMES) == len(set(NAMES)), "Plate list")
    check(not re.search(r'(?:src|href)=["\x27](?:https?:|file:|//)', re.sub(r'<a\s[^>]+>', '', template)), "External media")
    if offline:
        packed = (BUILDS/"云栖泽-改版实景.html").read_text("utf-8")
        check(packed.startswith(before) and packed.endswith(after), "Rebuild the offline copy")
        records = json.loads(packed[len(before):-len(after)])
        check(records.keys() == media.keys(), "Offline plate list")
    for label, url in media.items():
        src = (DOCS/url).resolve()
        check(src.parent == (DOCS/"Preview").resolve() and src.is_file(), label)
        data = src.read_bytes()
        if label == "Reel":
            check(src.name == REEL, label)
            clip(src, (1280, 720))
        else:
            check(src.stem == label and len(data) > 15000, label)
            if label == "LakeMap":
                check(data.startswith(b"\x89PNG") and data[16:24] == b"\0\0\x04\0"*2, label)
            else:
                check(data.startswith(b"\xff\xd8") and data.endswith(b"\xff\xd9"), label)
        if offline:
            mime = {".jpg":"image/jpeg", ".png":"image/png", ".mp4":"video/mp4"}[src.suffix]
            head, payload = records[label].split(",", 1)
            check(head == f"data:{mime};base64" and base64.b64decode(payload, validate=True) == data, label)
    for page in ("云栖泽与组队实测.md", "美术资源与授权.md"):
        for url in re.findall(r"\]\(([^)]+)\)", (DOCS/page).read_text("utf-8")):
            if url.startswith(("https://", "http://", "#")):
                continue
            check((DOCS/unquote(url.split("#")[0])).exists(), url)
    full = BUILDS/"云栖泽-湖上行.mp4"
    if full.is_file():
        clip(full, (1920, 1080))
    print(f"CLOUDSEA BOOK PASS plates={len(NAMES)} film=1 standalone={int(offline)}")


def world():
    assets = ROOT/"Assets"
    scene = assets/"Dawn/World/Homeward.unity"
    check(not list(assets.rglob("PlayProbe*.unity")), "A temporary scene is still present")
    raw = scene.read_text("utf-8-sig")
    names = dict(re.findall(r"^--- !u!1 &(\d+)\nGameObject:\n(?:(?!^--- ).)*?^  m_Name: (.*?)$", raw, re.M|re.S))
    pairs = re.findall(r"  - gameObject: {fileID: (\d+)}\n    ID: (\d+)", raw)
    ids = [int(idx) for obj, idx in pairs]
    order = [names[obj] for obj, idx in sorted(pairs, key=lambda pair:int(pair[1]))]
    order = [ast.literal_eval(name) if name.startswith('"') else name for name in order]
    expected = ["巡岸 · NightWatch", "引灯者 · Blade", *[f"岸防 {i}" for i in range(4)],
                "归船 · Quest", "星屑 · LanternBook", "孢囊 · 2", "孢囊 · 4", "枝偶 · 1",
                "枝偶 · 7", "树壳守卫 · 3", "缠根鹿王 · 6", "苔甲兽 · 5", "试剑木桩 · 0",
                "百相 · NightView", "航行 · Voyage", "闻潮 · Ramble"]
    check(sorted(ids) == list(range(10, 29)) and order == expected, "Network identities")
    check(re.findall(r"(?m)^  blueprintId:[ \t]*(.*)$", raw) == [""],
          "Expected a single unbound PipelineManager in this source checkout")
    meta = scene.with_suffix(".unity.meta").read_text("utf-8")
    check("guid: 69017ac471929a44b96cb6281982b566" in meta, "Scene GUID")
    check("  spawnOrder: 1\n" in raw, "Spawn order")
    print("CLOUDSEA WORLD PASS networkIds=19 retained=18 sequential=1 bound=0")


if __name__ == "__main__":
    options = argparse.ArgumentParser(description=__doc__)
    options.add_argument("--offline", action="store_true", help="Verify embedded data in Builds too")
    args = options.parse_args()
    book(args.offline)
    world()
