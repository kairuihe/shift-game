Shader "Shifter/Watercolour Canal"
{
    Properties {
        [MainColor] _BaseColor("Water ink",Color)=(.25,.61,.60,1)
        [HideInInspector] _Cull("Cull",Float)=2
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; half fog:TEXCOORD1; };
            Varyings Vertex(Attributes input) {
                Varyings o;
                o.world=TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float Hash(float2 id)
            {
                float3 p=frac(float3(id.xyx)*.1031);
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float Ripple(float2 waveUV)
            {
                float row=floor(waveUV.y);
                waveUV.x+=Hash(float2(row,7))*.78;
                float2 id=floor(waveUV);
                float seed=Hash(id);
                float2 p=frac(waveUV)-float2(.5, .32+.34*seed);
                float span=.13+seed*.16;
                float envelope=saturate(1-abs(p.x)/span);
                float crest=.036*cos(p.x*15+seed*5+_Time.y*.43)+.012*sin(_Time.y*.56+seed*21);
                float aa=max(.002,fwidth(waveUV.y)*.72);
                float ink=1-smoothstep(.023*envelope-aa,.023*envelope+aa,abs(p.y-crest));
                return ink*smoothstep(0,.10,envelope)*smoothstep(.26,.60,seed);
            }
            half4 Fragment(Varyings input):SV_Target {
                float2 p=input.world.xz;
                float ripple=Ripple(p*float2(.30,.53)+float2(_Time.y*.035,0));
                float bend=sin(p.y*.51+p.x*.16+_Time.y*.13)+.38*sin(p.x*.42-p.y*.32);
                float wash=smoothstep(.62,.67,bend);
                half shade=GetMainLight(TransformWorldToShadowCoord(input.world)).shadowAttenuation;
                half3 ink=_BaseColor.rgb*lerp(half3(.86,.93,.98),half3(1.05,1.04,1.01),wash);
                ink=lerp(ink,ink*half3(1.62,1.56,1.39)+half3(.085,.094,.070),ripple*.95);
                half direct=smoothstep(.31,.76,shade);
                ink=lerp(ink*half3(.21,.34,.51)+half3(.005,.011,.020),ink*half3(.85,1.02,1.07),direct);
                return half4(MixFog(ink,input.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
