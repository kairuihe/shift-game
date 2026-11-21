Shader "Shifter/Weapon footprint"
{
    Properties { _Tint("Hero ink",Color)=(1,.75,.3,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-15" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float2 edges:TEXCOORD0; };
            struct Output { float4 positionCS:SV_POSITION; float2 edges:TEXCOORD0; };
            Output Vert(Input input) {
                Output o;
                o.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                o.edges=input.edges;
                return o;
            }
            half4 Frag(Output input):SV_Target {
                float d=min(input.edges.x,input.edges.y);
                float px=max(.003,fwidth(d));
                half outside=1-smoothstep(.034-px*.4,.034+px*.4,d);
                half rim=1-smoothstep(.084-px*.5,.084+px*.5,d);
                half3 inner=half3(.012,.018,.035)+_Tint.rgb*.20;
                half3 border=lerp(_Tint.rgb,half3(1,.97,.83),.53);
                half3 color=lerp(lerp(inner,border,rim),half3(.07,.08,.12),outside);
                return half4(color,lerp(.74,.96,rim));
            }
            ENDHLSL
        }
    }
}
