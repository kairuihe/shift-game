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
            float eyeDistance(float2 uv)
            {
                float raw=SampleSceneDepth(saturate(uv));
                return unity_OrthoParams.w > .5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw,_ZBufferParams);
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                float2 uv=i.texcoord;
                half3 c=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv).rgb;
                float z=eyeDistance(uv);
                float scale=clamp(_ScaledScreenParams.y/810.,.88,2.8);
                float weight=lerp(2.25,1.12,smoothstep(20.,31.,z));
                float2 px=rcp(_ScaledScreenParams.xy)*scale*weight;
                float x0=eyeDistance(uv-float2(px.x,0)),x1=eyeDistance(uv+float2(px.x,0));
                float y0=eyeDistance(uv-float2(0,px.y)),y1=eyeDistance(uv+float2(0,px.y));
                // Paired slopes cancel on a flat inclined face. Draw the heavier side of
                // the contour into the nearer form, with a thinner line outside it.
                float cx=x0+x1-2*z, cy=y0+y1-2*z;
                float front=max(cx,cy),back=max(-cx,-cy);
                float outer=smoothstep(.19,.40,front);
                float inner=smoothstep(.18,.58,back);
                float crease=smoothstep(.047,.15,max(abs(cx),abs(cy)));
                half3 key=half3(.006,.008,.020);
                float ink=max(max(outer,inner*.88),crease*.65)*_LineStrength;
                c=lerp(c,min(c,key),saturate(ink));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
