Shader "YasudaHaruto/CornerLight"
{
    Properties { _Strength ("Strength", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 position: POSITION; float2 uv: TEXCOORD0; };
            struct Output { float4 position: SV_POSITION; float2 uv: TEXCOORD0; };
            float _Strength;
            Output Vert(Input v)
            {
                Output o;
                o.position = TransformObjectToHClip(v.position);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                // Right jamb and the fan of light spilling onto the path.
                float2 p = i.uv;
                float x = p.x - .86;
                float plume = exp2(-abs(x) * 6 - 2.4 * p.y);
                float rim = exp2(-abs(x) * 28) * (1 - smoothstep(.5, .95, p.y));
                float floorLight = exp2(-abs(x) * 4 - 25 * abs(p.y - .055));
                float fade = smoothstep(0, .12, p.x) * (1 - smoothstep(.9, 1, p.x)) * (1 - smoothstep(.72, 1, p.y));
                return half4(half3(1,.85,.6) * _Strength * fade * (plume + .72 * rim + floorLight), 0);
            }
            ENDHLSL
        }
    }
}
