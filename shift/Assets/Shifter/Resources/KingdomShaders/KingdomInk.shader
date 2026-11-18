Shader "Shifter/Comic Ink"
{
    Properties { _BaseColor("Ink",Color)=(0.008,0.012,0.023,1) _Width("Line width in pixels",Float)=1.35 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Front ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor; float _Width;
            CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; };
            float4 vert(A i):SV_POSITION
            {
                float4 p=TransformObjectToHClip(i.p.xyz);
                float3 n=TransformWorldToViewDir(TransformObjectToWorldNormal(i.n),true);
                float2 dir=n.xy;
                dir=dir/max(length(dir),0.001);
                p.xy+=dir*(_Width*2.0/_ScreenParams.xy)*p.w;
                return p;
            }
            half4 frag():SV_Target { return _BaseColor; }
            ENDHLSL
        }
    }
}
