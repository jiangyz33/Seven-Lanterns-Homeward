"""Compute the local luminance proxy on EmberFilm's same-tick camera pairs.

Uses OpenCV for decoding and NumPy for measurement. No image is modified.
Run with the FilmDuels folder and output.csv as positional arguments.
"""
from pathlib import Path
import argparse
import csv
import numpy as np
import cv2

COLUMNS=['Changed','Bright0','Bright1','Center0','Center1','Luma0','Luma1']


def inspect(folder,row):
    name=f"{int(row['Frame']):06d}.jpg"
    a,b=[cv2.imdecode(np.fromfile(d/name,np.uint8),cv2.IMREAD_COLOR) for d in [folder/'Embers',folder]]
    if a.shape!=b.shape or a.shape!=(1080,1920,3):
        raise ValueError('Expected two full-resolution camera frames')
    # Both renders are JPEG quality 93. Ignore small variations around edges.
    change=cv2.absdiff(a,b).sum(axis=2,dtype=np.uint16)>36
    nz=int(np.count_nonzero(change))
    counts=[]
    for x in (a,b):
        y=(x[:,:,2].astype(np.uint16)*54+x[:,:,1].astype(np.uint16)*183+x[:,:,0].astype(np.uint16)*19)>>8
        intense=(y>=220)&change
        counts.append([int(np.count_nonzero(intense)),int(np.count_nonzero(intense[270:810,480:1440])),
                       int(y[change].sum(dtype=np.uint64))])
    metrics=[nz]+[n for pair in zip(*counts) for n in pair]
    return {**row,**dict(zip(COLUMNS,metrics))}


def measure(reel,output):
    cv2.setNumThreads(1)
    with (reel/'lights.csv').open('r',encoding='utf-8-sig') as fd:
        data=list(csv.DictReader(fd))
    if not data:
        raise ValueError('No airborne lights')
    out=[]
    for epoch in data:
        out.append(inspect(reel,epoch))
    with output.open('w',encoding='utf8',newline='') as fd:
        w=csv.DictWriter(fd,list(out[0]),lineterminator='\n')
        w.writeheader()
        w.writerows(out)
    for label in ('Lamp','Sun'):
        selected=[row for row in out if row['Type']==label and row['Changed']>=200]
        if not selected:
            print('Outside view or under the 200-pixel limit',label)
            continue
        print('EMBER FILM PASS',label,'visible',len(selected),'totals',
              {k:sum(row[k] for row in selected) for k in COLUMNS})


if __name__=='__main__':
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('reel',type=Path)
    cli.add_argument('output',type=Path)
    a=cli.parse_args()
    measure(a.reel,a.output)
