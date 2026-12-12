// [기말] 조명 셰이더 1: 흐르는 액체 (연못, 폭포, 차 물줄기)
// - Normal Map 두 장을 서로 다른 방향/속도로 흘려 합쳐 물결을 만든다
// - Blinn-Phong: 주 조명(달빛) + 추가 조명(야광등)마다 확산광과 반사광을 직접 계산
// - 프레넬: 비스듬히 볼수록 주변 반사(Reflection Probe)가 강해지고 덜 투명해진다
Shader "Final/FlowingLiquid"
{
    Properties
    {
        _BaseColor ("Color (A = 투명도)", Color) = (0.18, 0.35, 0.45, 0.7)
        _MainTex ("Base Map", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 0.6
        _FlowDir ("Flow Direction (xy)", Vector) = (0, 1, 0, 0)
        _FlowSpeed ("Flow Speed", Float) = 0.15
        _SpecTint ("Specular Color", Color) = (1, 1, 1, 1)
        _Shininess ("Shininess", Range(4, 512)) = 128
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 4
        _ReflectStrength ("Reflection Strength", Range(0, 1)) = 0.6
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (폭포는 Off)", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _MainTex_ST;
                float4 _BumpMap_ST;
                float _BumpScale;
                float4 _FlowDir;
                float _FlowSpeed;
                float4 _SpecTint;
                float _Shininess;
                float _FresnelPower;
                float _ReflectStrength;
            CBUFFER_END

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float4 tangentWS  : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.normalWS = n.normalWS;
                OUT.tangentWS = float4(n.tangentWS, IN.tangentOS.w * GetOddNegativeScale());
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.fogFactor = ComputeFogFactor(p.positionCS.z);
                return OUT;
            }

            // Blinn-Phong: 확산 = N·L, 반사 = (N·H)^shininess
            float3 ShadeBlinnPhong(Light light, float3 N, float3 V, float3 albedo)
            {
                float atten = light.distanceAttenuation * light.shadowAttenuation;
                float3 L = light.direction;
                float3 H = normalize(L + V);
                float ndl = saturate(dot(N, L));
                float spec = pow(saturate(dot(N, H)), _Shininess) * step(0.0, dot(N, L));
                return light.color * atten * (albedo * ndl + _SpecTint.rgb * spec);
            }

            float4 frag(Varyings IN) : SV_Target
            {
                // 두 방향으로 흐르는 물결 (서로 다른 방향, 속도, 크기)
                float t = _Time.y * _FlowSpeed;
                float2 dir = normalize(_FlowDir.xy + float2(1e-5, 0));
                float2 side = float2(-dir.y, dir.x);
                float2 uvA = IN.uv + dir * t;
                float2 uvB = IN.uv * 1.37 + dir * t * 0.6 + side * t * 0.35;

                float3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvA), _BumpScale);
                float3 nB = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvB), _BumpScale);
                float3 nTS = normalize(float3(nA.xy + nB.xy, nA.z * nB.z));

                float3 bitangent = IN.tangentWS.w * cross(IN.normalWS, IN.tangentWS.xyz);
                float3 N = normalize(TransformTangentToWorld(nTS, half3x3(IN.tangentWS.xyz, bitangent, IN.normalWS)));
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvA) * _BaseColor;

                // 환경광
                float3 color = albedo.rgb * SampleSH(N);

                // 주 조명 (달빛)
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                color += ShadeBlinnPhong(mainLight, N, V, albedo.rgb);

                // 추가 조명 (야광등 Point Light)
                #if defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                    color += ShadeBlinnPhong(light, N, V, albedo.rgb);
                LIGHT_LOOP_END
                #endif

                // 프레넬 반사: 비스듬히 볼수록 주변(Reflection Probe/하늘)이 더 비침
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                float3 refl = GlossyEnvironmentReflection(reflect(-V, N), 0.05, 1.0);
                color += refl * fresnel * _ReflectStrength;
                float alpha = saturate(albedo.a + fresnel * (1.0 - albedo.a));

                color = MixFog(color, IN.fogFactor);
                return float4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
