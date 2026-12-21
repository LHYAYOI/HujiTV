Shader "YasudaHaruto/TerminalDawn"
{
    Properties { _Opening ("Opening", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Opening;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 xy : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.xy = p.xy * float2(450,240);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Opening;
                float2 p = abs(i.xy);
                // 上部ゲートの円形断面に沿って光を広げる。
                float r = length(p);
                float radius = .14 + 2.18 * smoothstep(.12, 1, t);
                float edge = abs(r - radius);
                float core = 1 - smoothstep(radius * .66, radius + .06, r);
                float rim = exp(-edge / (.045 + .10*t));
                float halo = exp(-max(0, r - radius) / (.18 + .7*t));
                float3 col = float3(1,.88,.66) * (2.4 * core + 1.7 * rim)
                    + float3(1,.51,.16) * halo;
                return half4(col * smoothstep(0,.24,t), 1);
            }
            ENDHLSL
        }
    }
}