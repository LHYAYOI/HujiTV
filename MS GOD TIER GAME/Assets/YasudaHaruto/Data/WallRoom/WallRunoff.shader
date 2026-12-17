Shader "YasudaHaruto/WallRunoff"
{
    Properties
    {
        _BaseMap ("Wall texture", 2D) = "white" {}
        _Wax ("Wax", Color) = (.42, .24, .18, 1)
        _Sheen ("Reflected candlelight", Color) = (.78, .51, .29, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Wax, _Sheen;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 flow : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half3 flow : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.flow = v.flow.rgb;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // ロウの厚み・先端・壁との境界はメッシュの変形と同じ位相で受け取る。
                half wave = i.flow.r;
                half tip = i.flow.g;
                half thickness = i.flow.b;
                half3 n = SafeNormalize(i.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                half3 grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 wax = _Wax.rgb * (.28h + .36h * thickness + .21h * wave + .30h * tip);
                wax *= .82h + .5h * grain;
                // 曲面が上向く部分だけに柔らかい照り返しを置き、縁全体は光らせない。
                half3 reflection = reflect(-view, n);
                half sheen = pow(saturate(reflection.y), 8.0h) * (.1h + .36h * wave);
                wax += _Sheen.rgb * thickness * (sheen + tip * .11h);
                return half4(wax, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
