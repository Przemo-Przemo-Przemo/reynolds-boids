// Piaskowe podłoże akwarium: piaskowy kolor z lekkim szumem, cienie ryb i animowane kaustyki na górnej ścianie.
Shader "Aquarium/Sand"
{
    Properties
    {
        _SandColor ("Sand Color", Color) = (0.86, 0.75, 0.48, 1)
        _SandDark ("Sand Dark Color", Color) = (0.68, 0.56, 0.33, 1)
        _CausticColor ("Caustic Color", Color) = (0.85, 1, 0.95, 1)
        _CausticStrength ("Caustic Strength", Float) = 0.8
        _CausticScale ("Caustic Cells per Unit", Float) = 0.35
        _CausticSpeed ("Caustic Speed", Float) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _SandColor;
            half4 _SandDark;
            half4 _CausticColor;
            float _CausticStrength;
            float _CausticScale;
            float _CausticSpeed;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "SandForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AquariumNoise.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                float shadow = light.shadowAttenuation;
                float ndl = saturate(dot(N, light.direction));

                // Ziarnistość piasku
                float n = AqValueNoise(i.positionWS.xz * 0.5) * 0.6 + AqValueNoise(i.positionWS.xz * 2.0) * 0.4;
                half3 albedo = lerp(_SandDark.rgb, _SandColor.rgb, n);

                half3 col = albedo * (SampleSH(N) * 0.6 + light.color * ndl * shadow);

                // Kaustyki tylko na górnej ścianie: dwie przesuwające się warstwy krawędzi komórek Voronoi
                float top = step(0.5, N.y);
                float t = _Time.y * _CausticSpeed;
                float2 p = i.positionWS.xz * _CausticScale;
                float2 v1 = AqVoronoi(p + float2(t * 0.1, 0), t);
                float2 v2 = AqVoronoi(p * 1.3 + float2(5.2, 1.3) - float2(0, t * 0.08), t * 1.1);
                float c1 = 1.0 - smoothstep(0.0, 0.22, v1.y - v1.x);
                float c2 = 1.0 - smoothstep(0.0, 0.22, v2.y - v2.x);
                float caustic = saturate(c1 + c2) * 0.5 + c1 * c2;
                col += _CausticColor.rgb * caustic * _CausticStrength * shadow * top;

                // Boki płyty trochę ciemniejsze
                col *= lerp(0.8, 1.0, top);

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            float4 vertDepth(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half fragDepth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
