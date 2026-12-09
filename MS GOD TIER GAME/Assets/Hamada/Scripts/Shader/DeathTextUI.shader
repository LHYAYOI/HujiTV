Shader "Custom/UI/DeathTextUI"
{
    Properties
    {
        [Header(Face)]
        [HDR] _FaceColor            ("Face Color", Color) = (1, 1, 1, 1)
        _FaceDilate                 ("Face Dilate", Range(-1, 1)) = 0.04
        _FaceSoftness               ("Face Softness", Range(0, 1)) = 0.0

        [Header(Outline)]
        [Toggle(OUTLINE_ON)] _UseOutline ("Enable Outline", Float) = 1
        _OutlineColor               ("Outline Color", Color) = (0.16, 0.05, 0.02, 0.9)
        _OutlineWidth               ("Outline Thickness", Range(0, 1)) = 0.12
        _OutlineSoftness            ("Outline Softness", Range(0, 1)) = 0.05

        [Header(Drop Shadow)]
        [Toggle(UNDERLAY_ON)] _UseShadow ("Enable Drop Shadow", Float) = 1
        _UnderlayColor              ("Shadow Color", Color) = (0.08, 0.02, 0.01, 0.85)
        _UnderlayOffsetX            ("Shadow Offset X", Range(-1, 1)) = 0.16
        _UnderlayOffsetY            ("Shadow Offset Y", Range(-1, 1)) = -0.20
        _UnderlayDilate             ("Shadow Dilate", Range(-1, 1)) = 0.15
        _UnderlaySoftness           ("Shadow Softness", Range(0, 1)) = 0.25

        [Header(Outer Colored Blur Glow)]
        [Toggle(GLOW_ON)] _UseGlow  ("Enable Colored Glow", Float) = 1
        [Enum(Screen, 0, Additive, 1)] _GlowBlendMode ("Glow Blend Mode", Float) = 0
        [HDR] _GlowColor            ("Glow Color", Color) = (1.0, 0.24, 0.04, 0.95)
        _GlowIntensity              ("Glow Intensity", Range(0, 5)) = 1.4
        _GlowOffset                 ("Glow Offset", Range(-1, 1)) = 0.0
        _GlowOuter                  ("Glow Spread", Range(0.01, 1)) = 0.95
        _GlowInner                  ("Glow Inner", Range(0, 1)) = 0.0
        _GlowPower                  ("Glow Falloff", Range(0.25, 6)) = 1.8
        _GlowBlurRadius             ("Glow Extra Blur (Texels)", Range(0, 2.5)) = 1.0
        _GlowOverShadow             ("Glow Over Shadow", Range(0, 1)) = 0.25

        [Header(TMP Font Atlas)]
        _MainTex                    ("Font Atlas", 2D) = "white" {}
        _TextureWidth               ("Texture Width", Float) = 2048
        _TextureHeight              ("Texture Height", Float) = 2048
        _GradientScale              ("Gradient Scale", Float) = 6
        _ScaleX                     ("Scale X", Float) = 1
        _ScaleY                     ("Scale Y", Float) = 1
        _PerspectiveFilter          ("Perspective Correction", Range(0, 1)) = 0.875
        _Sharpness                  ("Sharpness", Range(-1, 1)) = 0

        [HideInInspector] _WeightNormal     ("Weight Normal", Float) = 0
        [HideInInspector] _WeightBold       ("Weight Bold", Float) = 0.75
        [HideInInspector] _ShaderFlags      ("Flags", Float) = 0
        [HideInInspector] _ScaleRatioA      ("Scale Ratio A", Float) = 1
        [HideInInspector] _ScaleRatioB      ("Scale Ratio B", Float) = 1
        [HideInInspector] _ScaleRatioC      ("Scale Ratio C", Float) = 1
        [HideInInspector] _VertexOffsetX    ("Vertex Offset X", Float) = 0
        [HideInInspector] _VertexOffsetY    ("Vertex Offset Y", Float) = 0

        [HideInInspector] _ClipRect         ("Clip Rect", Vector) = (-32767, -32767, 32767, 32767)
        [HideInInspector] _MaskSoftnessX    ("Mask Softness X", Float) = 0
        [HideInInspector] _MaskSoftnessY    ("Mask Softness Y", Float) = 0

        [HideInInspector] _StencilComp      ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil          ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp        ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask  ("Stencil Read Mask", Float) = 255
        [HideInInspector] _CullMode         ("Cull Mode", Float) = 0
        [HideInInspector] _ColorMask        ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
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

        Cull [_CullMode]
        ZWrite Off
        Lighting Off
        ZTest [unity_GUIZTestMode]
        // Premultiplied alpha: supports normal alpha blend (face/outline/drop shadow)
        // AND screen/additive colored outer glow in a single CanvasRenderer pass.
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "DeathTextUI"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local _ OUTLINE_ON
            #pragma shader_feature_local _ UNDERLAY_ON
            #pragma shader_feature_local _ GLOW_ON

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                float4 texcoord0  : TEXCOORD0;
                float2 texcoord1  : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                float4 mask       : TEXCOORD1;
                float  faceEdge   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            // Global UI shader properties set by Unity UGUI
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            int   _UIVertexColorAlwaysGammaSpace;

            CBUFFER_START(UnityPerMaterial)
                half4 _FaceColor;
                float _FaceDilate;
                float _FaceSoftness;

                half4 _OutlineColor;
                float _OutlineWidth;
                float _OutlineSoftness;

                half4 _UnderlayColor;
                float _UnderlayOffsetX;
                float _UnderlayOffsetY;
                float _UnderlayDilate;
                float _UnderlaySoftness;

                half4 _GlowColor;
                half  _GlowBlendMode;
                half  _GlowIntensity;
                float _GlowOffset;
                float _GlowOuter;
                float _GlowInner;
                float _GlowPower;
                float _GlowBlurRadius;
                half  _GlowOverShadow;

                float _TextureWidth;
                float _TextureHeight;
                float _GradientScale;
                float _ScaleX;
                float _ScaleY;
                float _PerspectiveFilter;
                float _Sharpness;

                float _WeightNormal;
                float _WeightBold;
                float _ScaleRatioA;
                float _ScaleRatioB;
                float _ScaleRatioC;
                float _VertexOffsetX;
                float _VertexOffsetY;

                float4 _ClipRect;
                float  _MaskSoftnessX;
                float  _MaskSoftnessY;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float bold = step(input.texcoord0.w, 0.0);

                float4 vert = input.positionOS;
                vert.x += _VertexOffsetX;
                vert.y += _VertexOffsetY;

                float4 positionCS = TransformObjectToHClip(vert.xyz);

                float2 pixelSize = positionCS.w;
                float2 projScale = abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                pixelSize /= max(float2(abs(_ScaleX), abs(_ScaleY)) * projScale, float2(1e-5, 1e-5));

                float weight = lerp(_WeightNormal, _WeightBold, bold) * 0.25;
                float faceDilate = (weight + _FaceDilate * _ScaleRatioA) * 0.5;
                float faceEdge = 0.5 - faceDilate;

                half4 vertexColor = input.color;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                if (_UIVertexColorAlwaysGammaSpace != 0)
                {
                    vertexColor.rgb = SRGBToLinear(vertexColor.rgb);
                }
                #endif

                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                half2 maskSoftness = half2(max(_UIMaskSoftnessX, _MaskSoftnessX), max(_UIMaskSoftnessY, _MaskSoftnessY));

                output.positionCS = positionCS;
                output.color = vertexColor;
                output.uv = input.texcoord0.xy;
                output.mask = float4(
                    vert.xy * 2.0 - clampedRect.xy - clampedRect.zw,
                    0.25 / (0.25 * maskSoftness + abs(pixelSize) + 1e-5)
                );
                output.faceEdge = faceEdge;

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 atlasSize = max(float2(_TextureWidth, _TextureHeight), float2(1.0, 1.0));
                float2 invAtlasSize = 1.0 / atlasSize;

                // Compute exact screen-space SDF derivative so edges stay crisp even with
                // World Space Canvas, LookAt rotation, and per-character mesh scaling.
                float2 uvTexel = input.uv * atlasSize;
                float2 duvdx = ddx(uvTexel);
                float2 duvdy = ddy(uvTexel);
                float texelsPerPixel = sqrt(max(0.5 * (dot(duvdx, duvdx) + dot(duvdy, duvdy)), 1e-8));
                float sharpness = max(0.05, _Sharpness + 1.0);
                float sdfScale = (2.0 * max(_GradientScale, 1.0) * sharpness) / texelsPerPixel;

                float rawSD = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float faceEdge = input.faceEdge;

                // 1. Text Face
                float faceSoftPx = max(0.0, _FaceSoftness * _ScaleRatioA * 0.5 * sdfScale);
                float faceDistPx = (rawSD - faceEdge) * sdfScale;
                half faceMask = saturate((faceDistPx + 0.5 + faceSoftPx * 0.5) / (1.0 + faceSoftPx));

                half3 faceRgb = input.color.rgb * _FaceColor.rgb;
                half faceA = _FaceColor.a * faceMask;
                half4 fgPremul = half4(faceRgb * faceA, faceA);

                // 2. Outward Outline (preserves thin Japanese kanji stroke width)
                #ifdef OUTLINE_ON
                {
                    half outlineActive = smoothstep(0.0, 0.005, _OutlineWidth);
                    float outlineWidthSD = _OutlineWidth * _ScaleRatioA * 0.5;
                    float outlineEdge = faceEdge - outlineWidthSD;
                    float outlineSoftPx = max(0.0, _OutlineSoftness * _ScaleRatioA * 0.5 * sdfScale);
                    float outlineDistPx = (rawSD - outlineEdge) * sdfScale;
                    half outlineMask = saturate((outlineDistPx + 0.5 + outlineSoftPx * 0.5) / (1.0 + outlineSoftPx)) * outlineActive;

                    half outlineA = _OutlineColor.a * outlineMask;
                    half4 outlinePremul = half4(_OutlineColor.rgb * outlineA, outlineA);
                    fgPremul = fgPremul + outlinePremul * (1.0 - fgPremul.a);
                }
                #endif

                half faceAndOutlineA = fgPremul.a;

                // 3. Drop Shadow (Underlay)
                #ifdef UNDERLAY_ON
                {
                    float2 shadowUvOffset = float2(-_UnderlayOffsetX, -_UnderlayOffsetY) * (_ScaleRatioC * _GradientScale) * invAtlasSize;
                    float shadowRawSD = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + shadowUvOffset).a;

                    float shadowDilateSD = (_UnderlayDilate * _ScaleRatioC) * 0.5;
                    float shadowEdge = faceEdge - shadowDilateSD;
                    float shadowSoftPx = max(0.0, (_UnderlaySoftness * _ScaleRatioC) * 0.5 * sdfScale);
                    float shadowDistPx = (shadowRawSD - shadowEdge) * sdfScale;
                    half shadowMask = saturate((shadowDistPx + 0.5 + shadowSoftPx * 0.5) / (1.0 + shadowSoftPx));

                    // Guard against bleeding from neighboring atlas glyphs on the far edge of the quad
                    shadowMask *= smoothstep(0.0, 0.02, rawSD);

                    half shadowA = _UnderlayColor.a * shadowMask;
                    half4 shadowPremul = half4(_UnderlayColor.rgb * shadowA, shadowA);
                    fgPremul = fgPremul + shadowPremul * (1.0 - fgPremul.a);
                }
                #endif

                half3 outRgb = fgPremul.rgb;
                half outA = fgPremul.a;

                // 4. Outer Colored Blur / Glow (Screen or Additive)
                #ifdef GLOW_ON
                {
                    float glowSD = rawSD;
                    if (_GlowBlurRadius > 0.001)
                    {
                        float2 texel = invAtlasSize * _GlowBlurRadius;
                        float2 diag = texel * 0.70710678;

                        float blurSD = rawSD * 0.28;
                        blurSD += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( texel.x, 0.0)).a * 0.10;
                        blurSD += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-texel.x, 0.0)).a * 0.10;
                        blurSD += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0.0,  texel.y)).a * 0.10;
                        blurSD += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0.0, -texel.y)).a * 0.10;
                        blurSD += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( diag.x,  diag.y)).a * 0.08;
                        blurSD += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-diag.x,  diag.y)).a * 0.08;
                        blurSD += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( diag.x, -diag.y)).a * 0.08;
                        blurSD += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-diag.x, -diag.y)).a * 0.08;
                        glowSD = blurSD;
                    }

                    // Use full safe SDF margin outside the glyph while staying strictly above 0.01
                    // so glow fades smoothly to zero before reaching the character quad boundary.
                    float glowStart = faceEdge - _GlowOffset * 0.5;
                    float glowOuterEdge = max(0.01, glowStart - _GlowOuter * 0.49);
                    float glowT = saturate((glowSD - glowOuterEdge) / max(0.001, glowStart - glowOuterEdge));
                    float glowSmooth = glowT * glowT * (3.0 - 2.0 * glowT);
                    half glowMask = (half)pow(saturate(glowSmooth), max(0.05, _GlowPower));

                    // Guarantee zero bleeding from adjacent atlas glyphs even with extra blur
                    glowMask *= (half)smoothstep(0.0, 0.035, rawSD);

                    half3 glowRgb = _GlowColor.rgb * (_GlowColor.a * glowMask * _GlowIntensity);

                    // Face (+ outline) remains crisp in front of glow; shadow edge can optionally let subtle glow wrap over
                    half solidOcclusion = lerp(fgPremul.a, faceAndOutlineA, _GlowOverShadow);
                    half3 visibleGlowRgb = glowRgb * (1.0 - solidOcclusion);

                    // Optional subtle inner glow on the edge of the letter face
                    if (_GlowInner > 0.001)
                    {
                        float innerRange = max(0.001, _GlowInner * 0.5);
                        half innerMask = saturate(1.0 - max(0.0, rawSD - faceEdge) / innerRange) * faceA;
                        visibleGlowRgb += _GlowColor.rgb * (_GlowColor.a * innerMask * _GlowIntensity * 0.5);
                    }

                    // 0 = Screen (スクリーン風): bright over dark bg, keeps colored glow without clipping to white on bright bg
                    // 1 = Additive (加算): pure hardware additive (glowAlpha = 0)
                    half glowLuma = saturate(dot(visibleGlowRgb, half3(0.2126, 0.7152, 0.0722)));
                    half glowBlendAlpha = lerp(glowLuma, 0.0h, step(0.5h, _GlowBlendMode));

                    outRgb += visibleGlowRgb;
                    outA = saturate(outA + (1.0 - outA) * glowBlendAlpha);
                }
                #endif

                half clipMask = 1.0h;
                #ifdef UNITY_UI_CLIP_RECT
                {
                    half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw);
                    clipMask = m.x * m.y;
                }
                #endif

                // Multiply both RGB and Alpha by vertex alpha so DeathTextController fade-out
                // and TextStoryTextEffect fade-in cleanly fade face, shadow, AND additive/screen glow.
                half finalFade = input.color.a * clipMask;
                outRgb *= finalFade;
                outA *= finalFade;

                #ifdef UNITY_UI_ALPHACLIP
                clip(max(outA, max(outRgb.r, max(outRgb.g, outRgb.b))) - 0.001);
                #endif

                return half4(outRgb, outA);
            }
            ENDHLSL
        }
    }

    Fallback "TextMeshPro/Mobile/Distance Field"
}
