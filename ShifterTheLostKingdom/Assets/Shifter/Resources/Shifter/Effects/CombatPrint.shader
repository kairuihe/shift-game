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
                    bool heavy=i.page.z>5.5;
                    half plate=heavy ? i.page.z-5 : i.page.z;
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
                    half3 highlight=pigment.rgb*(gleam>.48 ? 1.38 : .85) + step(.72,gleam)*.20;
                    // Ochre stone and green roots need different highlights on the warm quarry paving.
                    if(plate<1.5)
                        highlight+=half3(.66,.47,.28)*smoothstep(.12,.7,gleam);
                    else if(plate>3.5 && plate<4.5)
                        highlight+=half3(.24,.62,.12)*smoothstep(.08,.56,gleam);
                    pigment=half4(lerp(half3(.018,.014,.027),highlight,coverage/max(.001h,density)),density);
                    if(heavy)
                    {
                        // A handful of tapered press strokes aim the eye back at the painted contact.
                        float2 p=i.page.xy-.5;
                        float radius=length(p);
                        float spoke=(atan2(p.y,p.x)+3.142)*1.75+plate*.21;
                        float pick=frac(sin((floor(spoke)+plate*13.0)*36.17)*412.83);
                        float taper=saturate((radius-.245-pick*.065)/.09);
                        float width=(1-taper*.82)*(.022+.026*pick);
                        float edge=abs(frac(spoke)-.5);
                        float aa=min(.018,max(.003,fwidth(spoke)));
                        half brush=(1-smoothstep(width-aa,width+aa,edge))*smoothstep(.22+pick*.07,.29+pick*.07,radius)
                            *(1-smoothstep(.415+pick*.04,.445+pick*.04,radius));
                        pigment.rgb=lerp(pigment.rgb,half3(.009,.01,.018),brush);
                        pigment.a=max(pigment.a,brush);
                    }
                }
                float2 edge=min(i.page.xy,1-i.page.xy);
                pigment.a*=smoothstep(0,.055,min(edge.x,edge.y));
                return pigment*i.color;
            }
            ENDHLSL
        }
    }
}
