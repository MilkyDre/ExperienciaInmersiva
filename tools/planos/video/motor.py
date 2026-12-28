"""Motor de video: dibuja la escena horneada por prepara.py con moderngl (sin tarjeta de video) y los shaders del proyecto."""
import os, sys, json, re, numpy as np, moderngl
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
import escena as E, fbx_unity
from PIL import Image, ImageDraw, ImageFont
G = E.guids(); A = E.ROOT + '/Assets/_Project/'
VS = '''#version 430
in vec3 p; in vec4 n; in vec2 uv; in vec4 gi; uniform mat4 VP, M; uniform vec4 corte_y; out vec3 wp; out vec3 wn; out vec2 tuv; out vec3 lg; flat out int sonda; out float gl_ClipDistance[1];
void main(){ vec4 w=M*vec4(p,1.); wp=w.xyz; wn=mat3(M)*n.xyz; tuv=uv; lg=gi.rgb; sonda=int(floor(gi.a*1.+.5)); gl_Position=VP*w; gl_ClipDistance[0]=dot(w.xyz,corte_y.xyz)+corte_y.w; }'''
RUIDO = '''
float H2(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);} float Fall(float a,float b,float x){return 1.-smoothstep(b,a,x);}
float VN(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(H2(i),H2(i+vec2(1,0)),f.x),mix(H2(i+vec2(0,1)),H2(i+vec2(1,1)),f.x),f.y);}
float hs(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);} float ns(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hs(i),hs(i+vec2(1,0)),f.x),mix(hs(i+vec2(0,1)),hs(i+1.),f.x),f.y);}
float fbm(vec2 p){return ns(p)*.55+ns(p*2.03)*.28+ns(p*4.11)*.12+ns(p*8.1)*.05;} float WD(float a,float b){return mod(a-b+540.,360.)-180.;}
float Stars(float az,float el){vec2 c=floor(vec2(az,el)/1.4),f=fract(vec2(az,el)/1.4)-.5;float h=H2(c);if(h>.30)return 0.;vec2 q=(vec2(H2(c+7.1),H2(c+13.7))-.5)*.5;float d=length(f-q),s=mix(.08,.18,H2(c+3.3));return Fall(s,0.,d)*(.78+.22*sin(6.2831853*.35*fase+h*60.))*mix(.35,1.,H2(c+21.));}
vec2 Boat(float dx,float y,float sc,float bob){vec2 p=vec2(dx,y-bob)/sc;float hull=step(0.,p.y)*step(p.y,.22)*step(abs(p.x),1.-p.y*1.4),mast=step(abs(p.x),.03)*step(0.,p.y)*step(p.y,1.75),sa=step(.28,p.y)*step(p.y,1.55)*step(p.x,-.04)*step(-.04-(1.55-p.y)*.55,p.x),sb=step(.28,p.y)*step(p.y,1.2)*step(.06,p.x)*step(p.x,.06+(1.2-p.y)*.75);
 return vec2(clamp(hull+mast+sa+sb,0.,1.),clamp(Fall(.16,0.,length(p-vec2(0,1.78)))*.9+Fall(.12,0.,length(p-vec2(-.85,.3)))*.5,0.,1.));}
float rdg(float d){return 1.1+.9*sin(d*.33)+.55*sin(d*.91+1.)+.25*sin(d*2.3);}
vec3 horizonte(vec2 uv){float az=mod(rumbo+uv.x+720.,360.),y=(uv.y-hz.x)*hz.y;vec3 col=mix(vec3(.045,.085,.15),vec3(.004,.01,.03),clamp(y/22.,0.,1.));
 if(y>0.){col+=Stars(az,y)*vec3(.85,.92,1.)*clamp(y/2.5,0.,1.);float md=length(vec2(WD(az,35.),y-14.));col+=vec3(1.,.96,.82)*Fall(2.1,1.7,md)+vec3(.55,.62,.78)*exp(-md*.45)*.28;}
 else{float dp=max(.35,-y);col=mix(vec3(.03,.075,.12),vec3(.004,.022,.04),clamp(dp/14.,0.,1.));float azs=WD(az,0.),qx=azs/dp*.9,qx2=az/dp*.9,qy=4./dp+fase*.55;float w=mix(sin(qx*1.7+sin(qy*1.3))*sin(qy*2.1+qx*.4),sin(qx2*1.7+sin(qy*1.3))*sin(qy*2.1+qx2*.4),smoothstep(60.,120.,abs(azs)));
  col+=vec3(.05,.11,.17)*clamp(w,0.,1.)*smoothstep(.4,5.,dp)*clamp(1.2-dp/16.,0.,1.);float dm=WD(az,35.),wi=1.+dp*.22;col+=vec3(.95,.92,.78)*exp(-dm*dm/(wi*wi))*clamp(.45+.55*sin(qy*3.1+qx*2.3),0.,1.)*.55*clamp(1.5-dp/12.,0.,1.);}
 float dc=WD(az,205.),ed=Fall(40.,30.,abs(dc)),ri=rdg(dc)*ed;vec3 lc=vec3(.006,.012,.016);col=mix(col,lc,step(y,ri)*step(0.,y+.15)*step(.01,ed));float dl=WD(az,198.),ty=y-rdg(dl)*Fall(40.,30.,abs(dl+7.));col=mix(col,lc*1.4,step(0.,ty)*step(ty,5.5)*step(abs(dl),.42-.18*clamp(ty/5.5,0.,1.)));
 float ph=fract(fase/6.),rs=.5/6.,pu=smoothstep(0.,rs,ph)*Fall(rs*2.6+.12,rs,ph);vec2 lp=vec2(dl,ty-5.9);col+=vec3(1.,.86,.55)*exp(-dot(lp,lp)*1.6)*(.35+.65*pu)+vec3(1.,.9,.65)*exp(-pow(ty-5.9,2.)*9.)*smoothstep(0.,14.,dl)*Fall(34.,18.,dl)*pu*.1;
 float bt=fase*.8;vec2 b;vec3 bk=vec3(.004,.008,.012);
 b=Boat(WD(az,20.),y+.9,.9,.05*sin(bt));col=mix(col,bk,b.x)+vec3(1.,.75,.4)*b.y;b=Boat(WD(az,78.),y+1.8,1.5,.08*sin(bt+1.7));col=mix(col,bk,b.x)+vec3(1.,.75,.4)*b.y;b=Boat(WD(az,140.),y+.6,.7,.04*sin(bt+3.1));col=mix(col,bk,b.x)+vec3(.6,.85,1.)*b.y;b=Boat(WD(az,268.),y+1.3,1.2,.06*sin(bt+4.4));col=mix(col,bk,b.x)+vec3(1.,.75,.4)*b.y;b=Boat(WD(az,318.),y+2.6,2.,.1*sin(bt+5.6));col=mix(col,bk,b.x)+vec3(1.,.8,.45)*b.y;
 return col*smoothstep(0.,.05,uv.y)*Fall(1.,.93,uv.y);}
float DD(vec2 q){float x0=deck.x-deck.z,L=2.*deck.z,t=clamp((q.x-x0)/L,0.,1.),hw=deck.w*pow(max(0.,1.-pow(t,2.2)),.6),dx=max(max(x0-q.x,q.x-(x0+L)),0.),dz=abs(q.y-deck.y)-hw;return length(max(vec2(dx,dz),0.))+min(max(dx,dz),0.);}
vec3 agua(vec2 xz){vec2 p=xz+vec2(fase*.6,0.);float n1=VN(p*1.7+vec2(0.,fase*.05)),n2=VN(p*3.9-vec2(fase*.04,0.)),sw=.5+.5*sin(p.x*2.2+n1*4.+fase*.35);vec3 c=mix(vec3(.006,.03,.05),vec3(.02,.095,.13),clamp(n1*.7+sw*.3,0.,1.));c+=vec3(.05,.14,.17)*pow(clamp(1.-abs(sin((n1+n2)*9.+fase*.4)),0.,1.),5.);
 float d=DD(xz),ro=(VN(p*4.5+vec2(fase*.1,0.))-.5)*.35,fo=Fall(.55,0.,d+ro),x0=deck.x-deck.z,t=(xz.x-x0)/(2.*deck.z);fo*=.55+.45*smoothstep(.3,1.,t);float bh=clamp(1.-(x0-xz.x)/1.8,0.,1.)*step(xz.x,x0)*Fall(.9,0.,abs(xz.y-deck.y)+ro);fo=clamp(fo+bh*.55*VN(p*3.),0.,1.);return mix(c,vec3(.7,.86,.9),fo*.85);}
vec3 estrellas(vec2 xz){vec2 dr=normalize(vec2(.55,.83));float ac=dot(xz-vec2(16.4,-2.4),vec2(-dr.y,dr.x)),bn=exp(-ac*ac*.35),hz_=bn*(.35+.65*VN(xz*.7));vec3 c=vec3(.004,.008,.024)+vec3(.03,.034,.075)*hz_;vec2 ce=floor(xz/.15),f=fract(xz/.15)-.5;float h=H2(ce);if(h<mix(.22,.55,bn)){vec2 q=(vec2(H2(ce+5.3),H2(ce+9.1))-.5)*.45;float s=Fall(mix(.1,.22,H2(ce+2.2)),0.,length(f-q));c+=mix(vec3(.75,.85,1.),vec3(1.,.9,.75),H2(ce+4.4))*s*(.8+.2*sin(6.2831853*.35*fase+h*90.))*mix(.4,1.,H2(ce+8.8));}return c;}
vec3 museo(vec2 p,int modo){vec3 c;if(modo==5){float bn=exp(-pow((p.y-.35*p.x-1.2)*.8,2.)),nb=fbm(p*1.8)*bn;c=vec3(.006,.012,.035)+nb*vec3(.055,.07,.13);vec2 q=p*28.,ce=floor(q),f=fract(q);float h=hs(ce),r=mix(.025,.095,hs(ce+8.)),d=length(f-vec2(hs(ce+3.),hs(ce+7.))),aa=clamp(length(fwidth(q)),.008,.12);c+=(1.-smoothstep(r,r+aa,d))*step(.84,h)*mix(vec3(.45,.7,1.),vec3(1.,.8,.5),hs(ce+12.))*1.6;}
 else{float t=fase*.065*3.,n=fbm(p*1.6+vec2(t,-t*.4)),w=sin(p.x*5.+n*7.+t)+sin(p.y*7.+n*5.-t),ca=pow(clamp(1.-abs(w)*1.8,0.,1.),5.),be=pow(clamp(sin(p.x*2.4+p.y*.3+n*.5),0.,1.),12.)*.13;c=mix(vec3(.008,.055,.09),vec3(.025,.24,.31),clamp(p.y/3.,0.,1.))*(.75+n*.5)+vec3(.1,.36,.42)*ca*.38+vec3(.08,.2,.23)*be;c*=mix(1.,.6,suelo);}return c;}
'''
FS = '''#version 430
in vec3 wp; in vec3 wn; in vec2 tuv; in vec3 lg; flat in int sonda; out vec4 o;
uniform vec3 ojo; uniform vec4 col; uniform vec4 pbr; uniform vec3 emi; uniform vec4 esc; uniform int modo; uniform vec4 usa; uniform float fase, rumbo, suelo, brillo; uniform vec2 hz; uniform vec4 deck; uniform vec4 bri; uniform vec4 sal_min[16], sal_max[16], sal_c[16]; uniform int simple; uniform vec4 plano; uniform vec2 tam;
layout(binding=0) uniform sampler2D tb; layout(binding=1) uniform sampler2D te; layout(binding=2) uniform sampler2DArray cubos; layout(binding=3) uniform sampler2D espejo; layout(binding=4) uniform sampler2D tn;
''' + RUIDO + '''
vec3 cubo(vec3 r,float lod,int i){ vec3 a=abs(r); float m; vec2 u; int f; if(a.x>=a.y&&a.x>=a.z){m=a.x;f=r.x>0.?0:1;u=vec2(r.x>0.?-r.z:r.z,-r.y);} else if(a.y>=a.z){m=a.y;f=r.y>0.?2:3;u=vec2(r.x,r.y>0.?r.z:-r.z);} else {m=a.z;f=r.z>0.?4:5;u=vec2(r.z>0.?r.x:-r.x,-r.y);} float b=.5*exp2(lod)/128.; u=clamp(u/m*.5+.5,b,1.-b); return textureLod(cubos,vec3(u,float(i*6+f)),lod).rgb; }
void main(){
 vec3 N=normalize(wn),V=normalize(ojo-wp); if(dot(N,V)<0.&&usa.w>.5)N=-N;
 if(modo==1){o=vec4(horizonte(tuv)*1.5,1);return;} if(modo==2){vec3 c=agua(wp.xz)*1.3; o=vec4(c,1);return;} if(modo==3){o=vec4(estrellas(wp.xz)*1.3,1);return;} if(modo==4||modo==5){o=vec4(museo(tuv,modo)*brillo*1.25,1);return;}
 if(modo==6){vec2 p=tuv*2.-1.;float r=length(p),a=1.;int k=int(bri.z+.5);if(k==0){a=clamp(1.-r,0.,1.);a*=a;}else if(k==1)a=clamp(1.-abs(r-bri.y)/.14,0.,1.)*clamp(1.-bri.y,0.,1.)*step(r,1.);else if(k==3){a=clamp(1.-abs(p.x),0.,1.);a*=a;}else if(k==4){float q=1.-clamp(abs(dot(N,V)),0.,1.);a=.18+.82*pow(q,1.6);a*=.85+.15*sin(fase*1.1+wp.y*9.);} o=vec4(col.rgb*bri.x*a*col.a,0.);return;}
 if(modo==7){vec4 t=texture(tb,tuv);o=vec4(t.rgb*col.rgb,t.a*col.a);o.rgb*=o.a;return;}
 vec4 b=vec4(col.rgb,col.a); if(usa.x>.5){vec4 t=texture(tb,tuv*esc.xy+esc.zw); b*=t;} if(pbr.z>0.&&b.a<pbr.z)discard;
 vec3 e=emi; if(usa.y>.5)e*=texture(te,tuv*esc.xy+esc.zw).rgb;
 float me=pbr.x,su=pbr.y; vec3 L=lg; vec3 c=b.rgb*(1.-me)*L+e;
 if(simple==0){ vec3 F0=mix(vec3(.04),b.rgb,me); float nv=clamp(dot(N,V),0.,1.),ro=1.-su; if(usa.z>.5){vec3 dp1=dFdx(wp),dp2=dFdy(wp);vec2 d1=dFdx(tuv),d2=dFdy(tuv);vec3 q2=cross(dp2,N),q1=cross(N,dp1);vec3 T=q2*d1.x+q1*d2.x,B=q2*d1.y+q1*d2.y;float iv=inversesqrt(max(max(dot(T,T),dot(B,B)),1e-12));vec3 m=texture(tn,tuv*esc.xy+esc.zw).xyz*2.-1.;N=normalize(T*iv*m.x*.7+B*iv*m.y*.7+N*m.z);c*=clamp(.75+.25*N.y+.25*(1.-abs(N.y)),.6,1.15);}
  vec3 F=F0+(max(vec3(su*su*.8),F0)-F0)*pow(1.-nv,5.); vec3 R=reflect(-V,N); int i=clamp(sonda,0,15); vec3 mi=(sal_min[i].xyz-wp)/R,ma=(sal_max[i].xyz-wp)/R,mx=max(mi,ma);float d=max(min(min(mx.x,mx.y),mx.z),.05);vec3 q=wp+R*d-sal_c[i].xyz; vec3 s=cubo(normalize(q),clamp(ro*7.,0.,6.),i);
  if(plano.w>.5&&N.y>.8&&abs(wp.y-plano.x)<.05){ vec2 u=gl_FragCoord.xy/tam; u.y=u.y; float k=smoothstep(.25,.5,su); vec3 es=textureLod(espejo,u+(N.xz)*.02,clamp(ro*5.5,0.,5.)).rgb; s=mix(s,es,k);} 
  float occ=clamp(dot(L,vec3(.333))*3.+.25,0.,1.); c+=s*F*(1./(1.+ro*ro*2.))*occ; }
 if(pbr.w>.5){ float nv=abs(dot(N,V)); vec3 R=reflect(-V,N); int i=clamp(sonda,0,15); vec3 s=vec3(0); if(simple==0){vec3 mx=max((sal_min[i].xyz-wp)/R,(sal_max[i].xyz-wp)/R);float d=max(min(min(mx.x,mx.y),mx.z),.05);vec3 q=normalize(wp+R*d-sal_c[i].xyz);for(int k=0;k<6;k++)s+=cubo(normalize(q+.045*vec3(sin(k*1.05),cos(k*1.05),sin(k*2.1+1.))),2.,i)/6.;} float fr=.04+.6*pow(1.-nv,5.); float al=clamp(b.a*.55,0.03,.5); o=vec4(b.rgb*L*al+s*fr,al+fr*.5); return; }
 o=vec4(c,1.); }'''
VQ = '#version 430\nin vec2 p; out vec2 u; void main(){u=p*.5+.5;gl_Position=vec4(p,0,1);}'
BAJA = '#version 430\nin vec2 u; out vec4 o; uniform sampler2D t; uniform vec2 px; uniform float um; void main(){vec3 c=texture(t,u+px*vec2(-1,-1)).rgb+texture(t,u+px*vec2(1,-1)).rgb+texture(t,u+px*vec2(-1,1)).rgb+texture(t,u+px).rgb;c*=.25;if(um>0.){float l=max(c.r,max(c.g,c.b));c*=max(l-um,0.)/max(l,1e-4);c=min(c,vec3(8.));}o=vec4(c,1);}'
FIN = '''#version 430
in vec2 u; out vec4 o; uniform sampler2D t, b1; uniform float ex, bl, semilla; 
vec3 aces(vec3 v){v=mat3(.59719,.07600,.02840,.35458,.90834,.13383,.04823,.01566,.83777)*v;vec3 a=v*(v+.0245786)-.000090537,b=v*(.983729*v+.4329510)+.238081;return clamp(mat3(1.60475,-.10208,-.00327,-.53108,1.10813,-.07276,-.07367,-.00605,1.07602)*(a/b),0.,1.);}
float h(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233))+semilla)*43758.5453);}
void main(){vec3 c=texture(t,u).rgb+texture(b1,u).rgb*bl;c*=ex;vec2 q=u-.5;c*=1.-dot(q,q)*.42;c=aces(c*1.35);c=mix(vec3(dot(c,vec3(.3,.59,.11))),c,1.08);c=mix(c*12.92,1.055*pow(max(c,vec3(1e-5)),vec3(1./2.4))-.055,step(.0031308,c));o=vec4(c+(h(gl_FragCoord.xy)-.5)*.012,1);}'''
def mira(p, q, fov, asp, n=.06, f=70.):
    f_ = np.array(q, float) - p; f_ /= np.linalg.norm(f_); r = np.cross([0, 1, 0], f_); r /= np.linalg.norm(r); u = np.cross(f_, r); V = np.eye(4); V[0, :3], V[1, :3], V[2, :3] = r, u, -f_; V[:3, 3] = -V[:3, :3] @ p
    return persp(fov, asp, n, f) @ V
def persp(fov, asp, n, f): h = 1 / np.tan(np.radians(fov) / 2); return np.array([[h / asp, 0, 0, 0], [0, h, 0, 0], [0, 0, (f + n) / (n - f), 2 * f * n / (n - f)], [0, 0, -1, 0]])
class Motor:
    def __init__(s, datos, salas, ancho=1920, alto=1080, recorte=None, muestras=4, espejo=None, rumbo=0):
        """salas: [(x0,x1,t0,t1,y0,y1,(x,t,y) sonda)]; recorte: (x0,x1) que se carga"""
        s.c = c = moderngl.create_context(standalone=True, backend='egl', require=430); s.W, s.H = ancho, alto; s.salas = salas; s.espejo = espejo; s.rumbo = rumbo; s.fecha = os.path.getmtime(datos)
        d = np.load(datos); j = json.load(open(datos[:-4] + '.json')); s.mats = j['mats']; P, T, M, I = d['P'], d['T'], d['M'], d['I']; gi = d['gi'].astype(np.float32)
        c3 = P[T[:, 0], :3]
        if recorte: k = (c3[:, 0] > recorte[0]) & (c3[:, 0] < recorte[1]); T, M, I = T[k], M[k], I[k]; c3 = c3[k]
        us = np.zeros(len(P), bool); us[T.reshape(-1)] = True; mp = np.cumsum(us) - 1; P, gi = P[us], gi[us]; T = mp[T]
        s.S = np.array([(a[0], a[4], -a[3], a[1], a[5], -a[2]) for a in salas], float); Q = P[:, :3] + P[:, 3:6] * .05; son = np.full(len(P), 0); dm = np.full(len(P), 1e9)
        for i, b in enumerate(s.S): dd = np.maximum(np.maximum(b[:3] - Q, Q - b[3:]), 0).sum(1); q = dd < dm - 1e-6; son[q] = i; dm[q] = dd[q]
        s.gimed = lambda x, y, z: gi[np.argsort(((P[::7, :3] - [x, y, z]) ** 2).sum(1))[:60] * 7].mean(0)
        VB = np.zeros(len(P), [('p', '<f4', 3), ('n', 'i1', 4), ('uv', '<f4', 2), ('gi', '<f2', 4)]); VB['p'] = P[:, :3]; VB['n'][:, :3] = np.clip(P[:, 3:6] * 127, -127, 127); VB['uv'] = P[:, 6:8]; VB['gi'][:, :3] = gi; VB['gi'][:, 3] = son
        cel = np.floor(c3[:, 0] / 5).astype(int) + 10; o = np.lexsort((I, cel, M)); T, M, I, cel = T[o], M[o], I[o], cel[o]; cam = np.nonzero(np.concatenate([[True], (M[1:] != M[:-1]) | (I[1:] != I[:-1]) | (cel[1:] != cel[:-1])]))[0]; fin = np.append(cam[1:], len(T))
        X = P[T.reshape(-1), :3]; s.lo = np.minimum.reduceat(X, cam * 3); s.hi = np.maximum.reduceat(X, cam * 3); s.ini, s.num, s.rm = cam * 3, (fin - cam) * 3, M[cam]
        s.prog = c.program(vertex_shader=VS, fragment_shader=FS.replace('#version 430', '#version 430')); s.vb = c.buffer(VB.tobytes()); s.ib = c.buffer(T.astype('<u4').tobytes()); s.vao = c.vertex_array(s.prog, [(s.vb, '3f 4f1 2f 4f2', 'p', 'n', 'uv', 'gi')], s.ib)
        print('render:', len(P), 'vertices', len(T), 'triangulos', len(cam), 'tramos', flush=True); s.tex = {}; s.din = []; s.previa = False; s.fondo = (.0, .0, .0, 1) if min(a[4] for a in salas) < -1 else (.75, .88, 1.05, 1); s.fase = 0.
        s.blanco = c.texture((1, 1), 4, b'\xff' * 4)
        for m in s.mats:
            if m['nombre'] == 'Maqueta_Blanca': m['col'] = [.36, .33, .26, 1]      # sin esto se quema bajo su foco
            m['t'] = s.textura(m['tex'], True); m['e'] = s.textura(m['tex_e'], True); m['n'] = s.textura(m['nor'], False) if m['nombre'].startswith(('Acab_Piso', 'Mod_Tabl', 'Mod_Alf', 'Mod_Roble', 'Mod_Tela', 'Barco', 'Mod_Fieltro')) else None
        s.quad = c.buffer(np.array([-1, -1, 3, -1, -1, 3], '<f4').tobytes()); f = '#version 430\n'
        s.pb, s.pf = c.program(vertex_shader=VQ, fragment_shader=BAJA), c.program(vertex_shader=VQ, fragment_shader=FIN); s.vq = {p: c.vertex_array(p, [(s.quad, '2f', 'p')]) for p in (s.pb, s.pf)}
        F = 'f2'; W, H = ancho, alto; s.ms = c.framebuffer([c.renderbuffer((W, H), 4, samples=muestras, dtype=F)], c.depth_renderbuffer((W, H), samples=muestras)); s.t0 = c.texture((W, H), 4, dtype=F); s.f0 = c.framebuffer([s.t0]); s.ts = c.texture((W, H), 4); s.fs = c.framebuffer([s.ts])
        s.piram = []; w, h = W // 2, H // 2
        for _ in range(6): t = c.texture((w, h), 4, dtype=F); t.repeat_x = t.repeat_y = False; s.piram.append((t, c.framebuffer([t]))); w, h = max(1, w // 2), max(1, h // 2)
        s.te = c.texture((W // 2, H // 2), 4, dtype=F); s.te.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); s.te.repeat_x = s.te.repeat_y = False; s.te.build_mipmaps(); s.fe = c.framebuffer([s.te], c.depth_renderbuffer((W // 2, H // 2)))
        s.cub = c.texture_array((128, 128, 96), 4, dtype=F); s.cub.build_mipmaps(); s.cub.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); s.cub.repeat_x = s.cub.repeat_y = False
        s.uni(sal_min=s._v4(s.S[:, :3]), sal_max=s._v4(s.S[:, 3:]), sal_c=s._v4(np.array([(a[6][0], a[6][2], -a[6][1]) for a in salas], float)))
        c.front_face = 'cw'; s.textos()
    def _v4(s, a): r = np.zeros((16, 4), '<f4'); r[:len(a), :3] = a; r[len(a):, :3] = a[0]; return r
    def uni(s, **k):
        for n, v in k.items():
            if n not in s.prog: continue
            u = s.prog[n]
            if isinstance(v, np.ndarray): u.write((v.T if v.shape == (4, 4) else v).astype('<f4').tobytes())
            else: u.value = v
    def textura(s, p, srgb, maxi=1024):
        if not p: return None
        if p in s.tex: return s.tex[p]
        im = Image.open(p).convert('RGBA'); 
        if max(im.size) > maxi: im = im.resize([max(1, round(q * maxi / max(im.size))) for q in im.size], Image.LANCZOS)
        im = im.transpose(Image.FLIP_TOP_BOTTOM); t = s.c.texture(im.size, 4, im.tobytes(), internal_format=0x8C43 if srgb else None); t.build_mipmaps(); t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.anisotropy = 4.; s.tex[p] = t; return t
    # ---- textos y objetos vivos
    def malla(s, m, giv=(0, 0, 0), uv=None):
        V, N, U, T = m['v'], m['n'], m['uv'] if uv is None else uv, m['tri']; n = len(V); D = np.zeros(n, [('p', '<f4', 3), ('n', 'i1', 4), ('uv', '<f4', 2), ('gi', '<f2', 4)]); D['p'] = V; D['n'][:, :3] = np.asarray(N) * 127; D['uv'] = U; D['gi'][:, :3] = giv
        return s.c.vertex_array(s.prog, [(s.c.buffer(D.tobytes()), '3f 4f1 2f 4f2', 'p', 'n', 'uv', 'gi')], s.c.buffer(np.asarray(T, '<u4').reshape(-1).tobytes()))
    def vivo(s, malla, mat, M, orden=0): s.din.append((malla, mat, M, orden)); return len(s.din) - 1
    def imagen(s, im):
        im = im.transpose(Image.FLIP_TOP_BOTTOM); t = s.c.texture(im.size, 4, im.convert('RGBA').tobytes(), internal_format=0x8C43); t.build_mipmaps(); t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.repeat_x = t.repeat_y = False; return t
    QUAD = dict(v=np.array([(-.5, -.5, 0), (.5, -.5, 0), (-.5, .5, 0), (.5, .5, 0)]), n=np.tile([0., 0, -1], (4, 1)), uv=np.array([(0, 0), (1, 0), (0, 1), (1, 1)], float), tri=np.array([[0, 3, 1], [3, 0, 2]]))
    def cartel(s, tx, alto, color, M, fuente='/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf', fuerza=1.6, ajuste=None):
        f = ImageFont.truetype(fuente, 96); l = tx.split('\n'); w = int(max(f.getlength(a) for a in l)) + 16; h = 118 * len(l); im = Image.new('RGBA', (w, h), (255, 255, 255, 0)); dr = ImageDraw.Draw(im); [dr.text((w / 2, 59 + 118 * i), a, font=f, fill=(255, 255, 255, 255), anchor='mm') for i, a in enumerate(l)]
        a = np.asarray(im).copy(); a[..., :3] = 255; k = alto / 96; an = w * k
        if ajuste and an > ajuste: k *= ajuste / an
        S = M @ np.diag([w * k, h * k, 1, 1]); s.vivo(s.malla(s.QUAD), dict(modo=7, t=s.imagen(Image.fromarray(a)), col=[*(np.array(color) * fuerza), 1], transp=1, doble=0), S)
    def textos(s):
        r = E.read(E.ROOT + '/Assets/_Project/Scenes/Centro_Planos.unity'); s.esc = r; bl = r['bl']; u = lambda x: re.sub(r'\\x([0-9A-F]{2})', lambda m: chr(int(m.group(1), 16)), x.strip().strip('"')).replace('\\n', '\n'); y0, y1 = min(a[4] for a in s.salas) - .3, max(a[5] for a in s.salas) + .3
        PM = {b['id']: b for b in bl.values() if b['cls'] == 114 and '\n  accentBar:' in b['body'] and '\n  content:' in b['body']}; de = {}; SL = dict(hologramas=('Galería holográfica', 'Toca un pedestal y aparece la historia', (.74, .85, 1)), videojuegos=('Inteligencia artificial', 'Entiende cómo funciona y úsala con criterio', (.74, .85, 1)), mapa=('Emprendimiento', 'Convierte tu idea en proyecto', (.76, .94, .82)), ra_rv=('Realidad aumentada y virtual', 'Explora mundos nuevos con tablets y visores', (.74, .85, 1)), taller=('Taller de creación', 'Impresión 3D, electrónica y prototipos', (1, .89, .71)), conversatorio=('Centro de Innovación', 'Espacio municipal y gratuito de tecnología', (.68, .93, .94)))
        for b in PM.values():
            c = E.field(b['body'], 'content').strip(); al = float(E.field(b['body'], 'height')); an = float(E.field(b['body'], 'width'))
            if c in SL: de[E.fid(E.field(b['body'], 'title'))] = (SL[c][0], al * .125, (1, 1, 1), an * .86); de[E.fid(E.field(b['body'], 'line'))] = (SL[c][1], al * .066, SL[c][2], an * .86)
        for i, b in bl.items():
            if b['cls'] != 102: continue
            t = r['goT'][E.fid(E.field(b['body'], 'm_GameObject'))]; M = r['W'](t)
            if not y0 < M[1, 3] < y1: continue
            if i in de: tx, h, c, aj = de[i]
            else: tx = u(E.field(b['body'], 'm_Text')); h = float(E.field(b['body'], 'm_CharacterSize')) * 6.4; v = int(re.search(r'rgba: (\d+)', b['body']).group(1)); c = [(q / 255) ** 2.2 for q in (v & 255, v >> 8 & 255, v >> 16 & 255)]; aj = None
            if tx.strip(): s.cartel(tx, h, c, M, ajuste=aj)
    # ---- dibujo
    def visibles(s, camaras, y=None, tam=(960, 540)):
        """Que tramos se ven desde una lista de camaras (ojo, obj, fov): lo tapado por muros no se dibuja."""
        c = s.c
        if not hasattr(s, 'pid'):
            s.pid = c.program(vertex_shader='#version 430\nin vec3 p; uniform mat4 VP; uniform float cy; out float gl_ClipDistance[1]; void main(){gl_Position=VP*vec4(p,1.);gl_ClipDistance[0]=p.y-cy;}', fragment_shader='#version 430\nuniform float id; out float o; void main(){o=id;}')
            s.vid = c.vertex_array(s.pid, [(s.vb, '3f 4x1 2x4 4x2', 'p')], s.ib); s.fid = c.framebuffer([c.texture(tam, 1, dtype='f4')], c.depth_renderbuffer(tam))
        op = np.array([not (m['transp'] or m['corte']) for m in s.mats])[s.rm]; sal = []
        for esp in ([0, 1] if y is not None else [0]):
            vis = np.zeros(len(s.rm), bool)
            for ojo, obj, fov in camaras:
                p, q = np.array([ojo[0], ojo[2], -ojo[1]], float), np.array([obj[0], obj[2], -obj[1]], float); VP = mira(p, q, fov * 1.06, s.W / s.H)
                if esp: R = np.diag([1., -1, 1, 1]); R[1, 3] = 2 * y; VP = VP @ R; p = p * [1, -1, 1] + [0, 2 * y, 0]
                s.fid.use(); s.fid.clear(-1, 0, 0, 1); c.front_face = 'ccw' if esp else 'cw'; c.enable(moderngl.DEPTH_TEST); c.disable(moderngl.BLEND); c.disable(moderngl.CULL_FACE); c.enable_direct(0x3000); s.pid['VP'].write(VP.T.astype('<f4').tobytes()); s.pid['cy'].value = y - .03 if esp else -99.
                v = s._pir(VP); 
                for i in np.nonzero(v & op)[0]: s.pid['id'].value = float(i); s.vid.render(first=int(s.ini[i]), vertices=int(s.num[i]))
                d = c.query(samples=True); s.fid.depth_mask = False; c.fbo.color_mask = False, False, False, False
                for i in np.nonzero(v & ~op)[0]:
                    s.pid['id'].value = float(i)
                    with d: s.vid.render(first=int(s.ini[i]), vertices=int(s.num[i]))
                    if d.samples: vis[i] = True
                s.fid.depth_mask = True; c.fbo.color_mask = True, True, True, True
                k = np.unique(np.frombuffer(s.fid.read(components=1, dtype='f4'), '<f4').astype(int)); vis[k[k >= 0]] = True
            sal.append(vis)
        c.front_face = 'cw'; return sal
    def _pir(s, VP):
        pl = np.array([VP[3] + VP[0], VP[3] - VP[0], VP[3] + VP[1], VP[3] - VP[1], VP[3] + VP[2]]); cen, ex = (s.lo + s.hi) / 2, (s.hi - s.lo) / 2; return np.all(cen @ pl[:, :3].T + pl[:, 3] + ex @ np.abs(pl[:, :3]).T > 0, 1)
    def _pasada(s, VP, ojo, simple, corte=(0, 0, 0, 1), solo=None):
        s.uni(VP=VP, M=np.eye(4), ojo=tuple(ojo), simple=simple, corte_y=corte, fase=s.fase, rumbo=s.rumbo, deck=(18.8, -2.43, 1.9, 1.3), hz=((-1.98 + 3.52) / (3.55 - .37 - .03), 48.))
        pl = np.array([VP[3] + VP[0], VP[3] - VP[0], VP[3] + VP[1], VP[3] - VP[1], VP[3] + VP[2]]); cen, ex = (s.lo + s.hi) / 2, (s.hi - s.lo) / 2; v = np.all(cen @ pl[:, :3].T + pl[:, 3] + ex @ np.abs(pl[:, :3]).T > 0, 1)
        dist = np.linalg.norm(np.maximum(np.abs(cen - ojo) - ex, 0), axis=1); v &= (np.linalg.norm(ex, axis=1) / np.maximum(dist, .1) > (.004 if not simple else .025)) 
        if solo is not None: v &= solo
        c = s.c; c.enable(moderngl.DEPTH_TEST); c.enable_direct(0x3000); c.depth_func = '<='; c.disable(moderngl.BLEND); idx = np.nonzero(v)[0]; tr = []
        if not simple and s.previa:      # solo profundidad primero: el shader caro corre una vez por pixel
            if not hasattr(s, 'pz'): s.pz = c.program(vertex_shader='#version 430\nin vec3 p; uniform mat4 VP; uniform vec4 cy; void main(){gl_Position=VP*vec4(p,1.);}'.replace('uniform vec4 cy; ', ''), fragment_shader='#version 430\nvoid main(){}'); s.vz = c.vertex_array(s.pz, [(s.vb, '3f 4x1 2x4 4x2', 'p')], s.ib)
            s.pz['VP'].write(VP.T.astype('<f4').tobytes()); c.disable_direct(0x3000); c.fbo.color_mask = False, False, False, False; op = np.array([not (m['transp'] or m['corte']) for m in s.mats])[s.rm]; cu = np.array([bool(m.get('doble') or m['modo'] in (1, 2, 3, 4, 5, 6)) for m in s.mats])[s.rm]
            for dob in (False, True):
                (c.disable if dob else c.enable)(moderngl.CULL_FACE); l = np.nonzero(v & op & (cu == dob))[0]; l = l[np.argsort(s.ini[l])]
                if len(l): s._tramos(l, s.vz)
            c.fbo.color_mask = True, True, True, True; c.enable_direct(0x3000)
        gm = {}
        for i in idx: gm.setdefault(int(s.rm[i]), []).append(i)
        for k in sorted(gm, key=lambda k: dist[gm[k]].min()):
            if s.mats[k]['transp']: tr.append(k); continue
            s._mat(s.mats[k]); s._tramos(gm[k])
        for v_, m, M, _ in s.din:
            if not m.get('transp'): s.uni(M=M() if callable(M) else M); s._mat(m); v_.render()
        c.enable(moderngl.BLEND); c.blend_func = moderngl.ONE, moderngl.ONE_MINUS_SRC_ALPHA; s.uni(M=np.eye(4)); c.depth_mask = False if hasattr(c, 'depth_mask') else None; s.c.fbo.depth_mask = False
        for k in tr: s._mat(s.mats[k]); s._tramos(gm[k])
        for v_, m, M, _ in s.din:
            if m.get('transp'): s.uni(M=M() if callable(M) else M); s._mat(m); v_.render()
        s.c.fbo.depth_mask = True; c.disable(moderngl.BLEND)
    def _tramos(s, l, vao=None):
        a, n = s.ini[l], s.num[l]; k = 0
        while k < len(l):
            q = k; 
            while q + 1 < len(l) and a[q] + n[q] == a[q + 1]: q += 1
            (vao or s.vao).render(first=int(a[k]), vertices=int(a[q] + n[q] - a[k])); k = q + 1
    def _mat(s, m):
        co = m['col'](s.fase) if callable(m['col']) else m['col']; t = m.get('t'); e = m.get('e'); nn = m.get('n'); s.uni(col=tuple(co), modo=m['modo'], pbr=(m.get('metal', 0.), m.get('suave', .3), m.get('corte', 0.), 1. if m.get('transp') and m['modo'] == 0 else 0.), emi=tuple(m.get('emi', (0, 0, 0))[:3]), esc=tuple(m.get('esc', (1, 1, 0, 0))), usa=(1. if t else 0., 1. if e else 0., 1. if nn else 0., 1. if m.get('doble') or m.get('transp') else 0.), suelo=float(m.get('suelo', 0)), brillo=float(m.get('brillo', 1)), bri=tuple(m['bri'](s.fase) if callable(m.get('bri')) else m.get('bri', (1.6, 0, 4, 0))))
        (t or s.blanco).use(0); (e or s.blanco).use(1)
        if nn: nn.use(4)
        (s.c.disable if (m.get('doble') or m['modo'] in (1, 2, 3, 4, 5, 6)) else s.c.enable)(moderngl.CULL_FACE)
    def sondas(s, cache=None):
        import time; a = time.time()
        if cache and os.path.exists(cache) and os.path.getmtime(cache) > s.fecha: s.cub.write(np.load(cache).tobytes()); s.cub.build_mipmaps(); s.cub.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); return
        f = s.c.framebuffer([s.c.texture((128, 128), 4, dtype='f2')], s.c.depth_renderbuffer((128, 128))); AR = np.zeros((96, 128, 128, 4), '<f2')
        EJ = [((1, 0, 0), (0, 0, -1), (0, -1, 0)), ((-1, 0, 0), (0, 0, 1), (0, -1, 0)), ((0, 1, 0), (1, 0, 0), (0, 0, 1)), ((0, -1, 0), (1, 0, 0), (0, 0, -1)), ((0, 0, 1), (1, 0, 0), (0, -1, 0)), ((0, 0, -1), (-1, 0, 0), (0, -1, 0))]
        s.uni(plano=(0, 0, 0, 0), tam=(1, 1))
        for i, sa in enumerate(s.salas):
            x, t, y = sa[6]; p = np.array([x, y, -t], float)
            for k, (d, u, v) in enumerate(EJ):
                V = np.eye(4); V[0, :3], V[1, :3], V[2, :3] = u, v, -np.array(d); V[:3, 3] = -V[:3, :3] @ p; f.use(); f.clear(0, 0, 0, 1); s.c.front_face = 'cw' if np.linalg.det(V[:3, :3]) < 0 else 'ccw'; s._pasada(persp(90, 1, .05, 70) @ V, p, 1); AR[i * 6 + k] = np.frombuffer(f.read(components=4, dtype='f2'), '<f2').reshape(128, 128, 4)
        AR = np.nan_to_num(np.clip(AR, 0, 30)); s.c.front_face = 'cw'; s.cub.write(AR.tobytes())
        if cache: np.save(cache, AR)
        s.cub.build_mipmaps(); s.cub.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); s.cub.use(2); print('sondas %.1f s' % (time.time() - a), flush=True)
    def cuadro(s, ojo, obj, fov=62, ex=1., bl=.12, plano=None, fase=0., solo=None):
        """ojo y obj en (x, t, y de mundo)"""
        c = s.c; s.fase = fase; p = np.array([ojo[0], ojo[2], -ojo[1]], float); q = np.array([obj[0], obj[2], -obj[1]], float); VP = mira(p, q, fov, s.W / s.H); s.cub.use(2); s.te.use(3)
        if plano is not None:
            y = plano; R = np.diag([1., -1, 1, 1]); R[1, 3] = 2 * y; s.fe.use(); s.fe.clear(*s.fondo); c.front_face = 'ccw'; s.uni(plano=(0, 0, 0, 0)); s._pasada(VP @ R, p * [1, -1, 1] + [0, 2 * y, 0], 1, (0, 1, 0, -y - .02), solo[1] if solo else None); c.front_face = 'cw'; s.te.build_mipmaps(); s.te.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR)
        s.ms.use(); s.ms.clear(*s.fondo); s.uni(plano=(plano or 0., 0, 0, 1. if plano is not None else 0.), tam=(s.W, s.H)); s._pasada(VP, p, 0, solo=solo[0] if solo else None); c.copy_framebuffer(s.f0, s.ms)
        c.disable(moderngl.DEPTH_TEST); c.disable(moderngl.CULL_FACE); c.disable_direct(0x3000); f = s.t0
        for k, (t, fb) in enumerate(s.piram): fb.use(); f.use(0); s.pb['um'].value = 1.0 if k == 0 else 0.; s.pb['px'].value = (.5 / f.size[0] * 2, .5 / f.size[1] * 2); s.vq[s.pb].render(); f = t
        c.enable(moderngl.BLEND); c.blend_func = moderngl.ONE, moderngl.ONE
        for k in range(len(s.piram) - 1, 0, -1): s.piram[k - 1][1].use(); s.piram[k][0].use(0); s.pb['um'].value = 0.; s.pb['px'].value = (.7 / s.piram[k][0].size[0], .7 / s.piram[k][0].size[1]); s.vq[s.pb].render()
        c.disable(moderngl.BLEND); s.fs.use(); s.t0.use(0); s.piram[0][0].use(1); s.pf['t'].value = 0; s.pf['b1'].value = 1; s.pf['ex'].value = ex; s.pf['bl'].value = bl; s.pf['semilla'].value = (fase * 7.13) % 50; s.vq[s.pf].render()
        return np.frombuffer(s.fs.read(components=3), 'u1').reshape(s.H, s.W, 3)[::-1]
