Shader "EchoAfterlight/Reflective Water 2D"
{
    Properties
    {
        _WaterTint("Water Tint", Color) = (0.08, 0.14, 0.22, 1)
        _ReflectionTint("Reflection Tint", Color) = (0.88, 0.78, 1, 1)
        _Opacity("Water Opacity", Range(0, 1)) = 0.82
        _ReflectionIntensity("Reflection Strength", Range(0, 1)) = 0.68
        _WaveAmplitude("Wave Height", Range(0, 0.3)) = 0.08
        _WaveScale("Primary Frequency", Range(0.1, 12)) = 1.35
        _WaveSpeed("Primary Speed", Range(-2, 2)) = 0.32
        _SecondaryWaveStrength("Secondary Strength", Range(0, 1)) = 0.38
        _SecondaryWaveScale("Secondary Frequency", Range(0.1, 12)) = 2.15
        _SecondaryWaveSpeed("Secondary Speed", Range(-2, 2)) = -0.21
        _ReflectionDistortion("Reflection Distortion", Range(0, 0.03)) = 0.009
        _DistortionDepth("Distortion Depth", Range(0.05, 4)) = 0.9
        _SurfaceShimmerStrength("Surface Shimmer Strength", Range(0, 0.25)) = 0.05
        _SurfaceShimmerSpeed("Surface Shimmer Speed", Range(-2, 2)) = 0.1
        _DepthFade("Depth Fade", Range(0.05, 4)) = 1.35
        _SurfaceSoftness("Surface Softness", Range(0.001, 0.2)) = 0.035
        _BlurStrength("Blur Strength", Range(0, 2)) = 0.7
        [HideInInspector] _ReflectionAvailable("Reflection Available", Float) = 0
        [HideInInspector] _ReflectionDebugView("Reflection Debug View", Float) = 0
        [HideInInspector] _VisibleDepth("Visible Depth", Float) = 4
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Reflective Water 2D"
            Tags { "LightMode" = "Universal2D" }

            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ReflectionTexture);
            SAMPLER(sampler_ReflectionTexture);
            float4 _ReflectionTextureMetrics;
            float4x4 _ReflectionWorldToClip;

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterTint;
                half4 _ReflectionTint;
                half _Opacity;
                half _ReflectionIntensity;
                float _WaveAmplitude;
                float _WaveScale;
                float _WaveSpeed;
                half _SecondaryWaveStrength;
                float _SecondaryWaveScale;
                float _SecondaryWaveSpeed;
                float _ReflectionDistortion;
                float _DistortionDepth;
                float _VisibleDepth;
                half _SurfaceShimmerStrength;
                float _SurfaceShimmerSpeed;
                half _DepthFade;
                half _SurfaceSoftness;
                half _BlurStrength;
                float _ReflectionPlaneWorldY;
                half _ReflectionAvailable;
                half _ReflectionDebugView;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.uv = input.uv;
                return output;
            }

            half4 SampleSoftReflection(float2 uv)
            {
                float2 texel = _ReflectionTextureMetrics.xy * _BlurStrength;
                half4 center = SAMPLE_TEXTURE2D(_ReflectionTexture, sampler_ReflectionTexture, uv) * 0.4h;
                half4 horizontal =
                    SAMPLE_TEXTURE2D(_ReflectionTexture, sampler_ReflectionTexture, uv + float2(texel.x, 0))
                    + SAMPLE_TEXTURE2D(_ReflectionTexture, sampler_ReflectionTexture, uv - float2(texel.x, 0));
                half4 vertical =
                    SAMPLE_TEXTURE2D(_ReflectionTexture, sampler_ReflectionTexture, uv + float2(0, texel.y))
                    + SAMPLE_TEXTURE2D(_ReflectionTexture, sampler_ReflectionTexture, uv - float2(0, texel.y));
                return center + (horizontal + vertical) * 0.15h;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float animationTime = _Time.y;
                float primaryPhase = input.positionWS.x * _WaveScale
                    + animationTime * _WaveSpeed;
                float secondaryPhase = input.positionWS.x * _SecondaryWaveScale
                    + animationTime * _SecondaryWaveSpeed
                    + 2.1;
                float combinedWave = (
                    sin(primaryPhase)
                    + sin(secondaryPhase) * _SecondaryWaveStrength)
                    / max(1.0 + _SecondaryWaveStrength, 0.001);

                // The sprite has transparent headroom above the calm plane. This mask
                // creates a real animated silhouette without moving physics or colliders.
                float animatedSurfaceY = _ReflectionPlaneWorldY + combinedWave * _WaveAmplitude;
                float surfaceDepthWorld = animatedSurfaceY - input.positionWS.y;
                float depth = saturate(max(surfaceDepthWorld, 0.0) / max(_VisibleDepth, 0.0001));
                half surfaceMask = smoothstep(-_SurfaceSoftness, _SurfaceSoftness, surfaceDepthWorld);

                float3 reflectedWorld = input.positionWS;
                reflectedWorld.y = 2.0 * _ReflectionPlaneWorldY - input.positionWS.y;
                float4 reflectionClip = mul(_ReflectionWorldToClip, float4(reflectedWorld, 1.0));
                float inverseW = rcp(max(abs(reflectionClip.w), 0.00001));
                float2 reflectionUv = reflectionClip.xy * inverseW * 0.5 + 0.5;

                float surfaceProximity = 1.0 - saturate(max(surfaceDepthWorld, 0.0) / max(_DistortionDepth, 0.0001));
                surfaceProximity *= surfaceProximity;
                float distortionWave = combinedWave
                    + sin(primaryPhase * 0.41 + secondaryPhase * 0.23) * 0.22;
                reflectionUv.x += distortionWave
                    * _ReflectionDistortion
                    * surfaceProximity;
                reflectionUv.y += sin(secondaryPhase * 0.57 + primaryPhase * 0.18)
                    * _ReflectionDistortion
                    * 0.18
                    * surfaceProximity;

                half validReflection = step(0.0, reflectionUv.x)
                    * step(reflectionUv.x, 1.0)
                    * step(0.0, reflectionUv.y)
                    * step(reflectionUv.y, 1.0)
                    * step(0.00001, reflectionClip.w)
                    * step(_ReflectionPlaneWorldY, reflectedWorld.y)
                    * _ReflectionAvailable;

                reflectionUv = saturate(reflectionUv);

                half4 reflectionSample = SampleSoftReflection(reflectionUv);
                validReflection *= reflectionSample.a;

                if (_ReflectionDebugView > 1.5h)
                {
                    half edge = 1.0h - step(0.012h, min(
                        min(reflectionUv.x, 1.0h - reflectionUv.x),
                        min(reflectionUv.y, 1.0h - reflectionUv.y)));
                    half3 diagnostic = lerp(reflectionSample.rgb, half3(1.0h, 0.1h, 0.1h), edge);
                    diagnostic = lerp(half3(1.0h, 0.0h, 1.0h), diagnostic, validReflection);
                    return half4(diagnostic, 1.0h);
                }

                if (_ReflectionDebugView > 0.5h)
                {
                    half4 rawCapture = SAMPLE_TEXTURE2D(
                        _ReflectionTexture,
                        sampler_ReflectionTexture,
                        input.uv);
                    half checker = fmod(floor(input.uv.x * 16.0h) + floor(input.uv.y * 8.0h), 2.0h);
                    half3 checkerColor = lerp(half3(0.08h, 0.08h, 0.08h), half3(0.18h, 0.18h, 0.18h), checker);
                    return half4(lerp(checkerColor, rawCapture.rgb, rawCapture.a), 1.0h);
                }

                half3 reflected = reflectionSample.rgb * _ReflectionTint.rgb;
                half reflectionFade = pow(saturate(1.0h - depth), _DepthFade);
                half reflectionWeight = _ReflectionIntensity * reflectionFade * validReflection;

                half depthTint = lerp(0.28h, 0.72h, depth);
                half3 water = _WaterTint.rgb * lerp(0.72h, 1.08h, depth);
                half3 tintedReflection = lerp(reflected, water, depthTint);
                half3 color = lerp(water, tintedReflection, reflectionWeight);

                half surfaceBand = 1.0h - smoothstep(
                    0.0h,
                    max(_SurfaceSoftness * 3.0h, 0.001h),
                    (half)max(surfaceDepthWorld, 0.0));
                color += _ReflectionTint.rgb * surfaceBand * 0.08h;

                float shimmerPhase = input.positionWS.x * (_WaveScale * 0.68)
                    - animationTime * _SurfaceShimmerSpeed;
                half shimmerPattern = 0.5h + 0.5h * sin(shimmerPhase);
                shimmerPattern *= 0.72h + 0.28h * sin(shimmerPhase * 1.91h + 1.4h);
                half shimmer = smoothstep(0.48h, 0.9h, shimmerPattern)
                    * surfaceBand
                    * _SurfaceShimmerStrength;
                half shimmerHue = 0.5h + 0.5h * sin(shimmerPhase * 0.37h + 0.8h);
                half3 shimmerColor = lerp(
                    half3(0.38h, 0.50h, 0.68h),
                    half3(0.78h, 0.47h, 0.68h),
                    shimmerHue);
                color += shimmerColor * shimmer;

                half alpha = saturate(_Opacity * lerp(0.92h, 1.0h, depth) * surfaceMask);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
