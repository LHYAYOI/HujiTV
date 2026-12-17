Shader "YasudaHaruto/ReturnRailShade"
{
    Properties { _Opening ("Opening", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest Equal
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Opening;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float depth : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.depth = o.positionCS.w;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                return half4(0, 0, 0, smoothstep(2.8, 10, i.depth) * (1 - _Opening));
            }
            ENDHLSL
        }
    }
}
