Shader "LastShutter/Guard Shaft"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Pass
        {
            Name "Dust in torchlight"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex BeamVert
            #pragma fragment BeamFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct BeamInput
            {
                float3 positionOS : POSITION;
                half2 uv : TEXCOORD0;
            };
            struct BeamOutput
            {
                float4 positionCS : SV_POSITION;
                half2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };
            BeamOutput BeamVert(BeamInput input)
            {
                BeamOutput o;
                o.positionWS = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = input.uv;
                return o;
            }
            half4 BeamFrag(BeamOutput input) : SV_Target
            {
                half distanceFade = 1.0h - smoothstep(.04h,.96h,input.uv.x);
                half nearFade = smoothstep(.18h,.93h,distance(_WorldSpaceCameraPos, input.positionWS));
                half haze = distanceFade * nearFade * input.uv.y * .018h;
                return half4(half3(1.0h,.91h,.72h) * haze, 0.0h);
            }
            ENDHLSL
        }
    }
}
