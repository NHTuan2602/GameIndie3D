Shader "TamGiacVang/BaoThu"
{
    Properties
    {
        _MainTex("Image",2D)="white"{}
        _Tint("Color",Color)=(1,1,1,1)
        _Cut("Portrait rectangle",Vector)=(0,0,1,1)
        _Kind("Material",Float)=0
        _Style("Outfit",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
            struct F {float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 body:TEXCOORD1;float3 head:TEXCOORD2;float2 uv:TEXCOORD3;};
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint,_Cut;
            float _Kind,_Style;
            float4x4 _TgvHead,_TgvBody;
            CBUFFER_END
            F vert(A i)
            {
                F o;
                float3 pos=TransformObjectToWorld(i.p.xyz);
                float offset=(_Kind==3?.012:(_Kind==1 || _Kind==2)?.006:0);
                o.p=TransformWorldToHClip(pos+normalize(GetCameraPositionWS()-pos)*offset);
                o.n=TransformObjectToWorldNormal(i.n);
                o.head=mul(_TgvHead,float4(pos,1)).xyz;
                o.body=mul(_TgvBody,float4(pos,1)).xyz;
                o.uv=i.uv;
                return o;
            }
            float stripe(float x){return step(.73,frac(x));}
            float4 frag(F i):SV_Target
            {
                float3 n=normalize(i.n);
                float k=saturate(dot(n,normalize(float3(-.51,.81,-.73)))*.59+.45);
                float3 color=_Tint.rgb;
                float3 b=i.body;
                float x=abs(b.x),y=b.y,z=b.z;
                float3 pale=float3(.98,.83,.56);
                if(_Kind==3)
                {
                    float2 uv=float2(.5-i.head.x/.73,(i.head.y+.04)/1.015);
                    uv=_Cut.xy+clamp(uv,.016,.984)*_Cut.zw;
                    color=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                    return float4(color*(.72+.41*k),1);
                }
                if(_Kind==1)
                {
                    if(_Style==0)
                    {
                        color+=.034*stripe(x*11);
                        if(z>0 && x<.39*(y-5.0))color=pale;
                        if(z>0 && x<.108 && y>4.55+x && y<6.11)color=float3(.55,.018,.016);
                        if(z>0 && abs(y-5.6)<.063 && abs(b.x+.497)<.175)color=float3(.94,.51,.026);
                    }
                    if(_Style==1)
                    {
                        if(abs(y-5.55)<.082 || abs(y-5.35)<.04)color=pale;
                        if(z>0 && x<.021)color=.57;
                    }
                    if(_Style==2)
                    {
                        float2 a=frac(float2(b.x+y,y-b.x)*2.3)-.5;
                        if(length(a)<.19)color=float3(.91,.52,.04);
                        if(z>0 && x<.4*(y-5.32))color=.02;
                        if(z>0 && abs(x-.62*(y-5.462))<.044)color=float3(1,.64,.024);
                    }
                    if(_Style==3)
                    {
                        if(y>5.32 && y<5.54)color=.79;
                        if(abs(y-5.24)<.03)color=float3(.88,.32,.04);
                    }
                    if(_Style==4)
                    {
                        color+=float3(.27,.054,.072)*stripe(b.x*3.2)*stripe(y*4);
                        if(abs(y-6.04)<.075)color=pale;
                    }
                    if(_Style==5)
                    {
                        if(z>0 && abs(x-.419)<.23 && y<5.59 && y>5.067)color*=.57;
                        if(z>0 && abs(x-.419)<.23 && abs(y-5.62)<.045)color=pale;
                        if(z>0 && x<.039 && stripe(y*3.7)>.5)color=.85;
                    }
                }
                if(_Kind==2 && _Style==2)color*=.61+.66*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                float3 light=lerp(float3(.28,.39,.46),float3(1.16,1.04,.85),k);
                return float4(color*light,1);
            }
            ENDHLSL
        }
    }
}
