import sys, json
from pathlib import Path
sys.path.insert(0, str(Path('Temp/ifc-python').resolve()))
import ifcopenshell
import ifcopenshell.geom
import ifcopenshell.util.element
import numpy as np

source = Path(sys.argv[1])
model = ifcopenshell.open(str(source))
settings = ifcopenshell.geom.settings()
settings.set(settings.USE_WORLD_COORDS, True)
out = Path('Temp/IFC'); out.mkdir(parents=True, exist_ok=True)
report = {'source': source.name, 'schema': model.schema, 'storeys': [], 'elements': [], 'errors': []}
for s in model.by_type('IfcBuildingStorey'):
    report['storeys'].append({'id': s.id(), 'name': s.Name, 'elevation': s.Elevation})
for p in model.by_type('IfcProduct'):
    if not p.Representation or p.is_a('IfcOpeningElement'): continue
    try:
        shape = ifcopenshell.geom.create_shape(settings, p)
        v = np.array(shape.geometry.verts).reshape(-1,3)
        f = np.array(shape.geometry.faces).reshape(-1,3)
        if not len(v): continue
        container = ifcopenshell.util.element.get_container(p)
        report['elements'].append({'id':p.id(),'guid':p.GlobalId,'type':p.is_a(),'name':p.Name,'storey':container.id() if container else None,'min':v.min(0).tolist(),'max':v.max(0).tolist(),'vertices':len(v),'triangles':len(f)})
        np.savez_compressed(out / (str(p.id())+'.npz'), vertices=v, faces=f)
    except Exception as e: report['errors'].append({'id':p.id(),'error':str(e)})
(out/'inventory.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
print(json.dumps({'storeys':report['storeys'],'elements':len(report['elements']),'errors':report['errors']},ensure_ascii=False),flush=True)
