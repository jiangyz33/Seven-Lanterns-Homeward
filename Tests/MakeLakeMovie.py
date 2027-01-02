"""Encode the most recent complete 36-second DawnPlay.Cruise performance."""
from pathlib import Path
import argparse
import json
import subprocess as sp

root = Path(__file__).resolve().parents[1]
sound = root / "Assets/Dawn/Sound"
out = root / "Builds/云栖泽-湖上行.mp4"
out.parent.mkdir(parents=True, exist_ok=True)
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("folder", nargs="?", type=Path,
                    help="the output directory shown on the Unity NIGHT REEL START line")
args = parser.parse_args()
take = args.folder or max((root / "Logs/Nightwatch").glob("Reel*"))
frames = sorted(p.name for p in take.glob("*.jpg"))
if frames != [f"{n:06d}.jpg" for n in range(1, 1081)]:
    raise SystemExit(f"Incomplete camera reel at {take}. Found {len(frames)} frames.")
mux = (
    "[1:a]aresample=48000,volume=1.19[m];"
    "[2:a]atrim=0:36,asetpts=PTS-STARTPTS,volume=0.195,pan=stereo|c0=c0|c1=0.93*c0,"
    "afade=t=in:st=0:d=1,afade=t=out:st=32.2:d=3.7[b];"
    "[3:a]atrim=0:5.22,asetpts=PTS-STARTPTS,volume=0.239,pan=stereo|c0=0.87*c0|c1=c0,"
    "afade=t=in:st=0:d=1.45,afade=t=out:st=3.9:d=1.32,adelay=12340:all=1[f];"
    "[m][b][f]amix=inputs=3:duration=first:normalize=0,"
    "alimiter=limit=0.91:attack=6:release=80:level=false:latency=true,"
    "afade=t=in:st=0:d=0.16,afade=t=out:st=34.57:d=1.43[audio]"
)
args = [
    "ffmpeg","-hide_banner","-y","-loglevel","error",
    "-framerate","30","-start_number","1","-i",take/"%06d.jpg",
    "-i",sound/"FiveViews.wav","-stream_loop","-1","-i",sound/"Ripples.wav",
    "-i",sound/"Waterfall.wav","-filter_complex",mux,"-map","0:v:0","-map","[audio]",
    "-vf","scale=in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,"
          "format=yuv420p,setsar=1,fade=in:n=10,fade=out:s=1054:n=26",
    "-c:v","libx264","-preset","medium","-crf","18","-threads","8","-g","60",
    "-colorspace","bt709","-color_primaries","bt709","-color_trc","bt709",
    "-c:a","aac","-b:a","192k","-ar","48000","-t","36","-movflags","+faststart",
    "-metadata","title=七灯归途 · 云栖泽 · 湖上行",out,
]
sp.run(args,check=True,cwd=root)
probe = json.loads(sp.check_output(["ffprobe","-v","error","-of","json","-show_streams",out]))
v,a=probe["streams"]
assert (v["width"],v["height"],v["nb_frames"],v["avg_frame_rate"])==(1920,1080,"1080","30/1")
assert a["channels"]==2 and abs(float(a["duration"])-36)<.04
print("CRUISE PASS",take.name,v["codec_name"],a["codec_name"],v["nb_frames"],out.stat().st_size,"bytes")

# Keep the gallery playable even in a clean checkout without Builds/.
preview = root / "Docs/Preview/LakeTour.mp4"
preview.parent.mkdir(parents=True, exist_ok=True)
sp.run(["ffmpeg","-hide_banner","-y","-loglevel","error","-i",out,
        "-vf","scale=1280:720:flags=lanczos,format=yuv420p",
        "-c:v","libx264","-crf","21","-preset","medium","-threads","6","-g","60",
        "-c:a","copy","-movflags","+faststart",preview],check=True,cwd=root)
short = json.loads(sp.check_output(["ffprobe","-v","error","-of","json","-show_streams",preview]))
v,a = short["streams"]
assert (v["width"],v["height"],v["nb_frames"],v["avg_frame_rate"])==(1280,720,"1080","30/1")
assert a["channels"] == 2
print("CRUISE BOOK PASS",preview.name,preview.stat().st_size,"bytes")
