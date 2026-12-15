Shader "Yasuda/Wall Ceiling Dust"
{
    Properties
    {
        _MainTex ("Dust noise", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float4 uvSizeSeed : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, half4 color : COLOR, float4 uvSizeSeed : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.color = color;
                output.uvSizeSeed = uvSizeSeed;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uvSizeSeed.xy;
                float2 p = uv * 2.0 - 1.0;
                half4 dust = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half density = dust.r;
                half falloff = saturate(1.0 - dot(p, p) - (1.0 - density) * .38);
                half grain = density * falloff * falloff;

                // 塊と薄煙には素材本来の欠けた輪郭を使う。ずらした濃淡で部分的に透かす。
                float seed = input.uvSizeSeed.w;
                float2 offset = frac(float2(seed * 5.7, seed * 13.1)) - .5;
                float2 detailUV = uv.yx * .65 + .175 + offset * .34;
                half detail = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, detailUV).a;
                // 粒ごとに縦横比を変え、濃淡に沿って輪郭を崩す。四角い板の端は必ず透かす。
                float2 shapeUV = p * float2(.52 + seed * .23, .57) + .5;
                shapeUV += (detail - .45) * float2(.19, -.13) + p.yx * offset * .32;
                half shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, shapeUV).a;
                half edge = 1.0 - smoothstep(.68, .99, max(abs(p.x), abs(p.y)));
                half clump = smoothstep(.08, .88, shape) * lerp(.12, 1.0, smoothstep(.08, .72, detail)) * edge;
                half mask = lerp(grain, clump, smoothstep(.085, .14, input.uvSizeSeed.z));
                return half4(input.color.rgb, input.color.a * mask);
            }
            ENDHLSL
        }
    }
}
