Shader "YasudaHaruto/Tutorial/Midnight"
{
    Properties { _Ink ("Ink", Color) = (.09,.10,.18,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                // 乗車位置を中心にして、移動中も光が上下に流れない夜空にする。
                o.clip = TransformWorldToHClip(_WorldSpaceCameraPos + p * 22);
                o.dir = p;
                return o;
            }

            float Hash(float2 p)
            {
                float3 v = frac(p.xyx * float3(.1031,.1030,.0973));
                v += dot(v, v.yzx + 33.33);
                return frac((v.x+v.y)*v.z);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.dir);
                float2 p = n.xz / (1.25 - n.y);
                float mist = sin(6*p.x + sin(p.y*5))*.19 + .39 + .16*sin(p.y*8 + p.x*2);
                float2 cell = p * 24;
                float2 index = floor(cell);
                float h = Hash(index);
                float2 uv = frac(cell) - .2 - .6*float2(Hash(index+4), Hash(index+15));
                float r = length(uv);
                float star = 1 - smoothstep(.003, max(.014,fwidth(r)),r);
                star += .12*exp(-22*r);
                star *= smoothstep(.7,1,h) * (.65 + .33*sin(6.28*h + _Time.y*.9));
                half3 col = _Ink.rgb * mist + half3(.013,.006,.003)*pow(saturate(1-abs(n.y+.18)),9);
                return half4(col + star*half3(.85,.55,.24),1);
            }
            ENDHLSL
        }
    }
}
