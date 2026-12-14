Shader "YasudaHaruto/Book/TabLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Bookmark", 2D) = "white" {}
        _LightAmount ("Catalog light", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            sampler2D _MainTex;
            half _LightAmount;

            Varyings Vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 tab = tex2D(_MainTex, i.uv) * i.color;
                half2 p = (i.uv - half2(.5, .72)) * half2(2, 2.5);
                half3 gold = half3(1, .86, .55);
                #ifndef UNITY_COLORSPACE_GAMMA
                gold = GammaToLinearSpace(gold);
                #endif
                half3 glow = lerp(half3(1,1,1), gold, saturate(dot(p,p) * .65));
                tab.rgb = lerp(tab.rgb, glow, saturate(_LightAmount * 1.45));
                // The two catalogs have different tab counts. Hide the swap at the peak.
                tab.a *= 1 - smoothstep(.72, 1.0, _LightAmount);
                return tab;
            }
            ENDCG
        }
    }
}
