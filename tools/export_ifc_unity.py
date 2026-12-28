import sys,json,struct,hashlib
from pathlib import Path
sys.path.insert(0,str(Path('Temp/ifc-python').resolve()))
import numpy as np
root=Path('Assets/_Project/Art/Models/CentroIFC');root.mkdir(parents=True,exist_ok=True)
d=json.loads(Path('Temp/IFC/inventory.json').read_text(encoding='utf8'))
with (root/'centro.bytes').open('wb') as f:
    f.write(struct.pack('<i',len(d['elements'])))
    for e in d['elements']:
        a=np.load('Temp/IFC/'+str(e['id'])+'.npz');v=a['vertices'];faces=a['faces'].copy()
        # Rotate Z-up into Y-up; this transform has determinant +1.
        u=np.column_stack((v[:,0]+24.85,v[:,2],-(v[:,1]+6.52))).astype('<f4')
        faces=faces.astype('<i4')
        f.write(struct.pack('<iii',e['id'],len(v),faces.size));f.write(u.tobytes());f.write(faces.tobytes())
d['sourceSha256']=hashlib.sha256(Path(sys.argv[1]).read_bytes()).hexdigest()
d['coordinateTransform']='Unity X = IFC X + 24.85; Unity Y = IFC Z; Unity Z = -(IFC Y + 6.52). Metres.'
(root/'inventory.json').write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')
print(root, (root/'centro.bytes').stat().st_size)
