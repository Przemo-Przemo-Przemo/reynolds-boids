// Bryła wody akwarium: półprzezroczyste ściany (ciemniejsze przy dnie), falująca powierzchnia z pianą.
// Kolor wierzchołka: r = powierzchnia (górna siatka), g = wierzchołek przesuwany przez fale.
Shader "Aquarium/Water"
{
    Properties
    {
        _DeepColor ("Deep Color (alpha = opacity)", Color) = (0.02, 0.2, 0.35, 0.55)
        _ShallowColor ("Shallow Color (alpha = opacity)", Color) = (0.12, 0.55, 0.72, 0.3)
        _EdgeColor ("Edge Highlight Color", Color) = (0.55, 0.85, 1, 1)
        _SurfaceColor ("Surface Color (alpha = opacity)", Color) = (0.2, 0.62, 0.8, 0.8)
        _FoamColor ("Foam Color (alpha = opacity)", Color) = (0.93, 0.97, 1, 0.95)
        _FoamScale ("Foam Cells per Unit", Float) = 1.0
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.55
        _WaveAmp ("Wave Amplitude", Float) = 0.6
        _WaveLength ("Wave Length", Float) = 9
        _WaveSpeed ("Wave Speed", Float) = 1.2
        [HideInInspector] _TankBottomY ("Tank Bottom Y", Float) = -10
        [HideInInspector] _TankTopY ("Tank Top Y", Float) = 10
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "AquariumNoise.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _DeepColor;
            half4 _ShallowColor;
            half4 _EdgeColor;
            half4 _SurfaceColor;
            half4 _FoamColor;
            float _FoamScale;
            float _FoamAmount;
            float _WaveAmp;
            float _WaveLength;
            float _WaveSpeed;
            float _TankBottomY;
            float _TankTopY;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float4 color : TEXCOORD2;
        };

        Varyings vert(Attributes v)
        {
            Varyings o;
            float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
            float3 nWS = TransformObjectToWorldNormal(v.normalOS);

            if (v.color.g > 0.5)
            {
                float h;
                float2 d;
                AqWaves(posWS.xz, _Time.y, _WaveAmp, _WaveLength, _WaveSpeed, h, d);
                posWS.y += h;
                if (v.color.r > 0.5) nWS = normalize(float3(-d.x, 1.0, -d.y));
            }

            o.positionWS = posWS;
            o.normalWS = nWS;
            o.color = v.color;
            o.positionCS = TransformWorldToHClip(posWS);
            return o;
        }

        half4 Shade(Varyings i, float faceSign)
        {
            float3 N = normalize(i.normalWS) * faceSign;
            float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
            float fres = pow(1.0 - saturate(dot(N, V)), 3.0);
            Light light = GetMainLight();
            float ndl = saturate(dot(N, light.direction));

            half3 col;
            half alpha;

            if (i.color.r > 0.5)
            {
                // Powierzchnia: piana = komórki szumu Voronoi (dziury w środku komórek), tylko w "płatach"
                float2 vor = AqVoronoi(i.positionWS.xz * _FoamScale, _Time.y * 0.6);
                float rims = smoothstep(0.2, 0.32, vor.x);
                float patchNoise = AqValueNoise(i.positionWS.xz * 0.12 + _Time.y * 0.05);
                float patches = smoothstep(1.0 - _FoamAmount - 0.15, 1.0 - _FoamAmount + 0.15, patchNoise);
                float foam = rims * patches;

                col = _SurfaceColor.rgb * (0.55 + 0.45 * ndl);
                float3 H = normalize(light.direction + V);
                col += light.color * pow(saturate(dot(N, H)), 64.0) * 0.6;
                col = lerp(col, _FoamColor.rgb * (0.75 + 0.25 * ndl), foam);
                col += _EdgeColor.rgb * fres * 0.3;
                alpha = lerp(_SurfaceColor.a, _FoamColor.a, foam);
            }
            else
            {
                // Ściany: gradient głębokości + podświetlenie krawędzi pod kątem
                float t = saturate((i.positionWS.y - _TankBottomY) / max(0.001, _TankTopY - _TankBottomY));
                half4 c = lerp(_DeepColor, _ShallowColor, t);
                col = c.rgb + _EdgeColor.rgb * fres * 0.35;
                alpha = saturate(c.a + fres * 0.25);
            }

            return half4(col, alpha);
        }
        ENDHLSL

        // Najpierw tylne (wewnętrzne) ściany, żeby było widać je przez przednie
        Pass
        {
            Name "WaterBack"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragBack
            half4 fragBack(Varyings i) : SV_Target { return Shade(i, -1.0); }
            ENDHLSL
        }

        Pass
        {
            Name "WaterFront"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragFront
            half4 fragFront(Varyings i) : SV_Target { return Shade(i, 1.0); }
            ENDHLSL
        }
    }
}
