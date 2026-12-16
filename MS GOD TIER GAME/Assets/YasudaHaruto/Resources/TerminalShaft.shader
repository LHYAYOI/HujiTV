Shader "YasudaHaruto/TerminalShaft"
{
    Properties
    {
        [HideInInspector] _ShaftVisibility("Visibility", Range(0,1)) = 1
        [HideInInspector] _ShelfBeam("Shelf", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Cull Front ZWrite Off ZTest Always
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _ShaftVisibility;
                float _ShelfBeam;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 local : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.local = p;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                if (_ShaftVisibility <= 0) return 0;
                // 背面が壁に埋まっても、壁より手前の光は残す。
                float3 eye = TransformWorldToObject(GetCameraPositionWS());
                float3 ray = i.local - eye;
                float3 nearFace = (sign(ray) * eye + .5) / max(abs(ray), .00001);
                float start = max(0, -min(nearFace.x, min(nearFace.y, nearFace.z)));
                float rawDepth = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS));
                float wallDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float backDepth = -TransformWorldToView(TransformObjectToWorld(i.local)).z;
                float endT = min(1, wallDepth / max(backDepth, .0001));
                if (endT <= start) return 0;

                float dt = (endT-start)/12;
                float sum = 0;
                [unroll] for (int k = 0; k < 12; ++k)
                {
                    float3 p = eye + ray * (start + (k+.5)*dt);
                    float h = saturate(p.y+.5);
                    float r = length(p.xz) / (1.2-.65*h);
                    float density = (1-smoothstep(.04,.39,r)) * smoothstep(0,.21,h);
                    density *= 1-smoothstep(.66,1,h);
                    if (_ShelfBeam > .5)
                    {
                        float2 dist = abs(p.xz) / (1.47-.47*h);
                        float2 profile = 1-smoothstep(.16,.305,dist);
                        density = profile.x * profile.y * smoothstep(0,.78,h);
                    }
                    sum += density*(.045+.36*h*h);
                }
                float t = clamp(-dot(eye.xz,ray.xz)/max(.00001,dot(ray.xz,ray.xz)),start,endT);
                float2 q = eye.xz+t*ray.xz;
                float streak = .8+.12*sin(q.x*60+q.y*11+_Time.y*.45)+.08*sin(q.x*120-q.y*21);
                float glow = sum * dt * length(ray) * 2.65 * streak * _ShaftVisibility;
                if (_ShelfBeam > .5)
                {
                    // 投影面積が小さい遠景だけ補い、近くでは従来の明るさに戻す。
                    float distanceToShelf = distance(GetCameraPositionWS(), TransformObjectToWorld(float3(0,0,0)));
                    float gain = lerp(.76, 1.65, smoothstep(6, 26, distanceToShelf));
                    return half4(float3(1,.67,.30)*glow*gain,0);
                }
                return half4(float3(1,.72,.39)*glow,0);
            }
            ENDHLSL
        }
    }
}
