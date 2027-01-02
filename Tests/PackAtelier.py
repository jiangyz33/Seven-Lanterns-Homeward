"""Create one self-contained gallery from the project photos and film. Needs ffmpeg."""
import base64
import json
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / 'Docs'
FILM = 'Preview/Atelier.mp4'
DEST = ROOT / 'Builds/七灯归途-美术对照.html'


def pack():
    page = (DOCS / '美术前后对照.html').read_text('utf8')
    catalog = json.JSONDecoder().raw_decode(page.split('const catalog=', 1)[1])[0]
    packed = {}

    def include(name, path):
        if not path.is_file() or path.stat().st_size < 2048:
            raise ValueError(name)
        packed[name] = base64.b64encode(path.read_bytes()).decode('ascii')

    for section, items in catalog:
        for key, _, _ in items:
            name = 'Preview/' + key + '.jpg'
            include(name, DOCS / name)
            if section == '细看':
                continue
            other = name.replace('Skill', 'Hit') if section == '七职业' else 'Atelier/Before/' + key + '.jpg'
            include(other, DOCS / other)
    print(len(packed), 'photos')
    with tempfile.TemporaryDirectory() as tmp:
        film = Path(tmp) / 'gallery.mp4'
        subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-nostdin',
                        '-i', str(DOCS / FILM), '-vf', 'scale=1280:720:flags=lanczos',
                        '-c:v', 'libx264', '-preset', 'medium', '-threads:v', '4',
                        '-crf', '22', '-maxrate', '3250k', '-bufsize', '5800k',
                        '-pix_fmt', 'yuv420p', '-c:a', 'copy', '-movflags', '+faststart',
                        str(film)], check=True)
        include(FILM, film)

    # Blob URLs allow the full-size image links and native video seeking to
    # work from local files. Decode just the entries opened by this visitor.
    code = """
const urls=new Map()
function mediaFile(path){
    if(urls.has(path))return urls.get(path)
    let data=packed[path], blocks=[]
    if(!data)throw Error(path)
    const chunk=49152
    for(let i=0;i<data.length;i+=chunk){
        const part=atob(data.slice(i,i+chunk)), dst=new Uint8Array(part.length)
        for(let j=0;j<part.length;j++)dst[j]=part.charCodeAt(j)
        blocks.push(dst)
    }
    const uri=URL.createObjectURL(new Blob(blocks,{type:path.endsWith('.mp4')?'video/mp4':'image/jpeg'}))
    urls.set(path,uri)
    delete packed[path]
    return uri
}
"""
    token = 'const mediaFile=path=>path'
    if page.count(token) != 1:
        raise ValueError('Check gallery template')
    page = page.replace(token, 'const packed=' + json.dumps(packed, separators=(',', ':'), ensure_ascii=False) + '\n' + code)
    page = page.replace('未找到对应图片，请保留图册旁边的 Preview 与 Atelier 两个文件夹。', '图片读取失败，请确认图册文件已完整保存。')
    DEST.write_text(page, encoding='utf-8')
    print(DEST, DEST.stat().st_size, 'bytes')


if __name__ == '__main__':
    pack()
