Shader "YasudaHaruto/Spiral Shaft Fog"
{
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
            struct Varyings { float4 position : SV_POSITION; half density : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, half4 color : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.density = color.a;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 mist = half3(.07h, .085h, .10h);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                mist = SRGBToLinear(mist);
                #endif
                return half4(mist, input.density);
            }
            ENDHLSL
        }
    }
}
