Shader "Shifter/Painted Figure"
{
    Properties
    {
        [MainTexture] _BaseMap("Painted figure",2D)="white"{}
        [MainColor] _BaseColor("Paper tint",Color)=(1,1,1,1)
        [NoScaleOffset] _SurfaceMap("Relief XY, metal, polish",2D)="gray"{}
        _Relief("Engraved relief",Range(0,.5))=.18
        _FaceFill("Reflected paper light",Range(0,1))=.6
        _PrintMarks("Shadow print",Range(0,1))=.18
        [HideInInspector] _Cull("Cull",Float)=2
        [HideInInspector] _AlphaClip("Clip",Float)=0
        [HideInInspector] _Cutoff("Cutoff",Float)=.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Painted figure"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_SurfaceMap); SAMPLER(sampler_SurfaceMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor;
                float _Relief, _FaceFill, _PrintMarks;
            CBUFFER_END
            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float4 rest : TEXCOORD2;
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float3 rest : TEXCOORD4;
                half fog : TEXCOORD5;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world=TransformObjectToWorld(v.position.xyz);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.tangent=float4(TransformObjectToWorldDir(v.tangent.xyz),v.tangent.w*GetOddNegativeScale());
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
                o.rest=v.rest.xyz;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Varyings i, FRONT_FACE_TYPE front : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 pigment=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                float4 surface=SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,i.uv);
                float2 relief=(surface.rg*2-1)*_Relief;
                float3 geometric=SafeNormalize(i.normal);
                float3 tangent=SafeNormalize(i.tangent.xyz);
                float3 bitangent=cross(geometric,tangent)*i.tangent.w;
                float3 n=SafeNormalize(geometric+tangent*relief.x+bitangent*relief.y);
                float3 view=SafeNormalize(GetWorldSpaceViewDir(i.world));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 key=SafeNormalize(sun.direction+view*.38);
                float facing=dot(n,key);
                float aa=max(.016,fwidth(facing)*.8);
                float mid=smoothstep(-.15-aa,-.15+aa,facing);
                float lit=smoothstep(.45-aa,.45+aa,facing);
                float3 shade=pigment*lerp(float3(.44,.48,.60),float3(.61,.65,.74),_FaceFill);
                float3 halftone=pigment*float3(.85,.88,.96);
                float3 paper=pigment*float3(1.09,1.045,.98);
                float3 color=lerp(lerp(shade,halftone,mid),paper,lit);
                float cast=smoothstep(.25,.82,sun.shadowAttenuation);
                color=lerp(lerp(shade,halftone,.34),color,cast);
                float rim=1-saturate(dot(geometric,view));
                color*=1-.25*smoothstep(.82,.97,rim);
                // The dots sit on the undeformed figure and disappear below pixel size.
                float2 dots=float2(dot(i.rest,float3(.90,.21,.29)),dot(i.rest,float3(-.20,.93,.35)))*39;
                float dist=length(frac(dots)-.5);
                float width=clamp(fwidth(dist),.015,.25);
                float print=(1-smoothstep(.17-width,.17+width,dist))*
                    (1-smoothstep(.38,.75,max(fwidth(dots.x),fwidth(dots.y))));
                color*=1-print*_PrintMarks*(1-lit)*mid;
                // Only metallic patches take a hard specular accent. Cloth and skin retain their painted light.
                float spec=dot(n,SafeNormalize(view+sun.direction));
                float polish=surface.a;
                float glint=smoothstep(.91+.05*polish,.95+.035*polish,spec);
                color+=float3(.15,.14,.12)*glint*surface.b*(.36+.64*polish)*cast;
                // A light paper fill holds saturated cloth within the range of the cover inks.
                float luminance=dot(color,float3(.2126,.7152,.0722));
                color=lerp(color,luminance.xxx,.065)*.965+float3(.006,.005,.004);
                color=IS_FRONT_VFACE(front,color,color*.52);
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
