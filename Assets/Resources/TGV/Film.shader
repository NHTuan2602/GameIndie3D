Shader "TamGiacVang/Film"
{
    Properties { _Light("Light",Vector) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Attributes { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
            struct Varyings { float4 p:SV_POSITION; float3 n:TEXCOORD0; float3 pos:TEXCOORD1; float4 c:COLOR; };
            CBUFFER_START(UnityPerMaterial)
            float4 _Light;
            CBUFFER_END
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos=TransformObjectToWorld(v.p.xyz);
                o.p=TransformWorldToHClip(o.pos);
                o.n=TransformObjectToWorldNormal(v.n);
                o.c=v.c;
                return o;
            }
            float4 frag(Varyings i):SV_Target
            {
                float3 N=normalize(i.n), V=normalize(GetWorldSpaceViewDir(i.pos));
                float3 L=normalize(float3(-0.72,0.85,-0.68));
                float3 R=normalize(float3(0.8,0.46,0.7));
                float key=saturate(dot(N,L)*.72+.38);
                float edge=pow(saturate(1-dot(N,V)),3)*saturate(dot(N,R));
                float3 c=i.c.rgb;
                float3 light=lerp(float3(.32,.49,.59),float3(1.23,1.03,.86),key);
                light+=float3(.04,.33,.42)*saturate(dot(N,R));
                float spec=pow(saturate(dot(N,normalize(L+V))),32);
                float3 lit=c*light*_Light.rgb+edge*float3(.24,.56,.61)+spec*i.c.a*.28;
                if(i.c.a<.01) lit=c*(1.13+.15*_Light.w);
                float grain=frac(sin(dot(floor(i.p.xy),float2(12.9898,78.233)))*43758.5453)-.5;
                lit+=.016*grain;
                #ifndef UNITY_COLORSPACE_GAMMA
                    lit=SRGBToLinear(max(0,lit));
                #endif
                return float4(lit,1);
            }
            ENDHLSL
        }
    }
}
