Shader "YasudaHaruto/TerminalStars"
{
    Properties { [HideInInspector] _StarVisibility("Visibility", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+490" }
        Pass
        {
            Cull Front ZWrite On
            
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _StarVisibility;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 local : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.local = p;
                return o;
            }
            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Stars(float2 uv, float n)
            {
                float2 cell = floor(uv*n);
                float seed = Hash(cell);
                float2 offset = float2(Hash(cell+17),Hash(cell-31))*.76+.12;
                float r = length(frac(uv*n)-offset);
                float size = .026+.062*seed*seed;
                float twinkle = .83+.17*sin(_Time.y*(1+seed)+seed*60);
                return step(.67,seed)*twinkle*(1.7*exp2(-r*r/(size*size))+.09*exp2(-28*r*r));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize((i.local - TransformWorldToObject(GetCameraPositionWS())) * float3(64,58,90));
                float2 uv = float2(atan2(d.x,-d.z),asin(clamp(d.y,-1,1)));
                float2 sky = uv + float2(_Time.y*.002, 0);
                float mist = exp2(-12*abs(uv.y-.25-.17*sin(uv.x*5)));
                float3 color = float3(.003,.004,.016) + mist*float3(.028,.019,.084);
                color += Stars(sky,44)*float3(.68,.81,1) + Stars(sky+3,19)*float3(1,.82,.6);
                // Alternate between the two apertures above the departure gate.
                float cycle = floor(_Time.y/5.8);
                float t = frac(_Time.y/5.8)*5.8;
                float2 head = fmod(cycle,2)<1 ? float2(-.116,.23) : float2(.17,.28);
                head.y += (Hash(cycle.xx)-.5)*.012;
                head += float2(.51,-.18)*(t-.5);
                float2 delta = uv - head;
                float along = dot(delta,float2(-.943,.333));
                float across = dot(delta,float2(.333,.943));
                float trail = exp2(-abs(across)*410-abs(along)*13)*smoothstep(-.005,0,along);
                color += float3(1.4,1.55,2)*trail*smoothstep(0,.16,t)*(1-smoothstep(.8,1.15,t));
                return half4(color * _StarVisibility,1);
            }
            ENDHLSL
        }
    }
}
