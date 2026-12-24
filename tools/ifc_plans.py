import sys,json,zlib,struct
from pathlib import Path
sys.path.insert(0,str(Path('Temp/ifc-python').resolve()))
import numpy as np
d=json.loads(Path('Temp/IFC/inventory.json').read_text(encoding='utf8'))
W,H=2200,720; scale=36; ox,oy=170,90
def png(path,a):
    def chunk(k,v):return struct.pack('!I',len(v))+k+v+struct.pack('!I',zlib.crc32(k+v)&0xffffffff)
    raw=b''.join(b'\0'+r.tobytes() for r in a)
    Path(path).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',W,H,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(raw))+chunk(b'IEND',b''))
for level,cut in [('piso1',-2.2),('piso2',1.6)]:
    a=np.full((H,W,3),247,dtype=np.uint8)
    def line(p,q,col,width=1):
        p=np.array([ox+(p[0]+24.85)*scale,oy+(p[1]+6.52)*scale]);q=np.array([ox+(q[0]+24.85)*scale,oy+(q[1]+6.52)*scale])
        n=max(2,int(np.linalg.norm(q-p)*2));pts=np.round(np.linspace(p,q,n)).astype(int)
        for dx in range(-width,width+1):
            for dy in range(-width,width+1):
                x=pts[:,0]+dx;y=pts[:,1]+dy;m=(x>=0)&(x<W)&(y>=0)&(y<H);a[y[m],x[m]]=col
    for x in range(0,51,5):line((x-24.85,-6.52),(x-24.85,7.28),(220,224,230),0)
    for y in range(0,15,5):line((-24.85,y-6.52),(24.95,y-6.52),(220,224,230),0)
    for e in d['elements']:
        if not e['min'][2]<=cut<=e['max'][2]:continue
        if e['type'] in ['IfcPlate','IfcMember']:continue
        arr=np.load('Temp/IFC/'+str(e['id'])+'.npz');v=arr['vertices'];f=arr['faces']
        col=(40,44,52) if 'Wall' in e['type'] else (35,125,195) if e['type']=='IfcWindow' else (40,160,85) if e['type']=='IfcDoor' else (160,100,45)
        for tri in v[f]:
            hits=[]
            for i,j in [(0,1),(1,2),(2,0)]:
                p,q=tri[i],tri[j]
                if (p[2]<cut)!=(q[2]<cut):hits.append(p+(q-p)*(cut-p[2])/(q[2]-p[2]))
            if len(hits)==2:line(hits[0],hits[1],col)
    png('Temp/IFC/'+level+'.png',a)
