"""Bake a TMP source face for the editor. Inputs are Noto Sans SC and KR VF
(OFL 1.1). Run with fonttools installed and both original font paths as args.
The runtime atlas is a separate static subset produced by DawnLettering.cs.
"""
from pathlib import Path
import sys
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
from fontTools.subset import Options, Subsetter
from fontTools.merge import Merger
from tempfile import TemporaryDirectory

def make(sc, kr, dest):
    paths=[]
    with TemporaryDirectory() as d:
        for i, source in enumerate([sc, kr]):
            f=TTFont(source, recalcTimestamp=False)
            cp=set(f.getBestCmap())
            def korean(c):
                return 0xac00<=c<=0xd7a3 or 0x1100<=c<=0x11ff or 0x3130<=c<=0x318f
            for table in ('GSUB','GPOS','GDEF','BASE','vhea','vmtx','prep','gasp'):
                if table in f:del f[table]
            opts=Options()
            opts.layout_features=[]
            opts.name_IDs=['*']
            sub=Subsetter(opts)
            sub.populate(unicodes={u for u in cp if korean(u)==bool(i) and u<=0xffff})
            sub.subset(f)
            instantiateVariableFont(f,{'wght':500},inplace=True,optimize=False)
            for t in ('STAT','gasp','DSIG'):
                if t in f:del f[t]
            path=str(Path(d)/f'{i}.ttf')
            f.save(path)
            paths.append(path)
        combined=Merger().merge(paths)
        names=combined['name']
        for rec in names.names[:]:
            if rec.nameID not in (0,5,13,14):names.names.remove(rec)
        for key, value in {1:'Lantern Script',2:'Regular',3:'SLH;LanternScript;1.1',4:'Lantern Script',6:'LanternScript'}.items():
            names.setName(value,key,3,1,0x409)
        combined.recalcTimestamp=False
        combined['head'].created=combined['head'].modified=3755376000
        combined.save(dest)
        t=TTFont(dest)
        for c in '日어灯語çМаршрут':
            assert ord(c) in t.getBestCmap(),c
        print(f"{dest} · {len(t.getBestCmap())} code points")
if __name__=='__main__':
    out=Path('Assets/Dawn/Editor/Typeset/LanternScript.ttf')
    out.parent.mkdir(parents=True,exist_ok=True)
    make(sys.argv[1],sys.argv[2],out)
