Shader "Shifter/Illustrated scenery"
{
    Properties { _BaseMap("Ink painting",2D)="white"{} _BaseColor("Distance tint",Color)=(1,1,1,1) }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass {
            Cull Off
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct Attr { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Var { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float fog:TEXCOORD1; };
            Var Vertex(Attr v) {
                Var o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;
            }
            half4 Fragment(Var i):SV_Target {
                half4 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);clip(paint.a-.42);
                // A single cool wash separates the unlit illustrated skyline from the
                // warm foreground actors. Preserve the architectural ink and large key shapes.
                half intensity=dot(paint.rgb,half3(.24,.62,.14));
                half3 print=lerp(intensity.xxx,paint.rgb,.72);
                print=lerp(print,half3(.12,.19,.23),.16);
                return half4(MixFog(print*_BaseColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
    }
}
