Shader "Hamada/LightMagicVignette"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Overlay"
        }

        Pass
        {
            Name "LightMagicVignette"

            ZTest Always
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                // x = weight (0..1), y = time, z = aspect (width / height), w = y flip (1 or -1)
                float4 _VignetteParams;
                // x = innerRadius, y = outerRadius, z = topWeightBoost, w = bottomTrim
                float4 _VignetteShape;
                // x = waveAmplitude, y = waveDistortion, z = streakDensity, w = flowSpeed
                float4 _VignetteWave;
                // x = opacity, y = glowIntensity, z = streakContrast, w = surgeExpand
                float4 _VignetteLook;
                half4 _CoreColor;
                half4 _TintColor;
                // x = flashWeight (0..1), y = maxOpacity, z = additiveBoost, w = unused
                float4 _FlashParams;
                half4 _FlashColor;
            CBUFFER_END

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 screenPos : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 pos = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.positionCS = pos;
                output.screenPos = pos.xy;
                return output;
            }

            float Hash21Periodic(float2 id, float periodX)
            {
                id.x = id.x - floor(id.x / periodX) * periodX;
                float3 p3 = frac(float3(id.x, id.y, id.x) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float PeriodicValueNoise(float2 coord, float periodX)
            {
                float2 i = floor(coord);
                float2 f = frac(coord);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21Periodic(i + float2(0.0, 0.0), periodX);
                float b = Hash21Periodic(i + float2(1.0, 0.0), periodX);
                float c = Hash21Periodic(i + float2(0.0, 1.0), periodX);
                float d = Hash21Periodic(i + float2(1.0, 1.0), periodX);

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float PeriodicFbm3(float2 coord, float basePeriodX)
            {
                float value = 0.0;
                float amp = 0.55;
                float total = 0.0;
                float period = basePeriodX;
                float2 p = coord;

                [unroll]
                for (int o = 0; o < 3; o++)
                {
                    value += PeriodicValueNoise(p, period) * amp;
                    total += amp;
                    p *= 2.0;
                    period *= 2.0;
                    amp *= 0.5;
                }

                return value / total;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float weight = _VignetteParams.x;
                if (weight <= 0.0001)
                {
                    return half4(0.0, 0.0, 0.0, 0.0);
                }

                float t = _VignetteParams.y;
                float aspect = max(_VignetteParams.z, 0.001);
                float flip = _VignetteParams.w;

                // 画面中心が (0, 0)、端が (-1..1)。上が +1、下が -1 にそろうように補正
                float2 p = input.screenPos;
                p.y *= flip;

                // 上側を少し厚め、下側を少し控えめにして視界と迫力を両立
                float2 shapedP = p;
                if (shapedP.y > 0.0)
                {
                    shapedP.y *= (1.0 + _VignetteShape.z);
                }
                else
                {
                    shapedP.y *= max(0.35, 1.0 - _VignetteShape.w);
                }

                // 楕円と角丸枠のブレンド距離(中央 = 0、辺付近 = ~1.0、四隅 = ~1.35)
                float ellipseDist = length(shapedP);
                float2 boxQ = max(abs(shapedP) - float2(0.18, 0.14), 0.0) / float2(0.82, 0.86);
                float boxDist = length(boxQ);
                float edgeDist = lerp(ellipseDist, boxDist, 0.35);

                // シームレス極座標(アスペクト補正で放射筋の幅を全周で均一にする)
                float2 dirP = float2(p.x * aspect, p.y);
                float rNorm = length(dirP);
                float angle = atan2(dirP.y, dirP.x);
                float angle01 = angle * 0.15915494 + 0.5; // 1 / (2 * PI)

                float waveAmp = _VignetteWave.x;
                float waveDistort = _VignetteWave.y;
                float basePeriod = max(4.0, round(_VignetteWave.z));
                float flowSpeed = _VignetteWave.w;

                // うねうねとした有機的なドメインワープ
                float warp1 = PeriodicValueNoise(float2(angle01 * 5.0 + t * 0.16, rNorm * 1.8 - t * flowSpeed * 0.65), 5.0) - 0.5;
                float warp2 = PeriodicValueNoise(float2(angle01 * 11.0 - t * 0.24, rNorm * 3.1 - t * flowSpeed * 1.05), 11.0) - 0.5;
                float angleWarp = (warp1 * 0.65 + warp2 * 0.35) * waveDistort;
                float radialWarp = (warp1 * 0.72 - warp2 * 0.28) * waveAmp;

                // レイヤー1: 大きくうねって内側へ伸びる白い霧・炎の舌
                float uPlume = frac(angle01 + angleWarp * 0.075);
                float plume = PeriodicFbm3(float2(uPlume * basePeriod, rNorm * 1.15 - t * flowSpeed), basePeriod);

                // レイヤー2: 放射状に走る細かい光の筋(ストリエーション)
                float finePeriod = basePeriod * 2.0;
                float uStreak = frac(angle01 - angleWarp * 0.095 + t * 0.025);
                float streaks = PeriodicFbm3(float2(uStreak * finePeriod, rNorm * 0.58 - t * flowSpeed * 1.45), finePeriod);

                // レイヤー3: 外周をふんわりつなぐ柔らかいもや
                float mistPeriod = max(4.0, round(basePeriod * 0.5));
                float uMist = frac(angle01 + angleWarp * 0.045 - t * 0.02);
                float mist = PeriodicFbm3(float2(uMist * mistPeriod, rNorm * 2.1 - t * flowSpeed * 0.45), mistPeriod);

                // 発動直後の広がり感を少し加えた内外半径
                float surge = _VignetteLook.w;
                float inner = max(0.05, _VignetteShape.x - surge);
                float outer = max(inner + 0.05, _VignetteShape.y);

                // 境界線をうねりノイズで大きく波打たせる
                float perturbedDist = edgeDist + radialWarp + (plume - 0.46) * waveAmp * 1.35 + (streaks - 0.5) * waveAmp * 0.45;
                float edgeMask = smoothstep(inner, outer, perturbedDist);

                // 画面中央のレティクル付近を確実にクリアに保つガード
                float centerClearGuard = smoothstep(inner * 0.42, inner * 0.92, ellipseDist);
                edgeMask *= centerClearGuard;

                // 放射筋の明暗とふんわりした霧の厚みを合成
                float streakField = saturate(plume * 0.52 + streaks * 0.48);
                float contrast = _VignetteLook.z;
                float shapedStreaks = pow(streakField, max(0.35, contrast));

                float softBase = smoothstep(inner + 0.12, outer + 0.15, edgeDist + radialWarp * 0.45) * (0.45 + 0.55 * mist);
                float veil = saturate(edgeMask * lerp(0.52, 1.45, shapedStreaks) + softBase * 0.48);
                veil = veil * veil * (3.0 - 2.0 * veil);

                // 内側の薄い縁は淡いアイスブルー白、重なるコアは純白へ
                half coreMix = saturate((half)(veil * 0.72 + shapedStreaks * edgeMask * 0.55));
                half3 col = lerp(_TintColor.rgb, _CoreColor.rgb, coreMix);

                half alpha = saturate((half)(veil * weight * _VignetteLook.x));

                // 光の筋のハイライト部分をふんわり加算発光させる
                half highlight = pow(saturate((half)(streaks * edgeMask)), 1.8h) * (half)weight;
                half3 glow = _CoreColor.rgb * (highlight * (half)_VignetteLook.y);

                return half4(col * alpha + glow, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "LightMagicFlash"

            ZTest Always
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VertFlash
            #pragma fragment FragFlash

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _VignetteParams;
                float4 _VignetteShape;
                float4 _VignetteWave;
                float4 _VignetteLook;
                half4 _CoreColor;
                half4 _TintColor;
                float4 _FlashParams;
                half4 _FlashColor;
            CBUFFER_END

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings VertFlash(Attributes input)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                return output;
            }

            half4 FragFlash(Varyings input) : SV_Target
            {
                half weight = (half)_FlashParams.x;
                if (weight <= 0.0001h)
                {
                    return half4(0.0h, 0.0h, 0.0h, 0.0h);
                }

                half alpha = saturate(weight * (half)_FlashParams.y);
                half3 additive = _FlashColor.rgb * (weight * (half)_FlashParams.z);
                return half4(_FlashColor.rgb * alpha + additive, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
