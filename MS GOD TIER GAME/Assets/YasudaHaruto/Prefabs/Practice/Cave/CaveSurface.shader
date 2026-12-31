Shader "YasudaHaruto/CaveSurface"
{
    Properties
    {
        _BaseColor("Color", Color) = (1,1,1,1)
        _Water("Water", Float) = 0
        _Glow("Crystal", Float) = 0
        [HideInInspector] _BedOpening("Opening", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Water;
                float _Glow;
                float4 _BedOpening;
            CBUFFER_END
            struct V { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 local : TEXCOORD1; };
            V vert(float3 p : POSITION)
            {
                V o;
                o.local = p;
                o.pos = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.pos);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 dir = i.pos - _WorldSpaceCameraPos;
                float d = length(dir);
                float3 color = _BaseColor.rgb;
                float fade = 1 - smoothstep(5, 13, d);
                if (_BedOpening.w > 0)
                {
                    float2 p = i.pos.xz - _BedOpening.xz;
                    float r = length(p);
                    float edge = r - _BedOpening.w;
                    clip(edge);
                    // 紙の周辺は黒に溶かし、穴の縁には布の折り返しのような陰影を残す。
                    if (_Water > .5)
                        color = float3(.12,.087,.067) * (1 - smoothstep(1.4, 4.6, r));
                    else
                        color *= .68 + .32 * saturate(i.pos.y - _BedOpening.y + .2);
                    // 近づいた際にマットレスの断面が白い輪として光らないよう、穴の内側を暗くする。
                    float under = 1 - smoothstep(.18,.38,i.pos.y - _BedOpening.y);
                    color *= smoothstep(0,.24,edge) * (1 - under * (1 - smoothstep(.20,.65,edge)) * .94);
                    return half4(color * (1 - smoothstep(6, 11, d)), 1);
                }
                if (_Water > .5)
                {
                    // 薄い反射を水平方向にだけ揺らす。上下移動の錯覚が起きないようにする。
                    float2 p = i.pos.xz;
                    float wave = sin(p.y*21 + sin(p.x*3 + _Time.y*.4)*2 + _Time.y*.7);
                    float streak = pow(saturate(wave*.5+.5),9) * pow(saturate(.5+.5*sin(p.x*3 + p.y*.6)),4);
                    color += float3(.012,.05,.064)*streak;
                }
                else if (_Glow > .5)
                {
                    color *= .36 + .96*saturate(i.local.y);
                    color += float3(.1,.26,.35)*pow(saturate(i.local.y),5);
                }
                else
                {
                    float light = saturate(.5 + .5*sin(i.pos.z * 1.7 + i.pos.y * .46));
                    color *= .28 + .75 * light;
                }
                return half4(color*fade,1);
            }
            ENDHLSL
        }
    }
}
