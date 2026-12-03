Shader "Custom/UI/DamageUIGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        [Header(Emission and Glow)]
        [HDR] _EmissionTint ("Emission Tint", Color) = (1, 1, 1, 1)
        _EmissionIntensity ("Emission Intensity", Range(0, 8)) = 2.2
        _CoreWhiteMix ("Core White Mix", Range(0, 1)) = 0.45
        _GlowIntensity ("Glow Intensity", Range(0, 5)) = 1.6
        _GlowRadius ("Glow Radius", Range(0, 0.15)) = 0.04
        _GlowFalloff ("Glow Falloff", Range(0.5, 4)) = 1.5

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "DamageUIGlow"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half4 _EmissionTint;
                half _EmissionIntensity;
                half _CoreWhiteMix;
                half _GlowIntensity;
                float _GlowRadius;
                half _GlowFalloff;
            CBUFFER_END

            half SampleSpriteAlpha(float2 uv)
            {
                half inBounds = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv)).a;
                return a * inBounds;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color * _Color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half baseAlpha = texColor.a;
                half vertexAlpha = input.color.a;

                //2重リングで周囲のアルファをサンプリングしてソフトなグローを作る
                half glowAccum = 0.0;
                if (_GlowRadius > 0.0001 && _GlowIntensity > 0.0001)
                {
                    float r1 = _GlowRadius * 0.45;
                    float r2 = _GlowRadius;
                    float d1 = r1 * 0.70710678;
                    float d2 = r2 * 0.70710678;

                    half innerRing = 0.0;
                    innerRing += SampleSpriteAlpha(input.uv + float2(r1, 0.0));
                    innerRing += SampleSpriteAlpha(input.uv + float2(-r1, 0.0));
                    innerRing += SampleSpriteAlpha(input.uv + float2(0.0, r1));
                    innerRing += SampleSpriteAlpha(input.uv + float2(0.0, -r1));
                    innerRing += SampleSpriteAlpha(input.uv + float2(d1, d1));
                    innerRing += SampleSpriteAlpha(input.uv + float2(-d1, d1));
                    innerRing += SampleSpriteAlpha(input.uv + float2(d1, -d1));
                    innerRing += SampleSpriteAlpha(input.uv + float2(-d1, -d1));
                    innerRing *= 0.125;

                    half outerRing = 0.0;
                    outerRing += SampleSpriteAlpha(input.uv + float2(r2, 0.0));
                    outerRing += SampleSpriteAlpha(input.uv + float2(-r2, 0.0));
                    outerRing += SampleSpriteAlpha(input.uv + float2(0.0, r2));
                    outerRing += SampleSpriteAlpha(input.uv + float2(0.0, -r2));
                    outerRing += SampleSpriteAlpha(input.uv + float2(d2, d2));
                    outerRing += SampleSpriteAlpha(input.uv + float2(-d2, d2));
                    outerRing += SampleSpriteAlpha(input.uv + float2(d2, -d2));
                    outerRing += SampleSpriteAlpha(input.uv + float2(-d2, -d2));
                    outerRing *= 0.125;

                    glowAccum = innerRing * 0.65 + outerRing * 0.35;
                    glowAccum = pow(saturate(glowAccum), _GlowFalloff);
                }

                //ルーン本体の発光（中心を少し白寄りに飛ばして発光感を強調）
                half3 tintColor = input.color.rgb * _EmissionTint.rgb;
                half3 baseRgb = texColor.rgb * tintColor;
                half3 coreColor = lerp(baseRgb, half3(1.0, 1.0, 1.0), _CoreWhiteMix * baseAlpha) * _EmissionIntensity;

                //外側のソフトグロー（加算的に光らせる）
                half3 glowColor = tintColor * glowAccum * _GlowIntensity;

                //Premultiplied Alpha出力（本体はしっかり描画＋外周は加算グロー）
                half outAlpha = baseAlpha * vertexAlpha;
                half3 outRgb = (coreColor * baseAlpha + glowColor * (1.0 - baseAlpha * 0.5)) * vertexAlpha;

                return half4(outRgb, outAlpha);
            }
            ENDHLSL
        }
    }
}
