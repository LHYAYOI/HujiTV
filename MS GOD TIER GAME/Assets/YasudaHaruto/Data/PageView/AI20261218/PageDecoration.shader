Shader "Yasuda/Book/PageDecoration"
{
    Properties
    {
        [PerRendererData] _MainTex ("Page", 2D) = "white" {}
        _Art ("Bookmark or hidden guide artwork", 2D) = "white" {}
        [Toggle] _Guide ("Cover guide text", Float) = 0
        [Toggle] _GuideFrame ("Hide stray reading on right guide frame", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Art;
            float _Guide, _GuideFrame;
            struct Vertex
            {
                float4 pos : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings vert(Vertex v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // Coordinates use the original 310 x 360 page, measured from the top left.
            half4 decorate(float2 uv)
            {
                float2 size = float2(310,360);
                float2 p = float2(uv.x, 1-uv.y) * size;
                if (_GuideFrame > 0.5)
                {
                    // Obake_Huti2: only the stray reading at (4508,1575)-(4610,1626).
                    if (all(abs(p - float2(265, 86.5)) < float2(5, 3.5)))
                        return 0;
                    return tex2D(_MainTex, uv);
                }
                if (_Guide > 0.5)
                {
                    // Reuse only the two question-mark bands of Obake_Kabe1_NG.
                    if (p.x > 24 && p.x < 286 && p.y > 7 && p.y < 57)
                    {
                        float2 q = (p - float2(24,7))/float2(262,50);
                        float2 src = lerp(float2(64,29),float2(243,62),q);
                        return tex2D(_Art, float2(src.x,360-src.y)/size);
                    }
                    if (p.x > 12 && p.x < 298 && p.y > 291 && p.y < 346)
                    {
                        float2 q = (p - float2(12,291))/float2(286,55);
                        float2 src = lerp(float2(17,266),float2(293,340),q);
                        return tex2D(_Art, float2(src.x,360-src.y)/size);
                    }
                }
                else
                {
                    // Replace the entire baked icon, including its transparent margin.
                    float2 d = p - float2(p.x < 155 ? 46.6 : 272.5,72.5);
                    if (all(abs(d) < float2(13,12)))
                        return tex2D(_Art, saturate(0.5 + d * float2(1,-1)/24));
                }
                return tex2D(_MainTex,uv);
            }
            half4 frag(Varyings i) : SV_Target { return decorate(i.uv)*i.color; }
            ENDCG
        }
    }
}