"""Use the in-world labels and eight ClientSim photos to make a local party guide."""
import base64
import html
import json
from pathlib import Path
import re

HERE = Path(__file__).resolve().parent
HOME = HERE.parent
DOCS = HOME/"Docs"
WORDS = HOME/"Assets/Dawn/Editor/Typeset/Words.tsv"
IMAGE = DOCS/"Preview"
LANG = "zh en ja ko ru es fr de".split()
LOCALES = ["zh-Hans","en","ja","ko","ru","es","fr","de"]


def load():
    labels = {}
    for row in WORDS.read_text("utf-8-sig").splitlines():
        if not row:
            continue
        data = row.split("\t")
        assert len(data) == 8 and data[0] not in labels, row[:50]
        labels[data[0]] = data
    guide = json.loads((HERE/"CrewGuide.json").read_text("utf-8"))
    assert [g["code"] for g in guide] == LANG
    for idx, edition in enumerate(guide):
        def mark(s):
            return re.sub(r"\[([^\]]+)\]", lambda m:"<b>"+html.escape(labels[m[1]][idx])+"</b>", html.escape(s))
        edition["tag"] = LOCALES[idx]
        edition["panel"] = labels["组队大厅"][idx]
        edition["controls"] = mark(edition["controls"])
        expected = (("组队大厅",),("准备","本局出发","锁队"),
                    ("私人实例","存船票","会合"),("规则","返回","准备"),("漫游","游记","放天灯","摄影"))
        blocks = edition["sections"]
        assert len(blocks) == len(expected)
        for block, keys in zip(blocks, expected):
            assert len(block) == 5 and all("["+key+"]" in "".join(block[2:]) for key in keys)
            block[2:] = [mark(s) for s in block[2:]]
    return guide


def make(offline):
    source = (HERE/"CrewGuide.template.html").read_text("utf-8")
    pictures = ["LakeDusk"]+["Locale"+code.upper() for code in LANG]
    files = {}
    for name in pictures:
        asset = IMAGE/(name+".jpg")
        assert asset.exists(), name
        files[name] = ("data:image/jpeg;base64,"+base64.b64encode(asset.read_bytes()).decode()
                       if offline else "Preview/"+asset.name)
    obj = {"guide":load(), "pics":files}
    assert source.count("__DATA__") == 1 and "https:" not in source
    content = source.replace("__DATA__", json.dumps(obj, ensure_ascii=False, separators=(",",":")).replace("</", "<\\/"))
    dest = HOME/"Builds/七灯归途-八语同行.html" if offline else DOCS/"一起上船.html"
    dest.parent.mkdir(exist_ok=True,parents=True)
    dest.write_text(content, encoding="utf-8", newline="\n")
    print(f"PIER GUIDE PASS {dest.name} languages=8 topics=5 screens=8 bytes={dest.stat().st_size}")


if __name__ == "__main__":
    make(False)
    make(True)
