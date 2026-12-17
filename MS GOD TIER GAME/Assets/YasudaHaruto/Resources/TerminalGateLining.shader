Shader "YasudaHaruto/TerminalGateLining"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Cull Front ZWrite Off ZTest LEqual
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float2 weight : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.weight = float2(p.y, abs(normal.y));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // 円筒の両端は描かず、ホームに向かって石壁本来の色に戻す。
                clip(.5 - i.weight.y);
                float fade = smoothstep(-1, .49, i.weight.x);
                return half4(half3(.083,.055,.101) * fade, 0);
            }
            ENDHLSL
        }
    }
}
