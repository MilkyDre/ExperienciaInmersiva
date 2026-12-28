"""Check evaluated facial deformations in the delivered holographic Blender file."""
import bpy, sys, os, json, math
root=sys.argv[sys.argv.index('--')+1]
version=sys.argv[sys.argv.index('--')+2] if len(sys.argv)>sys.argv.index('--')+2 else 'V2'
out=os.path.join(root,'Assets/_Project/Art/Models/DrakeOriginal',version)
bpy.ops.wm.open_mainfile(filepath=os.path.join(out,'Drake_Holograma_'+version+'.blend'))
ctrl=bpy.data.objects['DRAKE_Facial_Controls']
ctrl.animation_data_clear()
channels=list(k for k in ctrl.keys() if k!='_RNA_UI')
def reset():
    for k in channels:ctrl[k]=0.
    ctrl.update_tag();bpy.context.view_layer.update()
def points(name):
    obj=bpy.data.objects[name].evaluated_get(bpy.context.evaluated_depsgraph_get())
    data=obj.to_mesh();p=[obj.matrix_world@v.co for v in data.vertices];obj.to_mesh_clear();return p
checks={}
for channel,names in [('jawOpen',['Rostro_continuo','Labio_inferior','Barba_anatomica']),('viseme_A',['Labio_inferior']),('viseme_E',['Labio_inferior']),('viseme_I',['Labio_inferior']),('viseme_F',['Labio_inferior']),('viseme_O',['Labio_superior','Labio_inferior']),('viseme_U',['Labio_superior']),('BlinkLeft',['Parpado_L']),('BlinkRight',['Parpado_R'])]:
    reset();before={n:points(n) for n in names}
    ctrl[channel]=1.;ctrl.update_tag();bpy.context.view_layer.update()
    checks[channel]={}
    for name in names:
        after=points(name);delta=max((a-b).length for a,b in zip(before[name],after))
        assert math.isfinite(delta) and delta>.0001,(channel,name,delta)
        checks[channel][name]={'max_displacement_m':round(delta,6)}
        if channel.startswith('Blink'):
            gap=max(p.z for p in after[:64])-min(p.z for p in after[:64])
            assert gap<.00001,(channel,'eyelid seam not closed',gap)
            checks[channel][name]['closed_seam_gap_m']=gap
reset()
assert bpy.data.objects['Labio_superior'].data.shape_keys.key_blocks['viseme_M'] is not None
report={'evaluated_deformation_checks':checks,'passed':True,'limits':['M is the neutral closed-mouth pose, not an independent deformation.','No automatic audio synchronization.','Not validated in Unity Play or native 4K.','Visual realism remains a work in progress.']}
with open(os.path.join(out,'pruebas_faciales.json'),'w',encoding='utf8') as f:json.dump(report,f,indent=2)
print(json.dumps(report))
