"""Build the offline field guide. Python 3.9+ and ffmpeg on PATH, no pip packages."""
import argparse
import base64
import json
import subprocess
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MEDIA = ROOT / "Docs" / "Preview"


def encode(path):
    return base64.b64encode(path.read_bytes()).decode("ascii")


def single(text, needle, replacement):
    if text.count(needle) != 1:
        raise ValueError("Check the guide template for " + needle)
    return text.replace(needle, replacement, 1)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--movie", type=Path, default=ROOT / "Docs" / "Preview" / "Night.mp4")
    parser.add_argument("--output", type=Path, default=ROOT / "Builds" / "七灯归途-夜航图鉴.html")
    parser.add_argument("--use-source", action="store_true", help="Embed the input MP4 without re-encoding")
    args = parser.parse_args()
    source = ROOT / "Docs" / "夜航图鉴.html"
    if args.output.resolve() in (source.resolve(), args.movie.resolve()):
        raise ValueError("Choose a separate output file")
    page = source.read_text(encoding="utf-8-sig")
    meshes = (MEDIA / "Collection.js").read_text(encoding="utf-8-sig")
    if "</script" in meshes.lower():
        raise ValueError("Unexpected markup in mesh data")
    names = ["NightEntrance", "Trinkets"]
    for label in ["Dock", "Crown", "Ritual", "Tide", "Masks"]:
        names += [label + str(i) for i in (1, 2, 3)]
    names += ["Boarding" + str(i) for i in range(1, 8)]
    names += ["Bounty" + str(i) for i in (1, 2, 3, 4, 5, 7)]
    photos = {n: "data:image/jpeg;base64," + encode(MEDIA / (n + ".jpg")) for n in names}
    atlas = "data:image/png;base64," + encode(MEDIA / "Jade.png")
    page = single(page, '<script src="Preview/Collection.js"></script>', "<script>" + meshes + "</script>")
    page = single(page, "const photo=n=>'Preview/'+n+'.jpg'",
                  "const gallery=" + json.dumps(photos, separators=(",", ":")) + "\nconst photo=n=>gallery[n]")
    page = single(page, 'src="Preview/Dock1.jpg"', 'src="' + photos["Dock1"] + '"')
    page = single(page, 'url(Preview/Dock3.jpg)', 'url(' + photos["Dock3"] + ')')
    page = page.replace("Preview/Jade.png", atlas)

    with tempfile.TemporaryDirectory(prefix="DawnFilm") as folder:
        film = args.movie
        if not args.use_source:
            film = Path(folder) / "Watch.mp4"
            subprocess.run([
                "ffmpeg", "-nostdin", "-loglevel", "error", "-i", str(args.movie),
                "-map", "0:v:0", "-map", "0:a:0", "-map_metadata", "-1",
                "-vf", "scale=-2:720:flags=lanczos,setsar=1", "-pix_fmt", "yuv420p",
                "-c:v", "libx264", "-preset", "medium", "-threads:v", "5",
                "-crf", "24", "-maxrate", "3200k", "-bufsize", "5800k",
                "-c:a", "aac", "-b:a", "128k", "-movflags", "faststart", str(film)
            ], check=True)
        payload = encode(film)
    page = single(page, "const filmPath=()=>'Preview/Night.mp4'", """
let movieURL=''
function filmPath(){
  if(movieURL)return movieURL
  const payload=$('#record')
  const s=payload.textContent, slice=256*1024, chunks=[]
  for(let i=0;i<s.length;i+=slice){
    const text=atob(s.slice(i,i+slice)), a=new Uint8Array(text.length)
    for(let j=0;j<a.length;j++)a[j]=text.charCodeAt(j)
    chunks.push(a)
  }
  movieURL=URL.createObjectURL(new Blob(chunks,{type:'video/mp4'}))
  payload.remove()
  return movieURL
}""")
    page = single(page, "</body>", '<script id="record" type="application/octet-stream">' + payload + "</script>\n</body>")
    if "Preview/" in page or "../Builds/" in page:
        raise ValueError("An unpackaged media link remains")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(page, encoding="utf-8")
    print("Packed", args.output.name, len(photos), "screenshots, MP4, atlas, mesh bank.",
          args.output.stat().st_size, "bytes")


if __name__ == "__main__":
    main()
