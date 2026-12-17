Shader "LastShutter/Guard ground contact"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-2" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend Zero OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual
            Offset -1,-1
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ContactVert
            #pragma fragment ContactFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct FootIn { float3 p : POSITION; half2 uv : TEXCOORD0; };
            struct FootOut { float4 p : SV_POSITION; half2 uv : TEXCOORD0; };
            FootOut ContactVert(FootIn v)
            {
                FootOut o;
                o.p=TransformObjectToHClip(v.p);
                o.uv=v.uv;
                return o;
            }
            half4 ContactFrag(FootOut i) : SV_Target
            {
                half d=saturate(1.0h-dot(i.uv,i.uv));
                return half4(0,0,0,.39h*d*d);
            }
            ENDHLSL
        }
    }
}
