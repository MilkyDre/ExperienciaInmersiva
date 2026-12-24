Shader "CentroInnovacion/Museo/Proyeccion"
{
    Properties { _Mode("0 estrellas, 1 oceano", Float)=0 _Brightness("Intensidad", Float)=0.8 _Floor("Suelo", Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Mode, _Brightness, _Floor;
            CBUFFER_END
            struct A {float4 p:POSITION; float2 uv:TEXCOORD0;};
            struct V {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
            V vert(A a) { V o; o.p=TransformObjectToHClip(a.p.xyz); o.uv=a.uv; return o; }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float noise(float2 p) {
                float2 i=floor(p), f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float fbm(float2 p) {return noise(p)*.55+noise(p*2.03)*.28+noise(p*4.11)*.12+noise(p*8.1)*.05;}
            half4 frag(V i):SV_Target {
                float2 p=i.uv;float3 c;
                if(_Mode<.5) {
                    float band=exp(-pow((p.y-.35*p.x-1.2)*.8,2));
                    float nebula=fbm(p*1.8)*band;
                    c=float3(.006,.012,.035)+nebula*float3(.055,.07,.13);
                    float2 q=p*28, cell=floor(q), f=frac(q);
                    float h=hash(cell), radius=lerp(.025,.095,hash(cell+8));
                    float d=length(f-float2(hash(cell+3),hash(cell+7)));
                    // Derive coverage from continuous UVs, not the discontinuous cell distance.
                    float aa=clamp(length(fwidth(q)),.008,.12);
                    float star=(1-smoothstep(radius,radius+aa,d))*step(.84,h);
                    c+=star*lerp(float3(.45,.70,1),float3(1,.8,.5),hash(cell+12))*1.6;
                } else {
                    float t=_Time.y*.065;
                    float n=fbm(p*1.6+float2(t,-t*.4));
                    float waves=sin(p.x*5+n*7+t)+sin(p.y*7+n*5-t);
                    float caustic=pow(saturate(1-abs(waves)*1.8),5);
                    float beam=pow(saturate(sin(p.x*2.4+p.y*.3+n*.5)),12)*.13;
                    c=lerp(float3(.008,.055,.09),float3(.025,.24,.31),saturate(p.y/3))*(.75+n*.5);
                    c+=float3(.10,.36,.42)*caustic*.38+float3(.08,.20,.23)*beam;
                    c*=lerp(1,.6,_Floor);
                }
                return half4(c*_Brightness,1);
            }
            ENDHLSL
        }
    }
}
