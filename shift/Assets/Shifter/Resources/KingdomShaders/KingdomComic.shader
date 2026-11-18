Shader "Shifter/Comic Surface"
{
    Properties
    {
        [MainColor] _BaseColor("Print pigment", Color) = (0.6,0.6,0.6,1)
        _Paving("World stone joints", Float) = 0
        _Hatching("Shadow ink", Range(0,1)) = 0.16
        _Rim("Edge light", Range(0,1)) = 0.12
        _Emission("Pigment glow", Range(0,3)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Paving, _Hatching, _Rim, _Emission;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ComicForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma vertex ComicVertex
            #pragma fragment ComicFragment
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _KingdomShadowTint, _KingdomPaperTint;
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half4 color:COLOR; half fog:TEXCOORD2; };
            Varyings ComicVertex(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p=GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS=p.positionCS; o.positionWS=p.positionWS;
                o.normalWS=TransformObjectToWorldNormal(i.normalOS);
                o.color=i.color; o.fog=ComputeFogFactor(p.positionCS.z); return o;
            }
            float CellNoise(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            half4 ComicFragment(Varyings i):SV_Target
            {
                half3 n=normalize(i.normalWS);
                float4 shadowCoord=TransformWorldToShadowCoord(i.positionWS);
                Light sun=GetMainLight(shadowCoord);
                half ndl=saturate(dot(n,sun.direction));
                half band=0.55+0.30*smoothstep(0.18,0.23,ndl)+0.28*smoothstep(0.61,0.66,ndl);
                half shadow=smoothstep(0.22,0.68,sun.shadowAttenuation);
                half brightness=band*lerp(0.65,1.0,shadow);
                half3 pigment=_BaseColor.rgb*i.color.rgb;
                if(_Paving>0.5 && n.y>0.7)
                {
                    // Stable world-space joints: no giant stretched grid and no overlapping decals.
                    float2 p=i.positionWS.xz/float2(2.4,1.65);
                    p.x+=fmod(floor(p.y),2.0)*0.5;
                    float2 cell=floor(p), st=frac(p);
                    float2 edge=min(st,1.0-st);
                    float seam=min(edge.x,edge.y);
                    float aa=max(fwidth(seam),0.001);
                    float joint=1.0-smoothstep(0.009-aa,0.009+aa,seam);
                    float lip=(1.0-smoothstep(0.013,0.025,min(st.x,st.y)))*(1.0-joint);
                    pigment*=lerp(0.90,1.12,CellNoise(cell));
                    pigment=lerp(pigment,pigment*0.31+half3(0.008,0.011,0.017),joint*0.68);
                    pigment+=lip*half3(0.035,0.033,0.025);
                }
                half3 inkShadow=lerp(half3(0.65,0.73,0.88),_KingdomShadowTint.rgb,0.65);
                half3 paper=lerp(half3(1.05,1.03,0.96),_KingdomPaperTint.rgb,0.5);
                half3 rgb=pigment*brightness*lerp(inkShadow,paper,smoothstep(0.38,0.92,brightness));
                // Halftone is anchored to world surfaces and filtered using derivatives.
                float3 an=abs(n); float2 printUV=an.y>max(an.x,an.z)?i.positionWS.xz:(an.x>an.z?i.positionWS.zy:i.positionWS.xy);
                float2 cellUV=printUV*7.5;
                float2 dotUV=frac(cellUV)-0.5;
                float dist=length(dotUV), filterWidth=max(fwidth(dist),0.03);
                float dots=1.0-smoothstep(0.16-filterWidth,0.16+filterWidth,dist);
                float visibility=1.0-smoothstep(0.65,1.1,max(length(ddx(cellUV)),length(ddy(cellUV))));
                rgb*=1.0-dots*_Hatching*(1.0-smoothstep(0.48,0.84,brightness))*visibility;
                half3 view=GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim=smoothstep(0.65,0.86,1.0-saturate(dot(n,view)))*_Rim*smoothstep(0.18,0.6,ndl);
                rgb+=pigment*_Emission+paper*rim*0.16;
                // Keep Halo's real guiding light visible with URP 17 Forward+ as well as Forward.
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData=(InputData)0;
                inputData.positionWS=i.positionWS;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light localLight=GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1));
                    half localBand=smoothstep(0.13,0.24,saturate(dot(n,localLight.direction)));
                    rgb+=pigment*localLight.color*min(localLight.distanceAttenuation,2.0)*(0.1+0.3*localBand);
                LIGHT_LOOP_END
                #endif
                return half4(MixFog(rgb,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 positionOS:POSITION; };
            float4 vert(A i):SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half4 frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
