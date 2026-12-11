Shader "Yasuda/BedroomLiftAura"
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
            struct Attr { float4 pos : POSITION; float3 normal : NORMAL; };
            struct Vary { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            Vary Vert(Attr v)
            {
                Vary o;
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.world = TransformObjectToWorld(v.pos.xyz) + o.normal * (.022 + .007 * sin(_Time.y*5 + v.pos.y*12));
                o.clip = TransformWorldToHClip(o.world);
                return o;
            }
            half4 Frag(Vary i) : SV_Target
            {
                float rim = 1 - saturate(dot(normalize(i.normal), GetWorldSpaceNormalizeViewDir(i.world)));
                float wave = .5 + .5 * sin(i.world.y * 13 - _Time.y * 4 + sin(i.world.x * 7));
                return half4(.72, .22 + .12*wave, 1, _Strength * (.08 + .85 * pow(rim, 2)) * (.75 + .25*wave));
            }
            ENDHLSL
        }
    }
}
