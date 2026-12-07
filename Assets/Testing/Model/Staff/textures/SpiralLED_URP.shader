Shader "Staff/Spiral LED (URP)"
{
    Properties
    {
        [HDR] _CoreColor ("Center Color", Color) = (1, 0.72, 0.85, 1)
        [HDR] _EdgeColor ("Edge Color", Color) = (0.58, 0.025, 0.20, 1)
        _CoreIntensity ("Center HDR Intensity", Range(0, 6)) = 1.85
        _EdgeIntensity ("Edge HDR Intensity", Range(0, 6)) = 0.85
        _EmissionStrength ("Overall Emission", Range(0, 4)) = 1
        _CoreWidth ("Center Glow Width", Range(0.05, 1)) = 0.82
        _GradientHardness ("Gradient Hardness", Range(0.25, 5)) = 1.25
        _HDRLimit ("HDR Peak Limit", Range(0.5, 8)) = 2.5

        [Toggle] _FlowEnabled ("Enable Energy Flow", Float) = 0
        _FlowSpeed ("Flow Speed (Loops per Second)", Range(-2, 2)) = 0.35
        _FlowWidth ("Flow Width (Fraction of Strip)", Range(0.01, 0.5)) = 0.14
        _FlowIntensity ("Additional Flow Intensity", Range(0, 4)) = 0.85
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "SpiralLED"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SpiralVertex
            #pragma fragment SpiralFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _EdgeColor;
                float _CoreIntensity;
                float _EdgeIntensity;
                float _EmissionStrength;
                float _CoreWidth;
                float _GradientHardness;
                float _HDRLimit;
                float _FlowEnabled;
                float _FlowSpeed;
                float _FlowWidth;
                float _FlowIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings SpiralVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 SpiralFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float fromCenter = abs(saturate(input.uv.y) * 2.0 - 1.0);
                float profile = 1.0 - smoothstep(0.0, max(_CoreWidth, 0.001), fromCenter);
                float core = pow(profile, max(_GradientHardness, 0.001));

                float3 coreColor = _CoreColor.rgb * _CoreIntensity;
                float3 edgeColor = _EdgeColor.rgb * _EdgeIntensity;
                float3 emission = lerp(edgeColor, coreColor, core) * _EmissionStrength;

                if (_FlowEnabled > 0.5)
                {
                    float phase = frac(_Time.y * _FlowSpeed);
                    float distanceToPulse = abs(frac(input.uv.x - phase + 0.5) - 0.5);
                    float pulse = 1.0 - smoothstep(0.0, max(_FlowWidth * 0.5, 0.001), distanceToPulse);
                    emission += _CoreColor.rgb * (pulse * core * _FlowIntensity);
                }

                // Limit peak RGB together so extreme settings retain their hue.
                float peak = max(emission.r, max(emission.g, emission.b));
                emission *= min(1.0, _HDRLimit / max(peak, 0.0001));
                return half4(emission, 1.0);
            }
            ENDHLSL
        }
    }
}
