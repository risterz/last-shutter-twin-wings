Shader "LastShutter/Low iron glass"
{
    Properties
    {
        [NoScaleOffset] _Wipe ("Wash marks and annealing ripple", 2D) = "grey" {}
        [NoScaleOffset] _RoomLight ("Baked room radiance", Cube) = "" {}
        [HideInInspector] _RoomOrigin ("Probe centre / mip ratio", Vector) = (0,1.8,0,1)
        [HideInInspector] _RoomMin ("Room low corner", Vector) = (-6,0,-12,0)
        [HideInInspector] _RoomMax ("Room high corner", Vector) = (6,4,12,0)
        [HideInInspector] _ZWrite ("Transparent depth write", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Single transmission"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            Cull Back
            ZWrite [_ZWrite]
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Wipe); SAMPLER(sampler_Wipe);
            TEXTURECUBE(_RoomLight); SAMPLER(sampler_RoomLight);

            CBUFFER_START(UnityPerMaterial)
                float4 _RoomOrigin;
                float4 _RoomMin;
                float4 _RoomMax;
            CBUFFER_END
            half _CS_Brownout;

            struct Vertex
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Frame
            {
                float4 positionCS : SV_POSITION;
                float3 captureWS : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half2 uv : TEXCOORD2;
                float2 wipe : TEXCOORD3;
            };

            Frame Vert(Vertex v)
            {
                Frame o;
                o.captureWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.captureWS);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                // UV follows a door leaf and its dimensions while the optical
                // projection stays fixed to the correct part of the gallery.
                float2 tangent = float2(o.normal.z, -o.normal.x);
                o.wipe = float2(dot(v.positionOS.xz, tangent), v.positionOS.y) * .574;
                return o;
            }

            // Intersect reflected sight lines with the room instead of
            // painting one skybox at infinity across all 24 shopfronts.
            float3 ProjectRoom(float3 p, float3 r)
            {
                float3 lo = _RoomMin.xyz;
                float3 hi = _RoomMax.xyz;
                float3 at = clamp(p, lo + .012, hi - .012);
                float3 positive = step(0.0, r);
                float3 wall = lerp(lo, hi, positive);
                float3 signedDir = (positive * 2.0 - 1.0) * max(abs(r), .00015);
                float3 t = (wall - at) / signedDir;
                float walk = min(t.x, min(t.y, t.z));
                return at + walk * r - _RoomOrigin.xyz;
            }

            half4 Frag(Frame i) : SV_Target
            {
                half3 wipe = SAMPLE_TEXTURE2D(_Wipe, sampler_Wipe, i.wipe).rgb;
                half2 edge = min(i.uv, 1.0h - i.uv);
                half rim = 1.0h - smoothstep(.003h,.022h,min(edge.x*2.0h,edge.y));
                half film = saturate(.78h * wipe.b + .20h * rim);
                half3 n = normalize(i.normal);
                float3 eye = GetWorldSpaceNormalizeViewDir(i.captureWS);
                half3 tangent = half3(n.z, 0.0h, -n.x);
                half2 slope = (wipe.rg * 2.0h - 1.0h) * .0065h;
                n = normalize(n + tangent * slope.x + half3(0.0h,slope.y,0.0h));
                float3 ray = reflect(-eye, float3(n));
                float3 uvw = ProjectRoom(i.captureWS, ray);
                half lod = (1.75h + 1.2h * film) * _RoomOrigin.w;
                half3 env = SAMPLE_TEXTURECUBE_LOD(_RoomLight, sampler_RoomLight, uvw, lod).rgb;
                // Fresnel from two low-iron faces. Bound the grazing reflection
                // so a nearby clue or silhouette stays readable behind glass.
                half q = 1.0h - saturate(dot(eye, n));
                half fresnel = .050h + .34h * q*q*q*q*q;
                half reflectance = min(.235h, fresnel + .017h * film);
                half3 incoming = env / (1.0h + .62h * env);
                half power = 1.0h - .63h * saturate(_CS_Brownout);
                half3 reflection = incoming * half3(.89h,1.0h,.98h) * reflectance;
                half3 residual = half3(.0025h,.0034h,.0034h) * (film + .70h * rim);
                return half4((reflection + residual) * power, reflectance + .035h * film);
            }
            ENDHLSL
        }
    }
}

