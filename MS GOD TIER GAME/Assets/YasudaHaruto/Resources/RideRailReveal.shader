Shader "YasudaHaruto/RideRailReveal"
{
    Properties
    {
        _BaseMap ("Rail", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Metallic ("Metallic", Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = .32
        _Surface ("Surface", Float) = 1
        _Spirit ("Spirit", Range(0,1)) = .78
        _RevealCenter ("Wagon", Vector) = (0,0,0,0)
        _RevealRange ("Distance", Vector) = (2.1,3.7,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment Reveal
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            float4 _RevealCenter, _RevealRange;

            float _Spirit;

            half4 Reveal(Varyings input) : SV_Target
            {
                float d = distance(input.positionWS, _RevealCenter.xyz);
                float visibility = 1 - smoothstep(_RevealRange.x, _RevealRange.y, d);
                clip(visibility - .001);
                half4 color;
                LitPassFragment(input, color);
                // 近くでは枕木の木目を残し、先端では光の筋が重なってから実体化する。
                float3 p = input.positionWS;
                float t = _Time.y;
                float3 n = normalize(input.normalWS);
                float rim = 1 - saturate(dot(n, GetWorldSpaceNormalizeViewDir(p)));
                float wave = sin(dot(p, float3(3.1, 6, 2.3)) + t * 1.3);
                float flow = .5 + .5 * sin(d * 5.2 - t * 2.7 + wave + p.y * 18);
                float lace = pow(flow, 5) * (.5 + .5 * wave);
                float tip = 4 * visibility * (1 - visibility);
                float3 light = lerp(float3(.09,.28,.68), float3(.28,.93,1), .5 + .5 * wave);
                float energy = .12 + .32 * rim * rim + .36 * lace + .54 * tip;
                color.rgb = color.rgb * (1 - .32 * _Spirit) + light * energy * _Spirit;
                color.a *= visibility * (1 - _Spirit * (.42 - .16 * flow - .11 * rim));
                return color;
            }
            ENDHLSL
        }
    }
}
