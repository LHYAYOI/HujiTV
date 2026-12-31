Shader "YasudaHaruto/PracticeTimber"
{
    Properties { _BaseColor ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _BaseColor;
            struct Varyings { float4 position : SV_POSITION; float2 board : TEXCOORD0; };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.board = position.xz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 板ごとに木目をずらし、溝の上と下で陰影を変える。
                float2 p = input.board;
                float row = (p.y + .5) * 7;
                float id = floor(row);
                float t = frac(row);
                float f = 9 * t + id * 11 + .75 * sin(p.x * 8 + id) + .45 * sin(p.x * 19 - id);
                float grain = .86 + .14 * sin(f) + .09 * sin(f * 3.7) + .06 * sin(f * 9);
                float shade = .92 + .13 * sin(id * 7.8) - .3 * dot(p,p);
                shade *= .36 + .64 * smoothstep(.012, .055, t);
                shade += .28 * smoothstep(.94, .985, t);
                return half4(half3(.18,.069,.034) * grain * shade, 1) * _BaseColor;
            }
            ENDHLSL
        }
    }
}

