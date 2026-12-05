Shader "Yasuda/BookDrippingInk" {
Properties {
    [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
    _Progress ("Progress", Range(0,1)) = 0
}
SubShader {
Tags { "Queue"="Transparent" "RenderType"="Transparent" }
Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
V vert(appdata_base v) { V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o; }
float _Progress;
float splash(float2 uv,float2 center,float size,float seed) {
 float t=_Progress; float2 p=(uv-center+float2(0,t*t*(.22+.07*seed)))/size;
 float a=atan2(p.y,p.x);
 float edge=.82+.12*sin(5*a+seed)+.08*cos(9*a-seed);
 float body=1-smoothstep(edge-.04,edge+.04,length(p*float2(1.35,1)));
 for(int j=0;j<3;j++){
 float x=(j-1)*.34; float tip=-.48-t*(1.25+.7*sin(seed+j));
 float y=clamp(p.y,tip,-.38);
 float width=.06+.08*saturate((p.y-tip)*2)+.035*cos((p.y-tip)*4);
 body=max(body,1-smoothstep(width,width+.04,length(p-float2(x,y))));
 }
 return body;
}
fixed4 frag(V i):SV_Target {
 float mask=max(splash(i.uv,float2(.22,.69),.24,1),splash(i.uv,float2(.66,.59),.29,2));
 mask=max(mask,splash(i.uv,float2(.86,.82),.13,3));
 mask=max(mask,splash(i.uv,float2(.40,.42),.095,4));
 return fixed4(.055,.028,.077,mask*.91*(1-smoothstep(.58,1,_Progress)));
}
ENDCG
}
}
}
