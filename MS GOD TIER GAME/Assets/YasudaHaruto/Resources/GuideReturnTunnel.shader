Shader "YasudaHaruto/Guide Return Tunnel"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float depth:TEXCOORD1; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.depth = -UnityObjectToViewPos(v.vertex).z;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float side = min(i.uv.x, 1-i.uv.x);
                float arch = smoothstep(.44,.49,abs(frac(i.uv.y/5)-.5));
                float3 wall = lerp(float3(.08,.065,.13),float3(.20,.14,.23),side*2);
                wall *= 1-.48*arch;
                float rail = 1-smoothstep(.003,.007,abs(side-.042));
                wall = lerp(wall,float3(.46,.34,.24),rail);
                float lamps = (1-smoothstep(.005,.025,abs(side-.23))) * arch;
                return half4(lerp(wall+lamps*float3(.95,.61,.22),float3(.035,.027,.059),saturate(i.depth/58)),1);
            }
            ENDHLSL
        }
    }
}
