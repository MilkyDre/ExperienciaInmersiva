"""Drake V2: original parametric sculpture, continuous garments and driven facial study.
Run: blender -b --factory-startup --python tools/blender/drake_refined.py -- ROOT
"""
import bpy, math, os, sys, json, random
from mathutils import Vector, Matrix
from math import sin, cos, pi, exp, sqrt
ROOT=sys.argv[sys.argv.index('--')+1]
OUT=os.path.join(ROOT,'Assets/_Project/Art/Models/DrakeOriginal/V3')
os.makedirs(OUT,exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
random.seed(19)
parts=[]; facial=[]
def material(name,c,rough=.6,metal=0,grain=160,depth=.00025):
    m=bpy.data.materials.new(name); m.diffuse_color=(*c,1);m.use_nodes=True
    n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=grain;noise.inputs['Detail'].default_value=3
    bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.24;bump.inputs['Distance'].default_value=depth
    l.new(noise.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],p.inputs['Normal'])
    ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].color=(*(v*.67 for v in c),1);ramp.color_ramp.elements[1].color=(*(min(1,v*1.15) for v in c),1)
    l.new(noise.outputs['Fac'],ramp.inputs[0]);l.new(ramp.outputs[0],p.inputs['Base Color'])
    return m
skin=material('Piel_porosa',(.27,.125,.075),.65,grain=185,depth=.00024)
skin.node_tree.nodes.get('Principled BSDF').inputs['Subsurface Weight'].default_value=.07
lipmat=material('Labios_naturales',(.29,.105,.075),.5,grain=180,depth=.0001)
coat=material('Jubon_lana_indigo',(.018,.032,.043),.84,grain=290,depth=.00035)
leather=material('Cuero_envejecido',(.055,.023,.011),.58,grain=110,depth=.0007)
linen=material('Lino_marfil',(.50,.45,.34),.88,grain=360,depth=.0002)
gold=material('Laton_desgastado',(.36,.21,.065),.43,.72,grain=90)
hairmat=material('Barba_castana',(.045,.018,.008),.85,grain=210)
dark=material('Boca_interior',(.014,.002,.003),.8)
teethmat=material('Dentina',(.52,.46,.34),.4)
eyemat=material('Esclera',(.55,.50,.40),.25,depth=.00001)
irismat=material('Iris_gris_verde',(.055,.10,.073),.23,grain=90)
pupilmat=material('Pupila',(.001,.001,.001),.2)
def mesh(name,verts,faces,mat):
    data=bpy.data.meshes.new(name);data.from_pydata(verts,[],faces);data.update()
    o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);data.materials.append(mat)
    for p in data.polygons:p.use_smooth=True
    parts.append(o);return o
def uv(name,pos,scale,mat,seg=40,rings=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings,location=pos)
    o=bpy.context.object;o.name=name;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(mat)
    for p in o.data.polygons:p.use_smooth=True
    parts.append(o);return o
def tube(name,pts,r,mat):
    verts=[];faces=[];N=8
    for i,p in enumerate(pts):
        tangent=Vector(pts[min(i+1,len(pts)-1)])-Vector(pts[max(i-1,0)])
        tangent.normalize();a=tangent.cross(Vector((0,1,0)))
        if a.length<.01:a=tangent.cross(Vector((1,0,0)))
        a.normalize();b=tangent.cross(a)
        for j in range(N):verts.append(Vector(p)+r*(cos(j*2*pi/N)*a+sin(j*2*pi/N)*b))
    for i in range(len(pts)-1):
        for j in range(N):a=i*N+j;b=i*N+(j+1)%N;faces.append((a,b,b+N,a+N))
    return mesh(name,verts,faces,mat)
def loft(name,levels,mat,n=64,fold=.002):
    # levels: z, centerX, centerY, radiusX, radiusY
    dense=[]
    for i in range(len(levels)-1):
        a=levels[max(0,i-1)];b=levels[i];c=levels[i+1];d=levels[min(len(levels)-1,i+2)]
        for step in range(8):
            t=step/8
            dense.append(tuple(.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t) for k in range(5)))
    dense.append(levels[-1]);levels=dense
    v=[];f=[]
    for i,(z,x,y,rx,ry) in enumerate(levels):
        for j in range(n):
            a=j*2*pi/n; wrinkle=fold*.30*(sin(7*a+z*24)+.35*sin(13*a-z*38))
            v.append((x+(rx+wrinkle)*cos(a),y+(ry+wrinkle)*sin(a),z))
    for i in range(len(levels)-1):
        for j in range(n):a=i*n+j;b=i*n+(j+1)%n;f.append((a,b,b+n,a+n))
    f.append(tuple(reversed(range(n))));f.append(tuple((len(levels)-1)*n+j for j in range(n)))
    return mesh(name,v,f,mat)
# Body proportions ~1.80m. Continuous tailored jacket rather than overlapping capsules.
body=loft('Jubon_sastreria',[(.87,0,0,.175,.105),(.93,0,0,.19,.12),(1.00,0,0,.155,.105),(1.06,0,0,.148,.10),(1.16,0,0,.17,.115),(1.28,0,0,.20,.12),(1.37,0,.005,.215,.105),(1.42,0,.008,.19,.085),(1.455,0,.01,.075,.055)],coat,96,.0018)
for s in [-1,1]:
    loft('Calza',[(.39,s*.09,.012,.058,.06),(.52,s*.09,.01,.06,.067),(.66,s*.09,0,.073,.075),(.81,s*.09,0,.086,.085),(.95,s*.088,0,.09,.092)],coat,48,.002)
    loft('Bota_cana',[(.09,s*.09,.01,.056,.07),(.15,s*.09,.012,.052,.065),(.28,s*.09,.015,.055,.066),(.41,s*.09,.014,.066,.072),(.45,s*.09,.012,.068,.073)],leather,48,.001)
    uv('Bota_empeine',(s*.09,-.065,.065),(.064,.132,.055),leather)
    uv('Suela',(s*.09,-.06,.022),(.068,.143,.018),leather)
    loft('Manga_continua',[(.98,s*.30,-.025,.042,.048),(1.04,s*.302,-.018,.046,.052),(1.14,s*.29,-.006,.056,.06),(1.23,s*.27,.005,.062,.067),(1.34,s*.235,.009,.072,.078),(1.40,s*.207,.01,.071,.077)],coat,64,.0025)
    loft('Puno_lino',[(.955,s*.30,-.025,.045,.051),(.98,s*.30,-.025,.048,.054),(1.00,s*.30,-.025,.045,.051)],linen,48,.001)
    uv('Palma',(s*.30,-.025,.91),(.038,.023,.06),skin)
    for j in range(4):
        x=s*(.274+j*.018);z=.88
        tube('Dedo',[(x,-.025,z),(x,-.033,z-.032),(x,-.046,z-.062+abs(j-1.5)*.008)],.008,skin)
        uv('Una',(x,-.053,z-.052+abs(j-1.5)*.008),(.005,.0015,.009),linen,20,12)
    tube('Pulgar',[(s*.27,-.024,.93),(s*.253,-.043,.905),(s*.249,-.05,.88)],.012,skin)
    # jacket seams and double rows of contrasting stitching
    tube('Costura_manga',[(s*.205,-.065,1.39),(s*.25,-.061,1.26),(s*.29,-.056,1.13),(s*.30,-.071,.995)],.0015,leather)
    for xoff in [-.003,.003]:
        tube('Vivo_frontal',[(s*.018+xoff,-.11,.92),(s*.018+xoff,-.111,1.06),(s*.018+xoff,-.125,1.25),(s*.018+xoff,-.079,1.42)],.0011,gold)
for i in range(10):uv('Boton_laton',(0,-(.117 if i<5 else .125),1.035+i*.032),(.006,.004,.006),gold,20,12)
loft('Cinturon',[(1.00,0,0,.159,.111),(1.039,0,0,.157,.109)],leather,96,0)
tube('Hebilla',[(-.025,-.117,1.004),(-.025,-.117,1.036),(.025,-.117,1.036),(.025,-.117,1.004),(-.025,-.117,1.004)],.003,gold)
loft('Cuello',[(1.415,0,.015,.062,.055),(1.49,0,.01,.054,.052),(1.54,0,.009,.052,.049)],skin,64,0)
# Pleated linen collar as a connected folded strip.
v=[];f=[]
for i in range(257):
    a=i*2*pi/256
    for radius,z in [(.058,1.465),(.105,1.452)]:v.append((radius*cos(a),radius*.85*sin(a),z+.007*sin(a*32)))
for i in range(256):f.append((i*2,i*2+1,i*2+3,i*2+2))
mesh('Gorguera_plegada',v,f,linen)
# Face: sectioned head mesh with integrated nose, orbital hollows, cheeks, chin and age creases.
profiles=[(1.49,.031,.041),(1.505,.045,.057),(1.525,.060,.065),(1.55,.073,.070),(1.58,.079,.075),(1.61,.084,.078),(1.64,.087,.079),(1.67,.086,.079),(1.70,.084,.078),(1.73,.080,.073),(1.755,.065,.063),(1.775,.036,.038),(1.782,.002,.003)]
def profile(z):
    for index,(a,b) in enumerate(zip(profiles,profiles[1:])):
        if a[0]<=z<=b[0]:
            t=(z-a[0])/(b[0]-a[0]); prev=profiles[max(0,index-1)]; nxt=profiles[min(len(profiles)-1,index+2)]
            def interp(k):
                m0=(b[k]-prev[k])/(b[0]-prev[0])*(b[0]-a[0]);m1=(nxt[k]-a[k])/(nxt[0]-a[0])*(b[0]-a[0])
                return (2*t**3-3*t*t+1)*a[k]+(t**3-2*t*t+t)*m0+(-2*t**3+3*t*t)*b[k]+(t**3-t*t)*m1
            return interp(1),interp(2)
    return profiles[-1][1:]
def g(x,z,cx,cz,sx,sz):return exp(-((x-cx)/sx)**2-((z-cz)/sz)**2)
def surface(x,z):
    rx,ry=profile(max(1.49,min(1.781,z)));u=min(.999,abs(x)/rx)
    y=-ry*sqrt(1-u*u)
    y-=.032*g(x,z,0,1.635,.017,.049)+.026*g(x,z,0,1.607,.021,.013)
    y-=.008*g(x,z,0,1.525,.036,.018)
    for s in [-1,1]:
        y+=.003*g(x,z,s*.035,1.659,.025,.018)
        y-=.012*g(x,z,s*.047,1.628,.025,.014)
        y-=.010*g(x,z,s*.030,1.678,.028,.008)
        y+=.006*g(x,z,s*.040,1.589,.012,.025)
        y+=.0015*g(x,z,s*.027,1.586,.002,.019)
        y+=.0012*g(x,z,s*.055,1.648,.014,.0015)
        y+=.0014*g(x,z,s*.010,1.689,.0015,.014)
        y-=.003*g(x,z,s*.016,1.604,.007,.008)
    y-=.005*g(x,z,0,1.573,.035,.019)
    # Forehead creases remain shallow instead of painted dark stripes.
    for zz in [1.699,1.707,1.716]:y+=.00055*g(x,z,0,zz+.001*sin(x*90),.052,.0009)
    return y
v=[];f=[];N=160;R=140
for i in range(R+1):
    z=1.49+(1.782-1.49)*i/R;rx,ry=profile(z)
    for j in range(N):
        a=j*2*pi/N;x=rx*sin(a);y=-ry*cos(a)
        if cos(a)>0:y=surface(x,z)
        v.append((x,y,z))
for i in range(R):
    for j in range(N):
        a=i*N+j;b=i*N+(j+1)%N
        center=(Vector(v[a])+Vector(v[b])+Vector(v[a+N])+Vector(v[b+N]))/4
        # Actual openings for eyes and mouth, backed by interior anatomy.
        eyehole=any(((center.x-s*.035)/.025)**2+((center.z-1.659)/.014)**2<1 for s in [-1,1])
        mouthhole=(center.x/.027)**2+((center.z-1.568)/.003)**2<1
        if center.y<-.03 and (eyehole or mouthhole):continue
        f.append((a,b,b+N,a+N))
f.append(tuple(reversed(range(N))));f.append(tuple(R*N+j for j in range(N)))
head=mesh('Rostro_continuo',v,f,skin)
for s in [-1,1]:
    uv('Oreja',(s*.087,.008,1.625),(.015,.024,.035),skin)
    tube('Helice_oreja',[(s*(.09+.008*sin(t*pi)),.008-.017*cos(t*pi),1.625+.029*sin(t*pi)) for t in [i/24*2 for i in range(25)]],.003,skin)
    uv('Narina',(s*.012,-.114,1.603),(.004,.003,.0026),dark,24,16)
    uv('Globo_ocular',(s*.035,-.062,1.659),(.018,.013,.012),eyemat)
    uv('Iris',(s*.035,-.0748,1.659),(.0055,.0009,.0055),irismat,40,24)
    uv('Pupila',(s*.035,-.0756,1.659),(.0022,.0005,.0022),pupilmat,24,16)
    # Annular eyelid surface closes over the eyeball instead of translating a capsule.
    verts=[];faces=[];seg=64
    for ring in range(9):
        t=ring/8
        for j in range(seg):
            a=j*2*pi/seg;x=s*.035+(.016+.014*t)*cos(a);z=1.659+(.0055+.015*t)*sin(a)
            y=(-.075*(1-t)+surface(x,z)*t)-.0003
            globe=((x-s*.035)/.018)**2+((z-1.659)/.012)**2
            if globe<1:y=min(y,-.062-.013*sqrt(1-globe)-.001)
            verts.append((x,y,z))
    for ring in range(8):
        for j in range(seg):a=ring*seg+j;b=ring*seg+(j+1)%seg;faces.append((a,b,b+seg,a+seg))
    lid=mesh('Parpado_L' if s<0 else 'Parpado_R',verts,faces,skin)
    lid.shape_key_add(name='Basis');key=lid.shape_key_add(name='BlinkLeft' if s<0 else 'BlinkRight')
    for i,p in enumerate(key.data):
        t=(i//seg)/8;a=(i%seg)*2*pi/seg
        p.co.z-=.0055*sin(a)*(1-t);p.co.y-=.003*(1-t)
        globe=((p.co.x-s*.035)/.018)**2+((p.co.z-1.659)/.012)**2
        iris=((p.co.x-s*.035)/.0065)**2+((p.co.z-1.659)/.0065)**2
        if globe<1:p.co.y=min(p.co.y,-.062-.013*sqrt(1-globe)-.0015)
        if iris<1:p.co.y=min(p.co.y,-.077-.001*sqrt(1-iris))
    facial.append(lid)
    for k in range(40):
        x=s*(.012+.047*k/40);z=1.677+.005*sin(k*pi/40)
        tube('Pelo_ceja',[(x,surface(x,z)-.002,z),(x+s*.003,surface(x,z)-.003,z+.003)],.00045,hairmat)
# Lip strips have a shared seam at rest; supported visemes reshape the same topology.
mouthparts=[]
for upper in [True,False]:
    verts=[];faces=[];n=64
    for r in range(5):
        t=r/4
        for i in range(n+1):
            u=-1+2*i/n;x=.030*u;fade=max(0,1-u*u)
            seam=1.568+.001*cos(u*pi)
            dz=(.004 if upper else -.005)*fade*t
            z=seam+dz;y=surface(x,z)-.002-.004*sin(pi*t)*fade
            verts.append((x,y,z))
    for r in range(4):
        for i in range(n):a=r*(n+1)+i;faces.append((a,a+1,a+n+2,a+n+1))
    o=mesh('Labio_superior' if upper else 'Labio_inferior',verts,faces,lipmat);mouthparts.append(o)
uv('Cavidad_bucal',(0,-.041,1.556),(.027,.012,.020),dark)
for bottom in [False,True]:
    for i in range(10):
        a=-1+2*i/9
        o=uv('Diente_inferior' if bottom else 'Diente_superior',(.025*a,-.052+.008*a*a,1.552 if bottom else 1.568),(.0028,.003,.0048),teethmat,20,12)
        if bottom:mouthparts.append(o)
tongue=uv('Lengua',(0,-.041,1.542),(.021,.010,.004),lipmat);mouthparts.append(tongue)
# Hair curves follow the face rather than solid moustache blobs.
beard=[]
for i in range(2200):
    x=random.uniform(-.064,.064);z=random.uniform(1.505,1.575)
    if abs(x)<.033 and z>1.55:continue
    rx,_=profile(z)
    if abs(x)>rx*.95:continue
    y=surface(x,z)-.001
    length=.007+.018*exp(-(x/.030)**2)*exp(-((z-1.53)/.038)**2)
    o=tube('Barba_mechon',[(x,y,z),(x*.98,y-.0015,z-length*.4),(x*.94,y-.001,z-length)],random.uniform(.00018,.00035),hairmat);beard.append(o)
for s in [-1,1]:
    for i in range(650):
        x=s*random.uniform(.003,.038);z=1.587-.09*abs(x)+random.uniform(-.003,.002);y=surface(x,z)-.0015
        tube('Bigote_mechon',[(x,y,z),(x+s*.003,y-.002,z-.003),(x+s*.006,y-.001,z-.004+abs(x)*.12)],.00023,hairmat)
loft('Cabello_nuca',[(1.57,0,.043,.080,.04),(1.66,0,.033,.088,.064),(1.73,0,.026,.083,.067),(1.77,0,.02,.055,.05)],hairmat,64,.001)
loft('Gorra_corsario',[(1.746,0,.007,.098,.085),(1.759,0,.008,.12,.10),(1.784,.012,.014,.125,.095),(1.807,.017,.016,.10,.076),(1.818,.017,.017,.02,.02)],leather,96,.001)
tube('Galon_gorra',[(.103*cos(a),.008+.089*sin(a),1.758) for a in [i*2*pi/128 for i in range(129)]],.002,gold)
uv('Broche_gorra',(-.055,-.078,1.775),(.014,.004,.017),gold)
# Raised three-corner brim, fitted coat skirts and diagonal leather baldric.
brimverts=[];brimfaces=[]
for r in range(9):
    t=r/8
    for j in range(192):
        a=j*2*pi/192;corner=.5+.5*cos(3*a+pi/2)
        radius=.096+t*(.037+.018*corner)
        brimverts.append((radius*cos(a),.008+radius*.82*sin(a),1.751+t*t*(.012+.075*(1-corner))))
for r in range(8):
    for j in range(192):
        a=r*192+j;b=r*192+(j+1)%192;brimfaces.append((a,b,b+192,a+192))
mesh('Tricornio_ala',brimverts,brimfaces,leather)
tube('Ribete_tricornio',brimverts[-192:]+[brimverts[-192]],.0015,gold)
for side in [-1,1]:
    verts=[];faces=[]
    for row in range(25):
        t=row/24;z=.67+.36*t
        for col in range(33):
            a=(-pi/2+.20)+(pi+.3)*col/32
            x=side*(.02+(.21-.06*t)*cos(a));y=(.14-.035*t)*sin(a)
            verts.append((x,y-.006*sin(col*.9)*sin(pi*t),z+.012*sin(col*.2)*(1-t)))
    for r in range(24):
        for j in range(32):
            a=r*33+j;faces.append((a,a+1,a+34,a+33))
    skirt=mesh('Faldon_abrigo',verts,faces,coat)
    tube('Ribete_faldon',[verts[j] for j in range(33)],.002,leather)
    for j in range(6):
        z=.71+j*.052
        uv('Boton_abrigo',(side*.06,-.145,z),(.006,.003,.006),gold,20,12)
strapverts=[];strapfaces=[]
for i in range(40):
    t=i/39;x=-.145+.29*t;z=1.39-.37*t
    for offset in [-.020,.020]:strapverts.append((x+offset,-.125-.012*sin(pi*t),z+offset*.7))
for i in range(39):strapfaces.append((2*i,2*i+1,2*i+3,2*i+2))
mesh('Bandolera_cuero',strapverts,strapfaces,leather)
for edge in [0,1]:tube('Costura_bandolera',strapverts[edge::2],.001,gold)
# Jaw rotation affects skin, chin, beard, lower teeth, tongue and lower lip together.
# Tailoring: soften the sparse construction rings without smoothing the facial controls.
for obj in parts:
    if obj.name.startswith('Faldon_abrigo'):
        mod=obj.modifiers.new('Suavizado_sastreria','SUBSURF');mod.levels=1;mod.render_levels=1
    if obj.name.startswith('Gorguera'):
        obj.hide_render=True;obj.hide_viewport=True
# Open linen collar and leather lapels replace the rigid circular ruff.
for side in [-1,1]:
    o=mesh('Cuello_camisa',[(side*.038,-.048,1.47),(side*.072,-.065,1.445),(side*.092,-.105,1.39),(side*.037,-.115,1.405),(side*.020,-.083,1.445)],[(0,1,2,3,4)],linen)
    sol=o.modifiers.new('Grosor_lino','SOLIDIFY');sol.thickness=.0015
    bevel=o.modifiers.new('Bordes_lino','BEVEL');bevel.width=.003;bevel.segments=3
    o=mesh('Solapa_cuero',[(side*.080,-.084,1.425),(side*.150,-.101,1.38),(side*.068,-.131,1.21),(side*.037,-.132,1.28)],[(0,1,2,3)],leather)
    sol=o.modifiers.new('Grosor_solapa','SOLIDIFY');sol.thickness=.003
    tube('Costura_solapa',[tuple(v.co) for v in o.data.vertices]+[tuple(o.data.vertices[0].co)],.001,gold)
    for i in range(6):
        z=1.14+i*.035
        tube('Alamar_abrigo',[(side*.038,-.131,z),(side*.083,-.128,z+.005),(side*.088,-.126,z)],.002,linen)
# Reduce the high, cylindrical forehead and carry the hat with it.
bpy.context.view_layer.update()
for obj in parts:
    inv=obj.matrix_world.inverted()
    for vertex in obj.data.vertices:
        p=obj.matrix_world@vertex.co
        if p.z>1.685:p.z=1.685+(p.z-1.685)*.74;vertex.co=inv@p
pivot=Vector((0,.015,1.62))
def jaw(v,amount,weight=1):
    p=Vector(v);q=p-pivot;q=Matrix.Rotation(.20*amount,3,'X')@q
    return p.lerp(q+pivot,weight)
bpy.context.view_layer.update()
def consolidate(objects,name):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:obj.select_set(True);parts.remove(obj)
    bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join()
    result=bpy.context.object;result.name=name;parts.append(result);return result
beard=[consolidate(beard,'Barba_anatomica')]
consolidate([o for o in parts if o.name.startswith('Bigote_mechon')],'Bigote')
consolidate([o for o in parts if o.name.startswith('Pelo_ceja')],'Cejas')
targets=[head]+mouthparts+beard
for o in targets:
    o.shape_key_add(name='Basis')
    for name,opening,width,pucker in [('jawOpen',1,1,0),('viseme_A',.9,1,0),('viseme_E',.30,1.16,0),('viseme_I',.18,1.20,0),('viseme_O',.65,.72,.008),('viseme_U',.25,.64,.010),('viseme_M',0,1,0),('viseme_F',.12,1,0)]:
        k=o.shape_key_add(name=name)
        for i,p in enumerate(k.data):
            world=o.matrix_world@o.data.vertices[i].co
            lower=o.name.startswith(('Labio_inferior','Diente_inferior','Lengua','Barba'))
            w=max(0,min(1,(1.572-world.z)/(.009+.025*min(1,abs(world.x)/.075)))) if o==head or o.name.startswith('Barba') else (1 if lower else 0)
            changed=jaw(world,opening,w)
            if o.name.startswith('Labio'):
                influence=max(0,1-(world.x/.032)**4)
                changed.x*=width;changed.y-=pucker*influence
                if name=='viseme_F' and lower:changed.z+=.003*influence
            p.co=o.matrix_world.inverted()@changed
    facial.append(o)
# One animator-facing controller; drivers retained in both Blender versions.
bpy.ops.object.empty_add();ctrl=bpy.context.object;ctrl.name='DR캐KE_Facial_Controls'.replace('캐','A')
channels=['jawOpen','viseme_A','viseme_E','viseme_I','viseme_O','viseme_U','viseme_M','viseme_F','BlinkLeft','BlinkRight']
for name in channels:
    ctrl[name]=0.;ctrl.id_properties_ui(name).update(min=0,max=1)
for o in facial:
    for key in list(o.data.shape_keys.key_blocks)[1:]:
        dr=key.driver_add('value').driver;dr.type='SCRIPTED';var=dr.variables.new();var.name='value';var.targets[0].id=ctrl;var.targets[0].data_path='["'+key.name+'"]';dr.expression='value'
for name in channels:
    for frame,value in [(1,0),(240,0)]:ctrl[name]=value;ctrl.keyframe_insert(data_path='["'+name+'"]',frame=frame)
for idx,name in enumerate(channels[:8]):
    f=10+idx*23
    for frame,value in [(f,0),(f+7,1),(f+16,0)]:ctrl[name]=value;ctrl.keyframe_insert(data_path='["'+name+'"]',frame=frame)
for name in channels[-2:]:
    for frame,value in [(200,0),(204,1),(207,1),(212,0)]:ctrl[name]=value;ctrl.keyframe_insert(data_path='["'+name+'"]',frame=frame)
scene=bpy.context.scene;scene.frame_start=1;scene.frame_end=240;scene.render.fps=30;scene.frame_set(1)
scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=True
scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.015,.02,.03,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.35
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for pos,power,size in [((1.5,-2.5,3),180,2),((-1.5,-.7,2),65,1.5),((.8,1,2.4),220,1)]:
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;aim(o,(0,0,1.5))
bpy.ops.object.camera_add(location=(.65,-2.5,1.75));cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=.49;aim(cam,(0,-.015,1.64));scene.camera=cam
scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
def render(name):scene.render.filepath=os.path.join(OUT,name+'.png');bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'Drake_Estudio_V3.blend'))
render('rostro_neutro')
scene.frame_set(17);render('mandibula_abierta')
scene.frame_set(205);render('parpadeo_cerrado')
scene.frame_set(1)
cam.location=(2,-4,2.0);cam.data.ortho_scale=2.05;aim(cam,(0,0,.94));render('cuerpo_completo')
# Hologram keeps shaded surfaces visible, with restrained cyan emission and horizontal scan modulation.
for m in set(o.data.materials[0] for o in parts):
    n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF')
    tex=n.new('ShaderNodeTexCoord');sep=n.new('ShaderNodeSeparateXYZ');mul=n.new('ShaderNodeMath');mul.operation='MULTIPLY';mul.inputs[1].default_value=450
    wave=n.new('ShaderNodeMath');wave.operation='SINE';scale=n.new('ShaderNodeMath');scale.operation='MULTIPLY_ADD';scale.inputs[1].default_value=.025;scale.inputs[2].default_value=.07
    l.new(tex.outputs['Generated'],sep.inputs[0]);l.new(sep.outputs['Z'],mul.inputs[0]);l.new(mul.outputs[0],wave.inputs[0]);l.new(wave.outputs[0],scale.inputs[0])
    p.inputs['Emission Color'].default_value=(.015,.48,.65,1);l.new(scale.outputs[0],p.inputs['Emission Strength'])
    # A predominantly opaque surface preserves facial depth; rim light supplies the projection cue.
    p.inputs['Metallic'].default_value=.15
cam.location=(.65,-2.5,1.75);cam.data.ortho_scale=.49;aim(cam,(0,-.015,1.64))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'Drake_Holograma_V3.blend'))
render('holograma_neutro');scene.frame_set(17);render('holograma_habla');scene.frame_set(205);render('holograma_parpadeo')
scene.frame_set(1)
report={'objects':len(parts),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in parts),'facial_meshes':len(facial),'controls':channels,'demo_frames':240,'audio_sync':False,'note':'Original parametric study; no full-body skeleton, no Unity replacement.'}
with open(os.path.join(OUT,'validacion.json'),'w') as f:json.dump(report,f,indent=2)
print('DRAKE_V2_COMPLETE',report)
