Shader "YasudaHaruto/Tutorial/StoryPaper"
{
    Properties
    {
        _MainTex ("Illustration", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Halo ("Halo only", Float) = 0
        _Near ("Fade near eye", Float) = 0
        [HideInInspector] _BedOpening ("Bed opening", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _BaseColor, _BedOpening;
                float _Halo, _Near;
            CBUFFER_END

            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.world);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float depth = -TransformWorldToView(i.world).z;
                float fade = (1 - smoothstep(7, 14, depth)) * smoothstep(_Near, _Near + .55, depth);
                float2 p = i.uv - .5;
                float radius = length(p);
                if (_Halo > .5)
                {
                    float glow = pow(saturate(1 - 4 * dot(p,p)), 3);
                    return half4(_BaseColor.rgb, _BaseColor.a * glow * fade);
                }

                half4 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, TRANSFORM_TEX(i.uv, _MainTex));
                // 隣の挿絵が縮小時に混ざらないよう、紙の外縁だけぼかす。
                ink.a *= smoothstep(0,.024,.5 - max(abs(p.x),abs(p.y)));
                if (_BedOpening.w > 0)
                {
                    // 線路を通す穴は床と同じワールド座標を参照する。
                    float edge = distance(i.world.xz, _BedOpening.xz) - _BedOpening.w;
                    ink.a *= smoothstep(0,.032,edge);
                    ink.rgb *= .12 + .88 * smoothstep(0,.21,edge);
                    ink.rgb += half3(.65,.32,.085) * (1 - smoothstep(.004,.023,abs(edge-.08)));
                    fade = (1 - smoothstep(6, 11, depth)) * smoothstep(.02,.18,depth);
                }
                return half4(ink.rgb, ink.a * fade) * _BaseColor;
            }
            ENDHLSL
        }
    }
}
