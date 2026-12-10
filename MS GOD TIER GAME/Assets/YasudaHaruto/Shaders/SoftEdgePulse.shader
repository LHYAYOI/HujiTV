Shader "YasudaHaruto/Soft Edge Pulse"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _EdgeColor ("Edge Color", Color) = (0.25, 0.25, 0.25, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            float _Pulse, _Phase, _Reach, _Opacity;
            half4 _EdgeColor;
            Varyings vert(Vertex v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float2 a = abs(p);
                // Rounded rectangle keeps both side edges visible on a wide ride screen.
                float radius = pow(pow(a.x, 5.5) + pow(a.y, 5.5), 1.0 / 5.5);
                float angle = atan2(p.y, p.x + 0.00001);
                float phase = _Phase * 0.8;
                float bend = angle + 0.10 * sin(3.0 * angle + radius * 2.8 - phase * 1.3);
                float folds = 0.5 + 0.24 * sin(7.0 * bend + radius * 2.0)
                    + 0.08 * sin(11.0 * bend - phase * 0.65) + 0.10 * sin(5.0 * bend + 1.4);
                float swell = sin(3.0 * angle + 0.96 * phase + 1.3 * sin(angle - 0.53 * phase));
                float reach = max(0.001, _Reach * sqrt(_Pulse));
                // Long arches meet at slightly pointed, softly rounded tips.
                float arc = sin(4.0 * bend + 0.48 * sin(3.0 * bend + phase * 0.35));
                float tip = 1.0 - sqrt(arc * arc + 0.008);
                float depth = 0.52 + 0.09 * swell + (0.22 + 0.24 * folds) * tip;
                float feather = 0.39 + 0.05 * folds;
                float boundary = 1.0 - reach * depth;
                float mask = smoothstep(boundary - reach * feather, boundary + reach * feather, radius);
                // Animate the shade separately so the outer band stays opaque.
                float shade = 0.93 + 0.28 * (folds - 0.5) + 0.11 * swell;
                return half4(_EdgeColor.rgb * shade, mask * _Pulse * _Opacity * _EdgeColor.a);
            }
            ENDHLSL
        }
    }
}
