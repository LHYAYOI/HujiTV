Shader "YasudaHaruto/TerminalChannelLight"
{
    Properties
    {
        [HDR] _Bottom("Bottom glow", Color) = (1.15, 0.86, 0.53, 1)
        [HDR] _Shelf("Shelf strip", Color) = (0.085, 0.0646, 0.0357, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Cull Front ZWrite Off ZTest Always
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Bottom, _Shelf;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 local : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.local = p;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // 背面までの視線をシーン深度で切り、レールや車体を透かさない。
                float3 eye = TransformWorldToObject(GetCameraPositionWS());
                float backDepth = -TransformWorldToView(TransformObjectToWorld(i.local)).z;
                float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS));
                float t = LinearEyeDepth(raw, _ZBufferParams) / max(backDepth, .0001);
                float3 p = lerp(eye, i.local, min(t, 1));
                clip(.5001 - max(abs(p.x), max(abs(p.y), abs(p.z))));

                // 溝の底は完全に覆い、書架の中段にかけて上向きに薄くなる。
                float h = saturate(p.y + .5);
                float fill = 1 - smoothstep(.02, .57, h);
                half3 glow = _Bottom.rgb * fill * (1.15 - .36 * abs(p.x));

                // 溝からの照り返しを本の下側に薄く残す。横一列の面光源を
                // 深度上で近似し、棚ごとの動的ライトやベイクを不要にする。
                float side = smoothstep(.413, .435, abs(p.x)) * (1 - smoothstep(.492, .5, abs(p.x)));
                float down = smoothstep(.2, .54, h) * (1 - smoothstep(.54, 1, h));
                glow += _Shelf.rgb * side * down * (1 - fill);
                return half4(glow, fill);
            }
            ENDHLSL
        }
    }
}
