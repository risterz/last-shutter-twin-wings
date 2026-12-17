Shader "LastShutter/Lift04/DirectionalSteelEcho"
{
    Properties
    {
        [NoScaleOffset] _Optics("Optical Capture", 2D) = "black" {}
        _Strength("Reflection Strength", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" }
        Pass
        {
            Name "Directional steel echo"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ColorMask RGB
            Cull Back
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Optics);
            SAMPLER(sampler_Optics);
            CBUFFER_START(UnityPerMaterial)
              half _Strength;
            CBUFFER_END
            struct In { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Out { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Out Vert(In input)
            {
                Out o;
                o.pos = TransformObjectToHClip(input.pos.xyz);
                o.uv = input.uv;
                return o;
            }
            half4 Frag(Out i) : SV_Target
            {
                float2 uv = i.uv;
                half fade = smoothstep(0, .095, uv.x) * smoothstep(0, .095, 1-uv.x)
                          * smoothstep(0, .085, uv.y) * smoothstep(0, .085, 1-uv.y);
                // Brushed steel smears less than one centimetre horizontally.
                half3 reflected = .62 * SAMPLE_TEXTURE2D(_Optics,sampler_Optics,uv).rgb;
                reflected += .19 * SAMPLE_TEXTURE2D(_Optics,sampler_Optics,uv+float2(.011,0)).rgb;
                reflected += .19 * SAMPLE_TEXTURE2D(_Optics,sampler_Optics,uv-float2(.011,0)).rgb;
                half grain = .91 + .09 * sin((uv.y * 183 + uv.x * 1.3) * 6.2831853);
                return half4(saturate(reflected) * half3(.85,.95,.98) * (fade * grain * _Strength),0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
