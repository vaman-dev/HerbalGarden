Shader "HerbalGarden/URP/Herbal Mixture Liquid"
{
    Properties
    {
        _MainTex ("Liquid Texture", 2D) = "white" {}
        _FillAmount ("Fill Amount", Range(0, 1)) = 0.62
        _MinFillHeight ("Vessel Minimum Y", Float) = -0.11
        _MaxFillHeight ("Vessel Maximum Y", Float) = 0.11
        _RimClearance ("Keep Below Rim", Range(0.001, 0.05)) = 0.012

        [Header(Color)]
        _LiquidColor ("Liquid Base Color", Color) = (0.30, 1.0, 0.62, 0.88)
        _TopColor ("Surface Color", Color) = (0.30, 1.0, 0.62, 0.90)
        _FoamColor ("Meniscus Highlight", Color) = (0.72, 0.96, 0.91, 0.90)
        _Opacity ("Opacity", Range(0.1, 1.0)) = 0.88
        _Smoothness ("Surface Smoothness", Range(0.05, 1.0)) = 0.82
        _FresnelStrength ("Fresnel Strength", Range(0, 1)) = 0.16
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.0

        [Header(Idle Sine Waves)]
        _WaveAmplitude ("Idle Wave Height", Range(0, 0.01)) = 0.0018
        _WaveFrequency ("Wave Frequency", Range(1, 50)) = 22
        _WaveSpeed ("Wave Speed", Range(0, 8)) = 1.8

        [Header(Handling Disturbance)]
        _Slosh ("Local X/Z Slosh Slope", Vector) = (0, 0, 0, 0)
        _MotionStrength ("Handling Motion (0-1)", Range(0, 1)) = 0
        _SloshWaveAmplitude ("Motion Wave Height", Range(0, 0.02)) = 0.006
        _SloshWaveFrequency ("Motion Wave Frequency", Range(1, 60)) = 27
        _SloshWaveSpeed ("Motion Wave Speed", Range(0, 12)) = 3.2
        _MaxSloshSlope ("Maximum Slosh Slope", Range(0.05, 0.5)) = 0.35
        _MeniscusWidth ("Meniscus Width", Range(0.001, 0.02)) = 0.006
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        // Keep one identical UnityPerMaterial layout for both passes (SRP Batcher).
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _LiquidColor;
            float4 _TopColor;
            float4 _FoamColor;
            float4 _Slosh;
            float _FillAmount;
            float _MinFillHeight;
            float _MaxFillHeight;
            float _RimClearance;
            float _Opacity;
            float _Smoothness;
            float _FresnelStrength;
            float _FresnelPower;
            float _WaveAmplitude;
            float _WaveFrequency;
            float _WaveSpeed;
            float _MotionStrength;
            float _SloshWaveAmplitude;
            float _SloshWaveFrequency;
            float _SloshWaveSpeed;
            float _MaxSloshSlope;
            float _MeniscusWidth;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionHCS : SV_POSITION;
            float3 positionOS : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float3 normalWS : TEXCOORD2;
            float2 uv : TEXCOORD3;
            float fogFactor : TEXCOORD4;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings Vert(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

            VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionHCS = positions.positionCS;
            output.positionWS = positions.positionWS;
            output.positionOS = input.positionOS.xyz;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.uv = TRANSFORM_TEX(input.uv, _MainTex);
            output.fogFactor = ComputeFogFactor(positions.positionCS.z);
            return output;
        }

        // Analytic height and normal for subtle idle ripples plus hand-motion slosh.
        float SurfaceHeight(float2 xz, out float2 gradient)
        {
            float motion = saturate(_MotionStrength);
            float2 slope = clamp(_Slosh.xy, -_MaxSloshSlope, _MaxSloshSlope);
            float t = _Time.y;

            float phaseA = dot(xz, float2(0.82, 0.57)) * _WaveFrequency + t * _WaveSpeed;
            float phaseB = dot(xz, float2(-0.43, 0.90)) * (_WaveFrequency * 1.37) - t * (_WaveSpeed * 1.19);
            float sineA = sin(phaseA);
            float sineB = sin(phaseB);
            float idleAmplitude = _WaveAmplitude;

            float phaseMotion = dot(xz, float2(0.67, -0.74)) * _SloshWaveFrequency - t * _SloshWaveSpeed;
            float motionWave = sin(phaseMotion) + 0.35 * sin(phaseMotion * 1.73 + 1.1);
            float wave = (sineA * 0.58 + sineB * 0.42) * idleAmplitude
                       + motionWave * (_SloshWaveAmplitude * motion);

            float dA = cos(phaseA) * idleAmplitude;
            float dB = cos(phaseB) * idleAmplitude * 1.37;
            gradient = float2(
                slope.x + dA * 0.58 * _WaveFrequency * 0.82 + dB * 0.42 * -0.43 * _WaveFrequency,
                slope.y + dA * 0.58 * _WaveFrequency * 0.57 + dB * 0.42 * 0.90 * _WaveFrequency);

            float motionGradient = cos(phaseMotion) + 0.35 * 1.73 * cos(phaseMotion * 1.73 + 1.1);
            gradient += float2(0.67, -0.74) * (motionGradient * _SloshWaveFrequency * _SloshWaveAmplitude * motion);

            float fillY = lerp(_MinFillHeight, _MaxFillHeight, saturate(_FillAmount));
            float unconstrainedHeight = fillY + dot(xz, slope) + wave;
            float safeMaximum = max(_MinFillHeight + 0.001, _MaxFillHeight - max(_RimClearance, 0.001));
            float surfaceY = clamp(unconstrainedHeight, _MinFillHeight + 0.001, safeMaximum);

            // Flatten the analytic normal where the rim clamp engages.
            if (surfaceY != unconstrainedHeight)
                gradient = 0;
            return surfaceY;
        }

        half3 ShadeLiquid(half3 albedo, half3 normalWS, half3 viewDirWS)
        {
            Light light = GetMainLight();
            half nDotL = saturate(dot(normalWS, light.direction));
            half3 ambient = SampleSH(normalWS);
            half3 diffuse = albedo * (0.58h + ambient * 0.42h + light.color * nDotL * 0.25h);

            half3 halfVector = SafeNormalize((half3)light.direction + viewDirWS);
            half specularPower = exp2(2.0h + _Smoothness * 8.0h);
            half specular = pow(saturate(dot(normalWS, halfVector)), specularPower) * _Smoothness * 0.32h;
            return diffuse + light.color * specular;
        }
        ENDHLSL

        // Back faces provide a clean inner liquid surface silhouette within the closed fluid mesh.
        Pass
        {
            Name "LiquidSurface"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragSurface
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            half4 FragSurface(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 gradient;
                float surfaceY = SurfaceHeight(input.positionOS.xz, gradient);
                float distanceToSurface = surfaceY - input.positionOS.y;
                clip(distanceToSurface);

                half3 localNormal = SafeNormalize(half3(-gradient.x, 1.0, -gradient.y));
                half3 normalWS = SafeNormalize(TransformObjectToWorldDir(localNormal));
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 color = _TopColor * texel;
                color.rgb = ShadeLiquid(color.rgb, normalWS, viewDirWS);

                half meniscus = 1.0h - smoothstep(0.0h, max((half)_MeniscusWidth, 0.0001h), abs((half)distanceToSurface));
                color.rgb = lerp(color.rgb, _FoamColor.rgb, meniscus * 0.18h);
                color.a *= saturate(_Opacity);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }

        // Front-facing surfaces are clipped to the same bounded free-surface plane.
        Pass
        {
            Name "LiquidVolume"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragVolume
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            half4 FragVolume(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 gradient;
                float surfaceY = SurfaceHeight(input.positionOS.xz, gradient);
                float distanceToSurface = surfaceY - input.positionOS.y;
                clip(distanceToSurface);

                half3 normalWS = SafeNormalize(input.normalWS);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 color = _LiquidColor * texel;
                color.rgb = ShadeLiquid(color.rgb, normalWS, viewDirWS);

                half3 viewNormal = SafeNormalize(viewDirWS);
                half fresnel = pow(1.0h - saturate(dot(normalWS, viewNormal)), _FresnelPower) * _FresnelStrength;
                color.rgb += color.rgb * fresnel;

                half meniscus = 1.0h - smoothstep(0.0h, max((half)_MeniscusWidth, 0.0001h), abs((half)distanceToSurface));
                color.rgb = lerp(color.rgb, _FoamColor.rgb, meniscus * 0.22h);
                color.a *= saturate(_Opacity);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }
    }
    FallBack Off
}