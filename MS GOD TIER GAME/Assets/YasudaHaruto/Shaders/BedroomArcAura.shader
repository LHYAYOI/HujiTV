Shader "Yasuda/BedroomArcAura"
{
    Properties { _Strength ("Glow", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Cull Back
            ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Strength;
            float4 _Wrap;
            struct Attr { float4 pos : POSITION; float3 normal : NORMAL; };
            struct Vary { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            Vary Vert(Attr v)
            {
                Vary o;
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.world = TransformObjectToWorld(v.pos.xyz) + o.normal * (.035 + .009 * sin(_Time.y*6 + o.normal.y*8));
                o.clip = TransformWorldToHClip(o.world);
                return o;
            }
            half4 Frag(Vary i) : SV_Target
            {
                float rim = 1 - saturate(dot(normalize(i.normal), GetWorldSpaceNormalizeViewDir(i.world)));
                float phase = dot(i.world, float3(5,9,4)) - _Time.y * 5;
                float wave = .5 + .5 * sin(phase + 1.8 * sin(i.world.x * 6 + _Time.y * 3));
                float spark = pow(wave, 5);
                float edge = smoothstep(.15, .92, rim);
                half3 tint = lerp(half3(.21,.06,1.55), half3(2.4,1.15,3.2), spark);
                float height = (i.world.y - _Wrap.x) * _Wrap.y;
                float front = _Wrap.z * 1.44 - .22 - height + .06 * (wave - .5);
                float cover = smoothstep(-.14, .04, front);
                float band = 1 - smoothstep(.02, .16, abs(front));
                float glow = .18 + .18 * wave + edge * (.8 + .45 * wave);
                return half4(tint + band * half3(.85,.55,1), saturate(_Strength * (cover * glow + band)));
            }
            ENDHLSL
        }
    }
}

