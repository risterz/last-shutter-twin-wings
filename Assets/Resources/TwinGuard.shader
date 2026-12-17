Shader "LastShutter/Shift Guard"
{
    Properties
    {
        [MainTexture] _MainTex ("Uniform and face • sRGB", 2D) = "white" {}
        _RoleColor ("Reflective identification tape", Color) = (1,.815,.159,1)
        _GuardNumber ("Duty number", Float) = 1
        _LensOn ("Torch glass", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            half4 _RoleColor;
            half _GuardNumber;
            half _LensOn;
        CBUFFER_END

        // 0 textile/metal, 1 team tape, 2 retroreflector, 3 lens, 4 skin,
        // 5/6 optional role-specific lettering. The masks are face-constant.
        half LabelVisible(half tag)
        {
            return tag < 4.5h ? 1.0h : .5h - abs(tag - 4.0h - _GuardNumber);
        }
        struct PatrolVertex
        {
            float3 p : POSITION;
            float3 n : NORMAL;
            half4 tint : COLOR;
            float2 uv : TEXCOORD0;
            half4 surface : TEXCOORD1;
        };
        ENDHLSL

        Pass
        {
            Name "Night patrol"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PatrolVert
            #pragma fragment PatrolFrag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS

            struct PatrolFrame
            {
                float4 p : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 n : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 surface : TEXCOORD3;
                half4 tintFog : TEXCOORD4;
            };

            PatrolFrame PatrolVert(PatrolVertex v)
            {
                PatrolFrame o;
                o.world=TransformObjectToWorld(v.p);
                o.p=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.n);
                o.uv=v.uv;
                o.surface=v.surface;
                half3 tint=v.tint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    tint=SRGBToLinear(tint);
                #endif
                o.tintFog=half4(tint,ComputeFogFactor(o.p.z));
                return o;
            }

            // Compact GGX lobe with Schlick Fresnel and a softer terminator on
            // exposed skin. Clamp the lighting incident on the guard, not the
            // albedo texture, to preserve facial detail in the player's beam.
            half3 IlluminateGuard(Light lamp, half3 n, half3 v, half3 albedo, half4 m)
            {
                half3 l=lamp.direction;
                half nl=dot(n,l);
                half soft=m.w*.135h;
                half wrapped=saturate((nl+soft)/(1.0h+soft));
                half3 h=SafeNormalize(v+l);
                half nh=saturate(dot(n,h)), nv=saturate(dot(n,v)), vh=saturate(dot(v,h));
                half a=m.x*m.x;
                half a2=a*a;
                half d=(nh*a2-nh)*nh+1.0h;
                half dist=a2/max(.002h,3.14159h*d*d);
                half k=.125h*(m.x+1.0h)*(m.x+1.0h);
                half gv=nv*(1.0h-k)+k;
                half gl=saturate(nl)*(1.0h-k)+k;
                half3 f0=lerp(half3(.034h,.034h,.034h),albedo,m.y);
                half rim=1.0h-vh;
                half3 f=f0+(1.0h-f0)*rim*rim*rim*rim*rim;
                half3 direct=albedo*(1.0h-m.y)*wrapped*(1.0h-f)*.54h;
                half3 spec=f*(min(8.0h,dist/max(.002h,4.0h*gv*gl))*saturate(nl));
                // The player lights share a small WebGL shadow atlas. A
                // face can span only a few shadow texels, producing hard bars
                // across the mouth or eyes. Preserve normal-based shaping on
                // skin, and leave clothing and the actual caster unchanged.
                half visibility=lerp(lamp.shadowAttenuation,1.0h,.98h*m.w);
                half3 energy=lamp.color*min(lamp.distanceAttenuation,12.0)*visibility;
                energy=energy/(1.0h+.33h*energy);
                return energy*(direct+spec);
            }

            half4 PatrolFrag(PatrolFrame pixel) : SV_Target
            {
                half tag=pixel.surface.w;
                clip(LabelVisible(tag));
                half role=1.0h-step(.5h,abs(tag-1.0h));
                half tape=1.0h-step(.5h,abs(tag-2.0h));
                half glass=1.0h-step(.5h,abs(tag-3.0h));
                half skin=1.0h-step(.5h,abs(tag-4.0h));
                half3 n=normalize(pixel.n);
                half3 v=GetWorldSpaceNormalizeViewDir(pixel.world);
                half facing=saturate(dot(n,v));
                half3 sampleColor=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,pixel.uv).rgb;
                half3 baseColor=pixel.tintFog.rgb*lerp(half3(1,1,1),sampleColor,pixel.surface.z);
                baseColor*=lerp(half3(1,1,1),_RoleColor.rgb,role);
                half4 surface=half4(clamp(pixel.surface.x,.24h,.97h),pixel.surface.y,0.0h,skin);
                half sky=saturate(n.y*.5h+.5h);
                half3 bounce=lerp(half3(.17h,.156h,.146h),half3(.33h,.33h,.34h),sky);
                half3 indirect=max(bounce,SampleSH(n));
                half3 color=baseColor*(indirect+skin*.047h);
                Light key=GetMainLight();
                color+=IlluminateGuard(key,n,v,baseColor,surface);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    int count=min(GetAdditionalLightsCount(),6);
                    for (int i=0;i<count;i++)
                    {
                        #if defined(_ADDITIONAL_LIGHT_SHADOWS)
                            Light fixture=GetAdditionalLight(i,pixel.world,half4(1,1,1,1),true);
                        #else
                            Light fixture=GetAdditionalLight(i,pixel.world);
                        #endif
                        color+=IlluminateGuard(fixture,n,v,baseColor,surface);
                    }
                #endif
                half sheen=(1.0h-facing)*(1.0h-facing);
                color+=half3(.021h,.026h,.032h)*sheen*(.5h+sky);
                color+=baseColor*(role*.26h+tape*.45h)*(.5h+.50h*facing);
                color+=glass*_LensOn*half3(2.2h,1.95h,1.43h)*(.35h+.65h*facing);
                return half4(MixFog(color,pixel.tintFog.a),1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Patrol shadow"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowHead
            #pragma fragment ShadowClip
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightPosition;
            float3 _LightDirection;
            struct ShadeFrame { float4 clipPosition : SV_POSITION; half tag : TEXCOORD0; };
            ShadeFrame ShadowHead(PatrolVertex vertex)
            {
                ShadeFrame shade;
                float3 at=TransformObjectToWorld(vertex.p);
                float3 n=TransformObjectToWorldNormal(vertex.n);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 dir=normalize(_LightPosition-at);
                #else
                    float3 dir=_LightDirection;
                #endif
                float3 offset=ApplyShadowBias(at,n,dir);
                shade.clipPosition=ApplyShadowClamping(TransformWorldToHClip(offset));
                shade.tag=vertex.surface.w;
                return shade;
            }
            half4 ShadowClip(ShadeFrame surface) : SV_Target
            {
                clip(LabelVisible(surface.tag));
                return 0;
            }
            ENDHLSL
        }
    }
}
