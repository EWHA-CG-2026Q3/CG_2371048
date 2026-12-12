// [기말] 조명 셰이더 2: 도자기 (주전자, 찻잔)
// - 툰 확산광: Half-Lambert 값을 _Steps 단계로 끊어 명암을 층지게 표현
// - 딱 떨어지는 하이라이트: (N·H)가 기준을 넘으면 반짝임 (유약 느낌)
// - 림 라이트: 가장자리(N·V가 작은 곳)를 조명 색으로 밝혀 밤에 윤곽이 보이게
// - 야광등(추가 조명)은 단계 없이 부드럽게 더해 따뜻하게 비추도록
Shader "Final/CeramicToonRim"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.95, 0.95, 0.92, 1)
        _MainTex ("Base Map", 2D) = "white" {}
        _Steps ("Toon Steps", Range(1, 8)) = 3
        _ShadowColor ("Shadow Color", Color) = (0.35, 0.38, 0.5, 1)
        _SpecTint ("Highlight Color", Color) = (1, 1, 1, 1)
        _SpecSize ("Highlight Size", Range(0, 0.2)) = 0.03
        _RimColor ("Rim Color", Color) = (1, 0.85, 0.6, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.8
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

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
                float _Steps;
                float4 _ShadowColor;
                float4 _SpecTint;
                float _SpecSize;
                float4 _RimColor;
                float _RimPower;
                float _RimStrength;
            CBUFFER_END

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.fogFactor = ComputeFogFactor(p.positionCS.z);
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).rgb * _BaseColor.rgb;

                // 주 조명 (달빛): 툰 단계
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                float3 L = mainLight.direction;
                float halfLambert = dot(N, L) * 0.5 + 0.5;
                float lit = halfLambert * mainLight.shadowAttenuation;
                float steps = max(1.0, round(_Steps));
                float band = floor(lit * steps) / steps;          // 단계 수를 계산으로 정함
                float3 diffuse = lerp(_ShadowColor.rgb, 1.0, band) * albedo * mainLight.color;

                float3 H = normalize(L + V);
                float spec = step(1.0 - _SpecSize, saturate(dot(N, H))) * mainLight.shadowAttenuation;
                float3 color = diffuse + _SpecTint.rgb * spec * mainLight.color;

                float3 lightSum = mainLight.color * mainLight.shadowAttenuation;

                // 추가 조명 (야광등): 부드러운 Lambert로 따뜻하게
                #if defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                    float atten = light.distanceAttenuation * light.shadowAttenuation;
                    color += albedo * light.color * atten * saturate(dot(N, light.direction));
                    lightSum += light.color * atten;
                LIGHT_LOOP_END
                #endif

                // 림 라이트: 가장자리를, 닿는 빛의 양만큼 밝힘
                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower) * _RimStrength;
                color += _RimColor.rgb * rim * saturate(lightSum);

                // 환경광 조금
                color += albedo * SampleSH(N) * 0.3;

                color = MixFog(color, IN.fogFactor);
                return float4(color, 1);
            }
            ENDHLSL
        }

        // 그림자, 깊이(데칼·피사계 심도용)는 URP Lit의 패스를 그대로 사용
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
    FallBack Off
}
