// Humid KL night, beyond the interior's 44 m distance-fog envelope.
// The existing 75 m room-external dome still owns depth and culling.
Shader "LastShutter/Closing Time Sky"
{
    Properties
    {
        [NoScaleOffset] _EmissionMap("Monsoon air",2D)="black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+30" }
        Pass
        {
            Name "Equatorial sky"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZTest LEqual
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex AirVert
            #pragma fragment AirFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            struct SkyVertex { float3 p : POSITION; float2 uv : TEXCOORD0; };
            struct SkyFrame { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            SkyFrame AirVert(SkyVertex v)
            {
                SkyFrame o;
                o.p=TransformWorldToHClip(TransformObjectToWorld(v.p));
                o.uv=v.uv;
                return o;
            }
            half4 AirFrag(SkyFrame i):SV_Target
            {
                half3 sky=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv).rgb;
                return half4(sky,1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

