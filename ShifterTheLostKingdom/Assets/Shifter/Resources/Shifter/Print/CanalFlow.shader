Shader "Shifter/Watercolour Canal"
{
    Properties {
        _BaseMap("Painted reflections",2D)="white"{}
        _BaseColor("Water tint",Color)=(1,1,1,1)
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float fog:TEXCOORD1; };
            Varyings Vertex(Attributes v) {
                Varyings o;
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap); o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Fragment(Varyings i):SV_Target {
                float t=_Time.y;
                float2 uv=i.uv+float2(.008*t,.002*t);
                uv.x+=.011*sin(uv.y*18+t*.43);
                uv.y+=.004*cos(uv.x*26-t*.56);
                half3 reflection=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
                half3 wave=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv*1.65+float2(-.012*t,.001*t)).rgb;
                half3 pigment=lerp(reflection,wave,.16)*half3(.73,.89,.98);
                pigment=lerp(pigment,half3(.009,.041,.048),.28);
                return half4(MixFog(pigment*_BaseColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
    }
}
