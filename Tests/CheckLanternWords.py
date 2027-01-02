"""Check the eight shipped columns and runtime lookups without launching Unity.

Requires only Python. With fonttools installed, also check the source face.
DawnReview inspects TMP's actual atlas, not just the editor typeface.
"""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1] / "Assets/Dawn"
typeset = root / "Editor/Typeset"
han = re.compile(r"[\u3400-\u9fff]")
token = re.compile(r'"(?:[^"\\\r\n]|\\.)*"')
tables = re.compile(r"string\s*\[\s*\][^;=]+=\s*(?:new\s*string\s*\[\s*\]\s*)?\{.*?\};", re.S)
markup = re.compile(r"<[^>]+>")
bilingual = {
    r"语言\nLanguage", "语言    /    Language", "简体中文", "日本語",
    r"Choose your language    ·    选择你的语言\n日本語    한국어    Русский    Español    Français    Deutsch",
    r"指向按钮并扣扳机  /  Aim + Trigger\n右摇杆上推  /  Right stick up",
    r"瞄准后单击  /  Aim + Click\nB    行囊  /  Bag     ·     T    武器  /  Weapon",
}


def check():
    rows = {}
    for idx, row in enumerate((typeset / "Words.tsv").read_text("utf-8-sig").splitlines(), 1):
        cells = row.split("\t")
        if len(cells) != 8 or not all(cell.strip() for cell in cells):
            raise ValueError(f"Missing field in row {idx}")
        key = cells[0]
        if key in rows or "¦" in row:
            raise ValueError(f"Duplicate or invalid key in row {idx}")
        for column, cell in enumerate(cells):
            if markup.findall(cell) != markup.findall(key) or cell.count(r"\n") != key.count(r"\n"):
                raise ValueError(f"Different markup {idx}/{column}")
            if column not in (0, 2) and han.search(cell):
                raise ValueError(f"Untranslated text {idx}/{column}")
        rows[key] = cells
    references = 0
    for script in sorted((root / "Scripts").glob("*.cs")):
        source = script.read_text("utf-8-sig")
        for match in token.finditer(source):
            key = match[0][1:-1]
            if key in bilingual or not han.search(key):
                continue
            if key not in rows:
                raise ValueError(f"Missing key in {script.name} at {key}")
            references += 1
        # Arrays of names and inscriptions are translated at display time.
        for line in tables.sub("", source).splitlines():
            for match in token.finditer(line):
                key = match[0][1:-1]
                if not han.search(key) or key in bilingual or line[:match.start()].endswith("L("):
                    continue
                if key == "取得" and 'q.lang==0?"取得":""' in line:
                    continue
                raise ValueError(f"Bare string in {script.name} at {key}")
    try:
        from fontTools.ttLib import TTFont
    except ImportError:
        print("Source face check skipped (install fonttools for this step)")
    else:
        with TTFont(typeset / "LanternScript.ttf") as face:
            chars = face.getBestCmap()
            missing = sorted({ch for cells in rows.values() for cell in cells for ch in cell
                              if ord(ch) > 32 and ord(ch) not in chars})
            if missing:
                raise ValueError(f"Glyphs missing from source face {''.join(missing)}")
    print(f"POLYGLOT SOURCE PASS columns=8 keys={len(rows)} references={references}")


if __name__ == "__main__":
    check()
