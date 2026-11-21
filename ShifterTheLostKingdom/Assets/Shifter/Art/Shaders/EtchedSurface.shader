Shader "Shifter/Etched Surface"
{
    Properties
    {
        [MainColor] _BaseColor("Pigment", Color) = (0.5,0.48,0.42,1)
        _Metallic("Metal", Range(0,1)) = 0.15
        _Smoothness("Polish", Range(0,1)) = 0.3
        [HDR] _EmissionColor("Hot metal / phosphor", Color) = (0,0,0,1)
        _EdgeInk("Edge ink", Range(0,1)) = 0.52
        _PrintMarks("Interior print coverage", Range(0,1)) = 1
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _AlphaClip("Clip", Float) = 0
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [MainTexture] _BaseMap("Painted pigment", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Etched pigment"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _EmissionColor;
                float _Metallic, _Smoothness, _EdgeInk, _PrintMarks;
            CBUFFER_END
            struct In { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float4 rest:TEXCOORD2; };
            struct Varying
            {
                float4 clipPos:SV_POSITION;
                float3 pos:TEXCOORD0;
                float3 normal:TEXCOORD1;
                half fog:TEXCOORD2;
                float4 print:TEXCOORD3;
                float2 pigmentUV:TEXCOORD4;
            };
            Varying Vert(In input)
            {
                Varying o;
                o.pos=TransformObjectToWorld(input.vertex.xyz);
                o.clipPos=TransformWorldToHClip(o.pos);
                o.normal=TransformObjectToWorldNormal(input.normal);
                o.print=input.rest;
                o.pigmentUV=TRANSFORM_TEX(input.uv,_BaseMap);
                o.fog=ComputeFogFactor(o.clipPos.z);
                return o;
            }
            float Stipple(float2 grid,float size)
            {
                float2 cell=frac(grid)-.5;
                float radius=length(cell);
                float aa=clamp(fwidth(radius),.012,.23);
                float dots=1-smoothstep(size-aa,size+aa,radius);
                return dots*(1-smoothstep(.39,.73,max(fwidth(grid.x),fwidth(grid.y))));
            }
            float Hatch(float coordinate)
            {
                float aa=max(.012,fwidth(coordinate));
                float d=abs(frac(coordinate)-.5);
                return (1-smoothstep(.075-aa*.35,.075+aa*.55,d))*(1-smoothstep(.45,.78,aa));
            }
            half4 Frag(Varying i):SV_Target
            {
                float3 n=normalize(i.normal);
                float3 v=SafeNormalize(GetWorldSpaceViewDir(i.pos));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.pos));
                float figure=step(1.5,i.print.w);
                float3 portraitKey=SafeNormalize(sun.direction+v*.48);
                float facing=dot(n,lerp(sun.direction,portraitKey,figure));
                float width=max(.012,fwidth(facing)*.68);
                float middle=smoothstep(-.16-width,-.16+width,facing);
                float key=smoothstep(.48-width,.48+width,facing);
                float3 pigment=_BaseColor.rgb*SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.pigmentUV).rgb;
                float3 blackInk=float3(.006,.011,.027);
                float3 backInk=pigment*float3(.16,.28,.46)+float3(.009,.013,.029);
                float3 halfInk=pigment*float3(.57,.62,.79)+float3(.01,.008,.012);
                float3 sunlight=pigment*float3(1.18,1.075,.88)+float3(.021,.012,.002);
                halfInk+=figure*_Metallic*float3(.048,.052,.077);
                sunlight+=figure*_Metallic*float3(.13,.12,.10);
                float3 color=lerp(backInk,halfInk,middle);
                color=lerp(color,sunlight,key);
                float under=max(1-smoothstep(-.43,-.31,facing),1-smoothstep(-.52,-.31,n.y));
                color=lerp(color,blackInk+pigment*.026,under*.94);
                float cast=smoothstep(.28,.79,sun.shadowAttenuation);
                float floorFace=(1-figure)*smoothstep(.67,.95,n.y);
                float3 castInk=lerp(backInk*.65+blackInk*.35,
                    pigment*float3(.30,.34,.48)+float3(.015,.014,.030),floorFace);
                // A little reflected paper light preserves the viewing-side cheek and metal
                // planes while the undersides remain filled with the darkest ink.
                float bounce=figure*smoothstep(.28,.83,dot(n,v))*(1-under)*.35;
                castInk=lerp(castInk,pigment*float3(.31,.33,.41)+float3(.017,.017,.02),bounce);
                color=lerp(castInk,color,cast);

                // Anchor the figure's pattern in undeformed mesh coordinates. Architectural
                // uprights carry a larger screen of ink; the navigation floor stays open.
                float3 printPos=lerp(i.pos*.28,i.print.xyz,figure);
                float2 plane=float2(dot(printPos,float3(.88,.16,.48)),dot(printPos,float3(-.24,.96,.41)));
                float2 grid=float2(plane.x+plane.y*.31,plane.y-plane.x*.31)*lerp(22.,39.,figure);
                float flow=(plane.x*.70+plane.y+.044*sin(plane.x*8+printPos.z*3.1))*lerp(22.,31.,figure);
                float shadowTone=smoothstep(-.36,-.18,facing)*(1-smoothstep(.34,.49,facing))*lerp(.36,1,cast);
                float plate=smoothstep(.12,.35,abs(n.y));
                float figurePlate=smoothstep(-.04,.07,printPos.y+printPos.x*.42+.06);
                float dots=Stipple(grid,lerp(.20,.145,figure));
                float marks=lerp(Hatch(flow),dots,lerp(plate,figurePlate*(1-saturate(_Metallic)*.72),figure));
                float coverage=lerp((1-floorFace)*.36,.67,figure)*shadowTone*_PrintMarks;
                color=lerp(color,blackInk*.85,marks*coverage);

                float eye=saturate(dot(n,v));
                float brush=(1-smoothstep(.045,.20,eye))*lerp(.62,1,figure);
                float glancing=smoothstep(.35,.61,facing)*smoothstep(.37,.70,n.y*.62-n.x*.66-n.z*.27);
                color=lerp(color,blackInk,brush*(1-glancing)*lerp(.7,1,_EdgeInk));
                float rim=figure*glancing*cast*(1-smoothstep(.055,.15,eye));
                color=lerp(color,pigment*.54+float3(.39,.30,.16),rim*.90);
                float spec=dot(n,SafeNormalize(v+sun.direction));
                float shine=smoothstep(.91+.055*_Smoothness,.94+.05*_Smoothness,spec);
                color+=float3(.29,.23,.14)*shine*_Metallic*cast;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.pos;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clipPos);
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light sourceLight=GetAdditionalLight(lightIndex,i.pos);
                        color+=pigment*sourceLight.color*sourceLight.distanceAttenuation*sourceLight.shadowAttenuation*saturate(dot(n,sourceLight.direction))*.17;
                    LIGHT_LOOP_END
                #endif
                color+=_EmissionColor.rgb*.76;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
