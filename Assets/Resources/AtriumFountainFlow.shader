Shader "LastShutter/Atrium Water"
{
    Properties
    {
        _FlowMap("Aeration and reflection field", 2D) = "black" {}
        _Veil("Water tint", Color) = (0.71,0.76,0.75,1)
        _FlowTime("Scene-owned clock", Float) = 0
        _Impact("Impact layer", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Fountain flow"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FountainVertex
            #pragma fragment FountainFragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FlowMap);
            SAMPLER(sampler_FlowMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Veil;
                float _FlowTime;
                float _Impact;
            CBUFFER_END

            struct SourceVert
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 mask : TEXCOORD1;
            };

            struct FlowVert
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half2 mask : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            FlowVert FountainVertex(SourceVert v)
            {
                FlowVert o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.mask = v.mask;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 FountainFragment(FlowVert v) : SV_Target
            {
                // UV.v is baked linearly in falling *time*, not distance,
                // so the same reference speed accelerates down each ribbon.
                float t = _FlowTime;
                float2 uv = v.uv - float2(.0275*t, lerp(.61,.37,_Impact)*t);
                uv.x += .014*sin(v.uv.y*23. + v.uv.x*11. + .17*6.2831853*t);
                half3 film = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, uv).rgb;
                half3 eye = GetWorldSpaceNormalizeViewDir(v.positionWS);
                half facing = saturate(abs(dot(normalize(v.normalWS), eye)));
                half rim = (1.0h-facing)*(1.0h-facing);
                half feather = smoothstep(.012h,.21h,v.mask.x)*(1.0h-smoothstep(.79h,.988h,v.mask.x));
                half vertical = lerp(.69h,1.0h,smoothstep(.0h,.18h,v.mask.y))*
                                (1.0h-.55h*smoothstep(.87h,1.0h,v.mask.y));
                half surface = (.12h + .45h*film.r + .075h*rim) * feather * vertical;
                half wake = (.018h + .51h*smoothstep(.16h,.71h,film.b)) * feather;
                half reflectivity = .33h + .76h*film.g + .15h*rim;
                half wakeWhite = .45h + .61h*film.b;
                half opacity = lerp(surface, wake, _Impact);
                half3 paint = _Veil.rgb * lerp(reflectivity, wakeWhite, _Impact);
                // Premultiplied alpha lets fog affect the liquid but never
                // turns a fully transparent edge into a decal or glow.
                return half4(MixFog(paint, v.fog) * opacity, opacity);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

