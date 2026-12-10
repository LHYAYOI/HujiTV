Shader "YasudaHaruto/Spiral Shaft Fog"
{
    Properties { _Glow ("Portrait glow", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-30" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Glow;
                float4 _PortraitPosition;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; half density : TEXCOORD0; float3 worldPosition : TEXCOORD1; };
            Varyings Vert(float3 position : POSITION, half4 color : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.density = color.a;
                output.worldPosition = TransformObjectToWorld(position);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 mist = half3(.07h, .085h, .10h);
                float3 offset = input.worldPosition - _PortraitPosition.xyz;
                float attenuation = exp2(-.38 * dot(offset.xz, offset.xz) - .09 * offset.y * offset.y);
                mist += half3(.93h, .65h, .32h) * (_Glow * attenuation);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                mist = SRGBToLinear(mist);
                #endif
                return half4(mist, input.density);
            }
            ENDHLSL
        }
    }
}
