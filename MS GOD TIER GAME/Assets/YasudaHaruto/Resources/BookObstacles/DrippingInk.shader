Shader "Yasuda/BookDrippingInk" {
Properties {
    [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
    _Progress ("Progress", Range(0,1)) = 0
    _Impact ("Impact", Range(0,1)) = 1
    _WaxTint ("Wax color", Color) = (1,.89,.70,1)
    _WaxAmount ("Wax tint amount", Range(0,1)) = 0
}
SubShader {
Tags { "Queue"="Transparent" "RenderType"="Transparent" }
Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
V vert(appdata_full v) { V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; o.color=v.color; return o; }
sampler2D _MainTex;
float _Progress;
float _Impact;
fixed4 _WaxTint;
float _WaxAmount;

fixed4 frag(V i):SV_Target
{
    float t = saturate(_Progress);
    // 飛沫ごとの中心から横に少し強く広げ、行き過ぎた分だけ一度戻す。
    float spread = smoothstep(0.0, .44, _Impact);
    float settle = smoothstep(.44, 1.0, _Impact);
    float2 peak = float2(1.15, 1.08);
    float2 scale = lerp(lerp(float2(.14, .19), peak, spread), float2(1, 1), settle);
    float2 uv = (i.uv - .5) / scale + .5;

    // 下端が伸びきった後も、飛沫全体は薄くなりながら下がり続ける。
    float creep = smoothstep(.08, .68, t);
    float slide = saturate((t - .08) / .92);
    slide *= smoothstep(0.0, .12, slide);
    float weight = .5 + .5 * cos(15.0 * uv.x + 1.7 * sin(6.0 * uv.x));
    float stretch = creep * (.06 + .18 * weight);
    uv.y = 1.0 + (uv.y - 1.0 + .07 * slide) / (1.0 + stretch);
    uv.x += .009 * creep * sin(6.0 * uv.y + creep) * sin(3.14159 * saturate(uv.x));
    clip(min(min(uv.x, uv.y), min(1.0 - uv.x, 1.0 - uv.y)));
    fixed4 paint = tex2D(_MainTex, saturate(uv)) * i.color;
    // 元の濃淡や飛沫の輪郭を残し、壁オバケの命中時だけ淡いロウ色に置き換える。
    float shade = lerp(.56, 1.0, saturate(Luminance(paint.rgb)));
    paint.rgb = lerp(paint.rgb, _WaxTint.rgb * shade, _WaxAmount);
    paint.a *= lerp(1.0, _WaxTint.a, _WaxAmount);
    paint.a *= 1.0 - smoothstep(.68, 1.0, t);
    return paint;
}
ENDCG
}
}
}
