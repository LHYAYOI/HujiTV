Shader "YasudaHaruto/Spider Silk"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Input { float3 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };
            Output Vert(Input i)
            {
                Output o;
                o.position = TransformObjectToHClip(i.position);
                o.fog = ComputeFogFactor(o.position.z);
                o.uv = i.uv;
                o.color = i.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb = SRGBToLinear(o.color.rgb);
                #endif
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half edge = abs(i.uv.x * 2 - 1);
                half sheen = 1.0 - .55 * edge + .24 * pow(saturate(1 - abs(i.uv.y - .4) * 5), 3);
                return half4(MixFog(i.color.rgb * sheen, i.fog), i.color.a * (1 - smoothstep(.56, 1, edge)));
            }
            ENDHLSL
        }
    }
}
