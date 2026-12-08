Shader "Custom/URP/SwirlMaterialTransition"
{
    Properties
    {
        [Header(Transition)]
        _Progress ("Transition Progress (A -> B)", Range(0, 1)) = 0
        [Toggle] _ReverseDirection ("Outer To Center", Float) = 0

        [Header(Material A)]
        _BaseMapA ("Texture A", 2D) = "white" {}
        _BaseColorA ("Color A", Color) = (1, 1, 1, 1)
        _MetallicA ("Metallic A", Range(0, 1)) = 0
        _SmoothnessA ("Smoothness A", Range(0, 1)) = 0.2
        [HDR] _EmissionColorA ("Emission A", Color) = (0, 0, 0, 1)

        [Header(Material B)]
        _BaseMapB ("Texture B", 2D) = "white" {}
        _BaseColorB ("Color B", Color) = (1, 1, 1, 1)
        _MetallicB ("Metallic B", Range(0, 1)) = 0
        _SmoothnessB ("Smoothness B", Range(0, 1)) = 0.2
        [HDR] _EmissionColorB ("Emission B", Color) = (0, 0, 0, 1)

        [Header(Object Center Swirl)]
        _SwirlCenterOS ("Object Center (Local)", Vector) = (0, 0, 0, 0)
        _SwirlAxisU ("Swirl Plane Axis U", Vector) = (1, 0, 0, 0)
        _SwirlAxisV ("Swirl Plane Axis V", Vector) = (0, 1, 0, 0)
        _SwirlHalfSize ("Object Half Size (U, V)", Vector) = (0.5, 0.5, 0, 0)
        _SwirlAspect ("Swirl Aspect Ratio", Range(0.25, 4.0)) = 1.0
        _SwirlStrength ("UV Swirl Strength", Range(0, 15)) = 5.5
        _SwirlRadius ("Swirl Radius", Range(0.2, 3.0)) = 1.45
        _SwirlFalloff ("Swirl Falloff", Range(0.2, 4.0)) = 1.3
        _SwirlDirection ("Swirl Direction (-1 or 1)", Range(-1, 1)) = 1.0
        _SwirlPull ("Vortex Pull", Range(-0.5, 0.8)) = 0.15

        [Header(Spiral Wipe Mask)]
        _SpiralArms ("Spiral Arms", Range(1, 6)) = 2
        _SpiralTightness ("Spiral Tightness", Range(0, 25)) = 8.0
        _SpiralSpin ("Spiral Spin Speed", Range(0, 20)) = 8.0
        _SpiralWaveWeight ("Spiral Pattern Weight", Range(0, 0.7)) = 0.35
        _EdgeSoftness ("Edge Softness", Range(0.01, 0.4)) = 0.12
        _NoiseScale ("Noise Scale", Range(1, 30)) = 5.0
        _NoiseStrength ("Noise Strength", Range(0, 0.4)) = 0.08

        [Header(Rendering)]
        _UnlitBlend ("Unlit Blend (0=Lit, 1=Unlit)", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
        }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Progress;
            float _ReverseDirection;

            float4 _BaseMapA_ST;
            half4 _BaseColorA;
            half _MetallicA;
            half _SmoothnessA;
            half4 _EmissionColorA;

            float4 _BaseMapB_ST;
            half4 _BaseColorB;
            half _MetallicB;
            half _SmoothnessB;
            half4 _EmissionColorB;

            float4 _SwirlCenterOS;
            float4 _SwirlAxisU;
            float4 _SwirlAxisV;
            float4 _SwirlHalfSize;
            float _SwirlAspect;
            float _SwirlStrength;
            float _SwirlRadius;
            float _SwirlFalloff;
            float _SwirlDirection;
            float _SwirlPull;

            float _SpiralArms;
            float _SpiralTightness;
            float _SpiralSpin;
            float _SpiralWaveWeight;
            float _EdgeSoftness;
            float _NoiseScale;
            float _NoiseStrength;

            half _UnlitBlend;
            float _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMapA);
            SAMPLER(sampler_BaseMapA);
            TEXTURE2D(_BaseMapB);
            SAMPLER(sampler_BaseMapB);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD5;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float2 RotateAndPull2D(float2 pos, float twistAngle, float pullAmount)
            {
                float s;
                float c;
                sincos(twistAngle, s, c);

                float2 rotated;
                rotated.x = pos.x * c - pos.y * s;
                rotated.y = pos.x * s + pos.y * c;

                return rotated * max(0.05, 1.0 + pullAmount);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.positionOS = input.positionOS.xyz;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(posInputs);
                #endif

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float p = saturate(_Progress);
                float aspect = max(_SwirlAspect, 0.001);
                float radius = max(_SwirlRadius, 0.001);

                //オブジェクト中心基準の平面ローカル座標（-1〜1付近）を算出
                float3 relOS = input.positionOS - _SwirlCenterOS.xyz;
                float2 local2D = float2(dot(relOS, _SwirlAxisU.xyz), dot(relOS, _SwirlAxisV.xyz));
                float maxHalf = max(max(_SwirlHalfSize.x, _SwirlHalfSize.y), 0.001);
                float2 objPos = local2D / maxHalf;
                objPos.x *= aspect;

                //オブジェクト平面の変位をUV空間の変位へ正確に写像するためのヤコビアンを算出
                float2 dObj_dx = ddx(objPos);
                float2 dObj_dy = ddy(objPos);
                float2 dUV_dx = ddx(input.uv);
                float2 dUV_dy = ddy(input.uv);
                float det = dObj_dx.x * dObj_dy.y - dObj_dx.y * dObj_dy.x;
                float validDet = step(1e-7, abs(det));
                float invDet = validDet / (det + (1.0 - validDet));
                float2 dUV_dObjX = (dUV_dx * dObj_dy.y - dUV_dy * dObj_dx.y) * invDet;
                float2 dUV_dObjY = (-dUV_dx * dObj_dy.x + dUV_dy * dObj_dx.x) * invDet;

                float dist = length(objPos);
                float angle = atan2(objPos.y, objPos.x);

                //オブジェクト中心ほど強くねじれる渦の減衰係数
                float radialFalloff = saturate(1.0 - dist / radius);
                radialFalloff = pow(radialFalloff, max(_SwirlFalloff, 0.01));

                //Aは進捗とともに渦へ吸い込まれるようにねじれ、Bは同じ回転方向でほどけながら現れる
                float swirlBase = _SwirlStrength * radialFalloff * _SwirlDirection;
                float twistA = p * swirlBase;
                float twistB = -(1.0 - p) * swirlBase;

                float pullA = p * _SwirlPull * radialFalloff;
                float pullB = -(1.0 - p) * _SwirlPull * radialFalloff;

                float2 deltaObjA = RotateAndPull2D(objPos, twistA, pullA) - objPos;
                float2 deltaObjB = RotateAndPull2D(objPos, twistB, pullB) - objPos;

                float2 deltaUvA = dUV_dObjX * deltaObjA.x + dUV_dObjY * deltaObjA.y;
                float2 deltaUvB = dUV_dObjX * deltaObjB.x + dUV_dObjY * deltaObjB.y;
                deltaUvA = clamp(deltaUvA, float2(-2.0, -2.0), float2(2.0, 2.0));
                deltaUvB = clamp(deltaUvB, float2(-2.0, -2.0), float2(2.0, 2.0));

                float2 uvA = input.uv + deltaUvA;
                float2 uvB = input.uv + deltaUvB;

                float2 texUvA = uvA * _BaseMapA_ST.xy + _BaseMapA_ST.zw;
                float2 texUvB = uvB * _BaseMapB_ST.xy + _BaseMapB_ST.zw;

                half4 colA = SAMPLE_TEXTURE2D(_BaseMapA, sampler_BaseMapA, texUvA) * _BaseColorA;
                half4 colB = SAMPLE_TEXTURE2D(_BaseMapB, sampler_BaseMapB, texUvB) * _BaseColorB;

                //オブジェクト中心からシームなく広がる渦巻きワイプマスクを生成
                float arms = max(1.0, round(_SpiralArms));
                float2 cornerVec = float2((_SwirlHalfSize.x / maxHalf) * aspect, _SwirlHalfSize.y / maxHalf);
                float maxExtent = max(length(cornerVec), 0.001);
                float radialNorm = saturate(dist / maxExtent);
                float baseDist = lerp(radialNorm, 1.0 - radialNorm, saturate(_ReverseDirection));

                float spiralPhase = angle * arms - dist * _SpiralTightness * _SwirlDirection + p * _SpiralSpin * _SwirlDirection;
                float spiralWave = sin(spiralPhase) * 0.5 + 0.5;
                float noiseVal = ValueNoise(objPos * _NoiseScale + float2(p * 0.75, -p * 0.75));

                float field = lerp(baseDist, spiralWave, saturate(_SpiralWaveWeight));
                field = saturate(field + (noiseVal - 0.5) * _NoiseStrength);

                float softness = max(_EdgeSoftness, 0.001);
                float threshold = lerp(-softness, 1.0 + softness, p);
                float blend = 1.0 - smoothstep(threshold - softness, threshold + softness, field);
                blend = (p <= 0.0001) ? 0.0 : ((p >= 0.9999) ? 1.0 : blend);

                half3 albedo = lerp(colA.rgb, colB.rgb, blend);
                half alpha = lerp(colA.a, colB.a, blend);
                half metallic = lerp(_MetallicA, _MetallicB, blend);
                half smoothness = lerp(_SmoothnessA, _SmoothnessB, blend);
                half3 emission = lerp(_EmissionColorA.rgb, _EmissionColorB.rgb, blend);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = NormalizeNormalPerPixel(input.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                inputData.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                inputData.shadowCoord = float4(0, 0, 0, 0);
                #endif
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = metallic;
                surfaceData.specular = half3(0, 0, 0);
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.emission = emission;
                surfaceData.occlusion = 1.0;
                surfaceData.alpha = alpha;

                half4 litColor = UniversalFragmentPBR(inputData, surfaceData);
                half4 unlitColor = half4(albedo + emission, alpha);
                half4 finalColor = lerp(litColor, unlitColor, _UnlitBlend);

                finalColor.rgb = MixFog(finalColor.rgb, inputData.fogCoord);
                return finalColor;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
