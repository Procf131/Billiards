// A target on a cushion: dark disc, ring, and one to three dots that tell the order. It ignores depth, because a
// cushion seen at an angle would cut through a picture that faces the camera.
Shader "Billiards/Cushion Mark"
{
    Properties
    {
        _Color ("Ring and dots", Color) = (1, 1, 1, 1)
        _Dots ("Number of dots", Range(1, 3)) = 1
        _Back ("Darkness of the disc", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Dots;
                half _Back;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 spot : TEXCOORD0; // -1..1
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.spot = input.uv * 2 - 1;
                return output;
            }

            // 1 inside of an edge, 0 outside, with a border one pixel wide.
            half Inside(float distance, float pixel)
            {
                return saturate(0.5 - distance / pixel);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radius = length(input.spot);
                float pixel = max(fwidth(input.spot.x), fwidth(input.spot.y));
                float halfWidth = max(0.05, pixel);
                half front = Inside(abs(radius - 1 + halfWidth + pixel) - halfWidth, pixel);

                for (int i = 0; i < 3; i++)
                {
                    float2 dot = float2((i - (_Dots - 1) * 0.5) * 0.52, 0);
                    if (i < _Dots) front = max(front, Inside(length(input.spot - dot) - 0.19, pixel));
                }

                front *= _Color.a;
                half back = Inside(radius - 1 + pixel, pixel) * _Back * (1 - front);
                half alpha = front + back;
                return half4(_Color.rgb * front / max(alpha, 0.001), alpha);
            }
            ENDHLSL
        }
    }
}
