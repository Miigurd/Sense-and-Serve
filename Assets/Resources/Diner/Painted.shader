Shader "SenseAndServe/Painted"
{
    Properties {
        _BaseMap("Palette", 2D) = "white" {}
        _Atlas("Use palette", Float) = 0
        _Clay("Clay preview", Float) = 0
        [HideInInspector] _Emission("Lamp glass", Vector) = (0,0,0,0)
        _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Emission;
                float _Atlas, _Clay, _Cull;
            CBUFFER_END
            struct App {float3 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0;};
            struct Vary {float4 clip:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; float4 color:COLOR; float2 uv:TEXCOORD2;};
            Vary vert(App i)
            {
                Vary o;
                o.world = TransformObjectToWorld(i.pos);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }
            half4 frag(Vary i):SV_Target
            {
                half3 n = normalize(i.normal);
                Light key = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 paint = i.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    paint = SRGBToLinear(paint);
                #endif
                paint = lerp(paint,SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb,_Atlas);
                paint = lerp(paint,half3(.65,.61,.55),_Clay);
                half direct = smoothstep(-.22,.94,dot(n,key.direction));
                half3 fill = lerp(half3(.22,.15,.14),half3(.53,.59,.68),saturate(.55+n.y*.45));
                half3 lit = fill + min(key.color,1.25)*(.56*direct)*lerp(.35,1.,key.shadowAttenuation);
                half spec = pow(saturate(dot(n,normalize(key.direction + GetWorldSpaceNormalizeViewDir(i.world)))),22);
                half3 result = paint*lit + spec*.047*key.shadowAttenuation;
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex,i.world);
                    half incidence = saturate(dot(n,lamp.direction));
                    result += paint * lamp.color * (incidence * lamp.distanceAttenuation);
                LIGHT_LOOP_END
                #endif
                return half4(result + _Emission.rgb,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
