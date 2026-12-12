Shader "YasudaHaruto/Bedroom Candle"
{
    Properties
    {
        [MainTexture] _BaseMap("Candle", 2D) = "white" {}
        [HDR] _EmissionColor("SpawnGhost", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _EmissionColor;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half3 light:TEXCOORD1; };
            Output Vert(Input v)
            {
                Output o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                // Head_picture のアトラス範囲を絵の面の 0..1 に戻す。
                o.uv = (v.uv - float2(.25151992,.3032822)) / float2(.22368133,.2893107);
                half3 n = TransformObjectToWorldNormal(v.normalOS);
                Light sun = GetMainLight();
                o.light = max(.32, SampleSH(n) + sun.color * saturate(dot(n,sun.direction)));
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                // 波紋はお化けの出現点で描き、絵には枠と同期する紫の発光だけを残す。
                float2 uv = (i.uv - .5) * float2(.773,1) + .5;
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,saturate(uv)).rgb;
                half3 glow = _EmissionColor.rgb * (.095 + .24 * paint);
                return half4(paint * i.light + glow, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
