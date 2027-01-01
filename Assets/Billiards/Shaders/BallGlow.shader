// A thin see-through skin around a ball that glows at the edge. Marks the special balls of wild matches without
// covering colour and number. The colour comes per ball from WildBallLook.
Shader "Billiards/Ball Glow"
{
    Properties
    {
        _Color ("Colour, alpha = strength at the edge", Color) = (1, 1, 1, 1)
        _Power ("How close to the edge the glow stays", Range(0.5, 8)) = 2.2
        _Fill ("Share of the glow in the middle", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Power;
                half _Fill;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.view = GetWorldSpaceViewDir(world);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half facing = saturate(dot(normalize(input.normal), normalize(input.view)));
                half edge = pow(1 - facing, _Power);
                return half4(_Color.rgb, _Color.a * saturate(_Fill + (1 - _Fill) * edge));
            }
            ENDHLSL
        }
    }
}
