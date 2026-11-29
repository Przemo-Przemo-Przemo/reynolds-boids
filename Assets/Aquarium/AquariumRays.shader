// Promienie światła w wodzie: addytywny pas, jasny przy powierzchni, zanikający w dół, z lekkim migotaniem.
Shader "Aquarium/LightRays"
{
    Properties
    {
        _RayColor ("Ray Color (alpha = intensity)", Color) = (0.6, 0.9, 1, 0.12)
        _ShimmerSpeed ("Shimmer Speed", Float) = 0.8
        _Falloff ("Vertical Falloff", Float) = 1.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Rays"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend One One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RayColor;
                float _ShimmerSpeed;
                float _Falloff;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float phase : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = v.uv;
                o.phase = UNITY_MATRIX_M._m03 * 0.7 + UNITY_MATRIX_M._m23 * 0.3; // inna faza dla każdego promienia
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float vertical = pow(saturate(i.uv.y), _Falloff);   // uv.y = 1 przy powierzchni
                float across = sin(PI * saturate(i.uv.x));           // miękkie boki
                float shimmer = 0.7 + 0.3 * sin(_Time.y * _ShimmerSpeed + i.phase);
                float a = vertical * across * across * shimmer * _RayColor.a;
                return half4(_RayColor.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}
