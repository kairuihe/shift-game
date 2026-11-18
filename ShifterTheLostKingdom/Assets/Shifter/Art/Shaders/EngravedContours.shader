Shader "Shifter/Engraved contours"
{
    Properties { _LineStrength("Ink density",Range(0,1))=.64 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            half _LineStrength;
            half lightness(half3 c) { return sqrt(max(0,dot(c,half3(.24,.64,.12)))); }
            float eyeDistance(float2 uv)
            {
                float raw=SampleSceneDepth(saturate(uv));
                return unity_OrthoParams.w > .5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw,_ZBufferParams);
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                float2 uv=i.texcoord;
                float2 pixel=rcp(_ScaledScreenParams.xy)*clamp(_ScaledScreenParams.y/780.,.9,1.7);
                half3 c=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv).rgb;
                half l=lightness(c);
                float z=eyeDistance(uv);
                float dx=max(abs(eyeDistance(uv+float2(pixel.x,0))-z),abs(eyeDistance(uv-float2(pixel.x,0))-z));
                float dy=max(abs(eyeDistance(uv+float2(0,pixel.y))-z),abs(eyeDistance(uv-float2(0,pixel.y))-z));
                half contour=smoothstep(.13,.47,max(dx,dy));
                half lx=lightness(SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv+float2(pixel.x,0)).rgb);
                half ly=lightness(SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv+float2(0,pixel.y)).rgb);
                half seam=smoothstep(.094,.30,max(lx-l,ly-l))*.38;
                // Curved pen strokes and the painted surface plates supply the interior linework.
                half ink=saturate(max(contour,seam)*_LineStrength);
                c=lerp(c,c*half3(.17,.24,.27),ink);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
