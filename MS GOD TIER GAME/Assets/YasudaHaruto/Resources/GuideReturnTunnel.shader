Shader "YasudaHaruto/Guide Return Tunnel"
{
    Properties
    {
        [HideInInspector] _TunnelLength("Departure length", Float) = 0
        [HideInInspector] _TrackMesh("Physical rails", Float) = 0
    }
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
            float _TunnelLength, _TrackMesh;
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
                if (_TunnelLength > 0 && i.uv.y < 0)
                {
                    // ホーム側のアーチ。内縁はトンネルと同色、外側は暖色の石と真鍮の二重縁。
                    float d = -i.uv.y;
                    float row = floor(max(0, d - 1.45) / .82);
                    float sector = i.uv.x * 32 + .5 * fmod(row, 2);
                    float seam = abs(frac(sector + .5) - .5);
                    float band = abs(frac((d - 1.45) / .82 + .5) - .5);
                    float grain = frac(sin(dot(float2(floor(sector), row), float2(13.12, 42.7))) * 932.6);
                    float3 stone = float3(.21,.135,.10) * (.76 + .32 * grain);
                    stone *= .54 + .46 * smoothstep(.003,.026,min(seam,band));
                    float3 rim = lerp(float3(.095,.066,.11),float3(.36,.19,.085),smoothstep(0,.95,d));
                    rim *= .56 + .44 * smoothstep(.002,.024,seam);
                    float trim = min(abs(d - .62),abs(d - 1.27));
                    rim += float3(.55,.31,.11) * (1 - smoothstep(.015,.065,trim));
                    return half4(lerp(rim,stone,smoothstep(1.31,1.45,d)),1);
                }
                float arch = smoothstep(.44,.49,abs(frac(i.uv.y/5)-.5));
                float3 wall = lerp(float3(.08,.065,.13),float3(.20,.14,.23),side*2);
                wall *= 1-.48*arch;
                float rail = 1-smoothstep(.003,.007,abs(side-.042));
                // 実体レールを使わない旧ルートだけ床に線を描く。
                if (_TunnelLength <= 0 && _TrackMesh < .5) wall = lerp(wall,float3(.46,.34,.24),rail);
                float lamps = (1-smoothstep(.005,.025,abs(side-.23))) * arch;
                float3 color = lerp(wall+lamps*float3(.95,.61,.22),float3(.035,.027,.059),saturate(i.depth/58));
                if (_TunnelLength > 0) color *= 1-smoothstep(_TunnelLength-9, _TunnelLength-.1, i.uv.y);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
