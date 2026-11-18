Shader "Shifter/Etched Surface"
{
    Properties
    {
        [MainColor] _BaseColor("Pigment", Color) = (0.5,0.48,0.42,1)
        _Metallic("Metal", Range(0,1)) = 0.15
        _Smoothness("Polish", Range(0,1)) = 0.3
        [HDR] _EmissionColor("Hot metal / phosphor", Color) = (0,0,0,1)
        _Weather("Patina", Range(0,1)) = 0.5
        _Hatch("Intaglio shadow", Range(0,1)) = 0.62
        _EtchScale("Etch lines per metre", Float) = 18
        _EdgeInk("Edge ink", Range(0,1)) = 0.52
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _AlphaClip("Clip", Float) = 0
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _BaseMap("Map", 2D) = "white" {}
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
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EmissionColor;
                float _Metallic, _Smoothness, _Weather, _Hatch, _EtchScale, _EdgeInk;
            CBUFFER_END
            struct In { float4 vertex:POSITION; float3 normal:NORMAL; };
            struct Varying
            {
                float4 clipPos:SV_POSITION;
                float3 pos:TEXCOORD0;
                float3 inkPos:TEXCOORD1;
                float3 normal:TEXCOORD2;
                half fog:TEXCOORD3;
            };
            Varying Vert(In input)
            {
                Varying o;
                o.pos=TransformObjectToWorld(input.vertex.xyz);
                o.clipPos=TransformWorldToHClip(o.pos);
                o.normal=TransformObjectToWorldNormal(input.normal);
                o.inkPos=input.vertex.xyz*float3(length(UNITY_MATRIX_M._m00_m10_m20),length(UNITY_MATRIX_M._m01_m11_m21),length(UNITY_MATRIX_M._m02_m12_m22));
                o.fog=ComputeFogFactor(o.clipPos.z);
                return o;
            }
            float Hash(float2 x)
            {
                float3 p=frac(float3(x.xyx)*.1031);
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float Noise(float2 uv)
            {
                float2 p=floor(uv), f=frac(uv); f=f*f*(3-2*f);
                return lerp(lerp(Hash(p),Hash(p+float2(1,0)),f.x),lerp(Hash(p+float2(0,1)),Hash(p+1),f.x),f.y);
            }
            float Stroke(float v)
            {
                float aa=clamp(fwidth(v),.025,1);
                float band=abs(frac(v)-.5);
                return (1-smoothstep(.045,.095+aa*.42,band))*(1-smoothstep(.35,.85,aa));
            }
            half4 Frag(Varying i):SV_Target
            {
                float3 n=normalize(i.normal);
                float3 v=SafeNormalize(GetWorldSpaceViewDir(i.pos));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.pos));
                float ndl=dot(n,sun.direction);
                float2 uv=float2(dot(i.inkPos,float3(.83,.41,-.53)),dot(i.inkPos,float3(.22,.92,.68)));
                float broad=Noise(uv*1.65)+.47*Noise(uv*5.9)+.15*Noise(uv*19.1);
                float medium=Noise(uv*30+7.2);
                float patina=(broad-.8)*.36+(medium-.5)*.08;
                float shade=saturate(ndl*.74+.24)*lerp(.38,1,sun.shadowAttenuation);
                float lit=lerp(shade, smoothstep(.22,.44,shade)*.47+smoothstep(.51,.83,shade)*.47,.28);
                float3 pigment=_BaseColor.rgb*(1+_Weather*patina);
                float3 reflected=SampleSH(n);
                float3 color=pigment*(float3(.36,.49,.55)+.25*saturate(reflected)+lit*sun.color*float3(1,.90,.71)*1.14);
                float eye=saturate(dot(n,v));
                float shadow=1-smoothstep(.18,.76,shade);
                float edge=pow(1-eye,3.8);
                float drift=Noise(uv*3.1)*.6;
                float lineA=Stroke((uv.y+uv.x*.57)*_EtchScale+drift);
                float lineB=Stroke((uv.y-uv.x*.73)*_EtchScale*.80+drift);
                float hatch=shadow*(lineA*.64+lineB*.36*smoothstep(.48,.9,shadow));
                color*=1-saturate(hatch*_Hatch+edge*_EdgeInk)*.77;
                float3 halfVec=SafeNormalize(v+sun.direction);
                float spec=pow(saturate(dot(n,halfVec)),lerp(15,85,_Smoothness));
                color+=sun.color*spec*sun.shadowAttenuation*(.028+.41*_Metallic)*(1+.35*medium);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.pos;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clipPos);
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light sourceLight=GetAdditionalLight(lightIndex,i.pos);
                        color+=pigment*sourceLight.color*sourceLight.distanceAttenuation*sourceLight.shadowAttenuation*saturate(dot(n,sourceLight.direction))*.8;
                    LIGHT_LOOP_END
                #endif
                color+=_EmissionColor.rgb;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
