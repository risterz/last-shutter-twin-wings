// Galeri Seri • after-hours terrazzo. Same opaque draw and ordinary
// URP light lists. The room capture is authored offline; no scene copies.
Shader "LastShutter/Closing Time Floor"
{
    Properties
    {
        [MainTexture] _BaseMap("Stone",2D)="white" {}
        [MainColor] _BaseColor("Stone colour",Color)=(1,1,1,1)
        [Normal] _BumpMap("Cut edges and aggregate · AG",2D)="bump" {}
        _BumpScale("Relief",Float)=1
        _MetallicGlossMap("Finish · RA",2D)="white" {}
        _Smoothness("Polish",Range(0,1))=1
        [HideInInspector] _SmoothnessTextureChannel("Channel",Float)=0
        [NoScaleOffset] _DeckLight("Bounce and contact",2D)="white" {}
        _DeckSpace("Ground scale and offset",Vector)=(1,1,0,0)
        [NoScaleOffset] _RoomLight("Closing time radiance",Cube)="black" {}
        _RoomOrigin("Capture location",Vector)=(0,1.9,0,1)
        _RoomMin("Room low",Vector)=(-6,0,-12,0)
        _RoomMax("Room high",Vector)=(6,4,12,0)
        [HideInInspector] _Cull("Cull",Float)=2
        [HideInInspector] _ZWrite("Depth",Float)=1
        [HideInInspector] _AlphaClip("Alpha clip",Float)=0
        [HideInInspector] _Cutoff("Cutoff",Float)=0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Concourse"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ConcourseVert
            #pragma fragment ConcourseFrag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_DeckLight); SAMPLER(sampler_DeckLight);
            TEXTURECUBE(_RoomLight); SAMPLER(sampler_RoomLight);
            half _CS_Brownout;
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale;
                half _Smoothness;
                float4 _RoomOrigin;
                float4 _RoomMin;
                float4 _RoomMax;
                float4 _DeckSpace;
            CBUFFER_END
            struct DeckVertex
            {
                float3 position : POSITION;
                float2 tex : TEXCOORD0;
            };
            struct DeckFrame
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 tile : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
            };
            DeckFrame ConcourseVert(DeckVertex v)
            {
                DeckFrame o;
                o.world=TransformObjectToWorld(v.position);
                o.pos=TransformWorldToHClip(o.world);
                o.tile=v.tex*_BaseMap_ST.xy+_BaseMap_ST.zw;
                o.uv=o.world.xz*_DeckSpace.xy+_DeckSpace.zw;
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }

            half3 DeckFixture(Light fixture,half3 n,half3 v,half3 stone,half a2,half visibility)
            {
                half3 l=fixture.direction;
                half nl=saturate(dot(n,l));
                half3 h=SafeNormalize(v+l);
                half nh=saturate(dot(n,h));
                half vh=saturate(dot(v,h));
                // Bounded GGX distribution for a finite opal panel instead
                // of a needle-sized hot pixel at the reflected centre.
                half d=1.0h+(a2-1.0h)*nh*nh;
                half fr=1.0h-vh;
                half f=.036h+.964h*fr*fr*fr*fr*fr;
                half spec=min(.68h,f*a2/max(.003h,4.0h*d*d));
                half3 energy=fixture.color*min(fixture.distanceAttenuation,8.0)*fixture.shadowAttenuation;
                return (stone*.916h+spec)*nl*energy*visibility;
            }

            half4 ConcourseFrag(DeckFrame i):SV_Target
            {
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.tile).rgb*_BaseColor.rgb;
                half2 relief=SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.tile).ag*2.0h-1.0h;
                half finish=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,i.tile).a;
                half4 field=SAMPLE_TEXTURE2D(_DeckLight,sampler_DeckLight,i.uv);
                half ao=field.a;
                half mainsFactor=1.0h-saturate(_CS_Brownout)*.86h;
                half polish=saturate(finish*_Smoothness);
                // All slabs use +X/+Z millwork, including the link to G04.
                half3 n=normalize(half3(relief.x*_BumpScale,1.0h,relief.y*_BumpScale));
                half3 v=GetWorldSpaceNormalizeViewDir(i.world);
                half nv=saturate(dot(n,v));
                half3 sky=clamp(SampleSH(n),half3(.025h,.026h,.030h),half3(.13h,.13h,.14h));
                half3 indirect=sky*ao+field.rgb*(.20h*mainsFactor);
                half3 color=albedo*indirect;
                half rough=clamp(1.0h-polish,.215h,.93h);
                half a2=max(.010h,rough*rough*rough*rough);
                half visibility=.29h+.71h*ao;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    int count=min(GetAdditionalLightsCount(),8);
                    for(int j=0;j<count;j++)
                    {
                        #if defined(_ADDITIONAL_LIGHT_SHADOWS) || defined(_LIGHT_COOKIES)
                            Light deckLamp=GetAdditionalLight(j,i.world,half4(1,1,1,1),true);
                        #else
                            Light deckLamp=GetAdditionalLight(j,i.world);
                        #endif
                        color+=DeckFixture(deckLamp,n,v,albedo,a2,visibility);
                    }
                #endif
                // Positive intersections only: eliminate black flashes when a
                // ray passes precisely parallel to the wall or a slab crosses
                // the transition between the atrium and the service passage.
                float3 ray=reflect(-v,n);
                float3 probePosition=clamp(i.world,_RoomMin.xyz+.02,_RoomMax.xyz-.02);
                float3 dist=lerp(probePosition-_RoomMin.xyz,_RoomMax.xyz-probePosition,step(0.0,ray))/max(abs(ray),.0001);
                float3 probeRay=probePosition-_RoomOrigin.xyz+ray*min(dist.x,min(dist.y,dist.z));
                half mip=clamp(rough*(1.70h-.70h*rough)*5.70h,1.7h,6.0h)*_RoomOrigin.w;
                half3 room=SAMPLE_TEXTURECUBE_LOD(_RoomLight,sampler_RoomLight,probeRay,mip).rgb;
                half grazing=1.0h-nv;
                half schlick=.037h+.63h*grazing*grazing*grazing*grazing*grazing;
                color+=room*(schlick*ao*polish*(.30h+.77h*mainsFactor));
                return half4(MixFog(color,i.fog),1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    Fallback "Universal Render Pipeline/Lit"
}

