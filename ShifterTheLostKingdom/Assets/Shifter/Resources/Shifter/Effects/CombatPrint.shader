Shader "Shifter/Combat Print"
{
    Properties { _MainTex ("Painted effects", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+16" }
        Pass
        {
            Name "Hand-painted ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            struct Attributes { float4 positionOS: POSITION; float2 uv:TEXCOORD0; float3 page:TEXCOORD1; half4 color:COLOR; };
            struct Varyings { float4 positionCS: SV_POSITION; float2 uv:TEXCOORD0; float3 page:TEXCOORD1; half4 color:COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz); o.uv=v.uv;
                o.page=v.page; o.color=v.color; return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half4 pigment=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                if (i.page.z>.5)
                {
                    // A dark ink keyline and brighter paper highlights hold up over sunlit floors.
                    float2 pen=max(_MainTex_TexelSize.xy*2.4, fwidth(i.uv)*.95);
                    half border=max(
                        max(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+float2(pen.x,0)).a,
                            SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv-float2(pen.x,0)).a),
                        max(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+float2(0,pen.y)).a,
                            SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv-float2(0,pen.y)).a));
                    half coverage=saturate(pigment.a*1.52);
                    half density=max(coverage,saturate(border*1.35));
                    half gleam=max(pigment.r,max(pigment.g,pigment.b));
                    half3 highlight=pigment.rgb*1.32 + smoothstep(.48,.94,gleam)*.22;
                    // Ochre stone and green roots need different highlights on the warm quarry paving.
                    if(i.page.z<1.5)
                        highlight+=half3(.66,.47,.28)*smoothstep(.12,.7,gleam);
                    else if(i.page.z>3.5 && i.page.z<4.5)
                        highlight+=half3(.24,.62,.12)*smoothstep(.08,.56,gleam);
                    pigment=half4(lerp(half3(.018,.014,.027),highlight,coverage/max(.001h,density)),density);
                }
                float2 edge=min(i.page.xy,1-i.page.xy);
                pigment.a*=smoothstep(0,.055,min(edge.x,edge.y));
                return pigment*i.color;
            }
            ENDHLSL
        }
    }
}
