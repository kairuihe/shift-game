Shader "Shifter/Guild mosaic"
{
    Properties { _BaseMap("Guild print",2D)="white"{} _Ink("Ink coverage",Range(0,1))=.65 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-25" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off ZWrite Off Offset -1,-1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half _Ink;
            CBUFFER_END
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float2 uv:TEXCOORD1; half fog:TEXCOORD2; };
            V Vert(A a)
            {
                V o;o.world=TransformObjectToWorld(a.vertex.xyz);
                o.clip=TransformWorldToHClip(o.world);o.uv=a.uv;o.fog=ComputeFogFactor(o.clip.z);return o;
            }
            half4 Frag(V v):SV_Target
            {
                half4 pigment=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.uv);
                half shade=GetMainLight(TransformWorldToShadowCoord(v.world)).shadowAttenuation;
                pigment.rgb*=lerp(half3(.48,.54,.64),half3(1,1,1),shade);
                return half4(MixFog(pigment.rgb,v.fog),pigment.a*_Ink);
            }
            ENDHLSL
        }
    }
}
