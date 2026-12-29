// Luz global por vertice con Embree. Uso: gi entrada.bin salida.bin muestras rebotes
#include <embree4/rtcore.h>
#include <cstdio>
#include <cstdlib>
#include <cmath>
#include <vector>
#include <thread>
#include <atomic>
#include <algorithm>
#include <cstring>
#include <immintrin.h>
typedef float F; struct V3{F x,y,z;}; static V3 operator+(V3 a,V3 b){return{a.x+b.x,a.y+b.y,a.z+b.z};} static V3 operator-(V3 a,V3 b){return{a.x-b.x,a.y-b.y,a.z-b.z};} static V3 operator*(V3 a,F s){return{a.x*s,a.y*s,a.z*s};} static V3 operator*(V3 a,V3 b){return{a.x*b.x,a.y*b.y,a.z*b.z};}
static F dot(V3 a,V3 b){return a.x*b.x+a.y*b.y+a.z*b.z;} static V3 cross(V3 a,V3 b){return{a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x};} static V3 norm(V3 a){F l=std::sqrt(dot(a,a));return l>0?a*(1/l):V3{0,1,0};}
struct Luz{F tipo,x,y,z,ux,uy,uz,vx,vy,vz,nx,ny,nz,r,g,b,alcance,area;};   // tipo 2 punto, 3 rectangulo, 4 disco; ux.. y vx.. semiejes
struct Rng{uint32_t s;F f(){s^=s<<13;s^=s>>17;s^=s<<5;return (s>>8)*(1.f/16777216.f);}};
int main(int c,char**a){
  FILE*f=fopen(a[1],"rb");int nv,nt,nl,nb;F cielo[3];if(!f)return 1;
#define RD(p,n) if(fread(p,1,(n),f)!=(size_t)(n)){puts("lectura");return 1;}
  RD(&nv,4);RD(&nt,4);RD(&nl,4);RD(&nb,4);RD(cielo,12);
  std::vector<V3> P(nv),N(nv),Q(nv);std::vector<int> T(nt*3);std::vector<V3> A(nt),Em(nt);std::vector<Luz> L(nl);
  RD(P.data(),nv*12);RD(N.data(),nv*12);RD(Q.data(),nv*12);RD(T.data(),nt*12);RD(A.data(),nt*12);RD(Em.data(),nt*12);RD(L.data(),nl*sizeof(Luz));fclose(f);   // nb: triangulos que tapan la luz (los primeros)
  int S=atoi(a[3]),B=atoi(a[4]);RTCDevice d=rtcNewDevice(nullptr);RTCScene sc=rtcNewScene(d);RTCGeometry g=rtcNewGeometry(d,RTC_GEOMETRY_TYPE_TRIANGLE);
  float*vb=(float*)rtcSetNewGeometryBuffer(g,RTC_BUFFER_TYPE_VERTEX,0,RTC_FORMAT_FLOAT3,12,nv);memcpy(vb,P.data(),nv*12);unsigned*ib=(unsigned*)rtcSetNewGeometryBuffer(g,RTC_BUFFER_TYPE_INDEX,0,RTC_FORMAT_UINT3,12,nb);memcpy(ib,T.data(),nb*12);
  rtcCommitGeometry(g);rtcAttachGeometry(sc,g);rtcSetSceneBuildQuality(sc,RTC_BUILD_QUALITY_MEDIUM);rtcCommitScene(sc);
  std::vector<V3> D(nv),E(nv),E2(nv);int H=std::thread::hardware_concurrency();
  auto par=[&](auto fn){std::atomic<int> k(0);std::vector<std::thread> th;for(int i=0;i<H;i++)th.emplace_back([&]{_MM_SET_FLUSH_ZERO_MODE(_MM_FLUSH_ZERO_ON);_MM_SET_DENORMALS_ZERO_MODE(_MM_DENORMALS_ZERO_ON);for(int j;(j=k.fetch_add(1024))<nv;)for(int q=j;q<std::min(nv,j+1024);q++)fn(q);});for(auto&t:th)t.join();};
  par([&](int i){V3 o=Q[i],n=N[i],s{0,0,0};Rng r{(uint32_t)(i*2654435761u+12345u)|1u};r.f();
    for(auto&l:L){V3 c0{l.x,l.y,l.z};V3 dd=c0-o;F d2=dot(dd,dd);if((l.tipo==2||l.tipo==0)&&d2>l.alcance*l.alcance)continue;if(l.tipo>=3&&d2>200)continue;V3 col{l.r,l.g,l.b};V3 ln{l.nx,l.ny,l.nz};
      int m=l.tipo==2||l.tipo==0?4:8;F w=0;for(int k=0;k<m;k++){V3 q;F u=((k&1)+r.f())*.5f*2-1,v=((k>>1&1)+r.f())*.5f*2-1;if(l.tipo==1)q=o-ln*60.f+V3{u*.6f,(r.f()*2-1)*.6f,v*.6f};else if(l.tipo==2||l.tipo==0)q=c0+V3{u*.09f,(r.f()*2-1)*.09f,v*.09f};else{if(l.tipo==4){F R=std::sqrt((k+r.f())/m),t=6.2831853f*r.f();u=R*cosf(t);v=R*sinf(t);}q=c0+V3{l.ux,l.uy,l.uz}*u+V3{l.vx,l.vy,l.vz}*v;}
        V3 e=q-o;F q2=dot(e,e),q1=std::sqrt(q2);V3 w1=e*(1/q1);F cs=dot(n,w1);if(cs<=0)continue;F g2;
        if(l.tipo==1)g2=cs;else if(l.tipo==2||l.tipo==0){F x=q2/(l.alcance*l.alcance);F win=std::max(0.f,1-x*x);g2=cs*win*win/std::max(q2,.04f);if(l.tipo==0){F k2=(-dot(ln,w1)-l.ux)/std::max(.001f,l.uy-l.ux);k2=std::min(1.f,std::max(0.f,k2));g2*=k2*k2;}}else{F cl=-dot(ln,w1);if(cl<=0)continue;g2=cs*cl*l.area/(3.14159265f*std::max(q2,.01f));}
        RTCRay ry;ry.org_x=o.x;ry.org_y=o.y;ry.org_z=o.z;ry.dir_x=w1.x;ry.dir_y=w1.y;ry.dir_z=w1.z;ry.tnear=.002f;ry.tfar=q1-.03f;ry.time=0;ry.mask=-1;ry.flags=0;rtcOccluded1(sc,&ry,nullptr);if(ry.tfar>=0)w+=g2;}
      s=s+col*(w/m);}
    D[i]=s;});
  E=D;printf("directa lista\n");fflush(stdout);
  for(int b=0;b<B;b++){int n0=b==B-1?S:std::max(32,S/6);par([&](int i){V3 o=Q[i],n=N[i],t=norm(std::fabs(n.y)<.9f?cross(n,V3{0,1,0}):cross(n,V3{1,0,0})),bt=cross(n,t),s{0,0,0};Rng r{(uint32_t)(i*2654435761u+777u*(b+1))|1u};r.f();F j0=r.f(),j1=r.f();
      for(int k=0;k<n0;k++){F u=std::fmod((k+.5f)/n0+j0/n0,1.f),v=std::fmod(k*.61803398875f+j1,1.f);F R=std::sqrt(u),ph=6.2831853f*v;V3 w=t*(R*cosf(ph))+bt*(R*sinf(ph))+n*std::sqrt(std::max(0.f,1-u));
        RTCRayHit h;h.ray.org_x=o.x;h.ray.org_y=o.y;h.ray.org_z=o.z;h.ray.dir_x=w.x;h.ray.dir_y=w.y;h.ray.dir_z=w.z;h.ray.tnear=.002f;h.ray.tfar=1e9f;h.ray.time=0;h.ray.mask=-1;h.ray.flags=0;h.hit.geomID=RTC_INVALID_GEOMETRY_ID;rtcIntersect1(sc,&h,nullptr);
        if(h.hit.geomID==RTC_INVALID_GEOMETRY_ID){F y=w.y;s=s+V3{cielo[0],cielo[1],cielo[2]}*(y>0?1.f:.35f);continue;}
        int p=h.hit.primID;V3 gn{h.hit.Ng_x,h.hit.Ng_y,h.hit.Ng_z};V3 vn=N[T[p*3]];bool cara=dot(gn,w)*dot(gn,vn)<0;s=s+Em[p]*(cara?1.f:.0f);if(!cara)continue;F U=h.hit.u,VV=h.hit.v;V3 e=E[T[p*3]]*(1-U-VV)+E[T[p*3+1]]*U+E[T[p*3+2]]*VV;s=s+e*A[p];}
      E2[i]=D[i]+s*(1.f/n0);});E.swap(E2);printf("rebote %d\n",b+1);fflush(stdout);}
  f=fopen(a[2],"wb");fwrite(E.data(),12,nv,f);fclose(f);return 0;}
