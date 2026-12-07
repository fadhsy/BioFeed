Shader "BioFeed/OverworldWater"
{
    Properties
    {
        _DeepColor ("Deep Water Color", Color) = (0.14, 0.52, 0.66, 1)
        _ShallowColor ("Shallow Water Color", Color) = (0.22, 0.68, 0.76, 1)
        _FoamColor ("Shore Foam Color", Color) = (0.84, 0.96, 0.98, 1)
        _PixelScale ("Pixels Per Unit", Float) = 4.0
        _WaveSpeed ("Wave Speed", Float) = 1.4
        _IslandCenter ("Island Center XZ", Vector) = (1.0125, 1.9875, 0, 0)
        _IslandHalfSize ("Island Half Size XZ", Vector) = (20.0, 20.0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "OverworldWater"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                half _PixelScale;
                half _WaveSpeed;
                float4 _IslandCenter;
                float4 _IslandHalfSize;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float scale = max(1.0, (float)_PixelScale);
                float2 qPos = floor(input.positionWS.xz * scale) / scale;

                // Jarak bertanda dari persegi panjang pulau (positif = di luar tepi pulau)
                float2 d = abs(qPos - _IslandCenter.xy) - _IslandHalfSize.xy;
                float distToShore = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);

                // Riak ombak pixel-art lembut
                float t = _Time.y * _WaveSpeed;
                float waveA = sin(qPos.x * 1.15 + qPos.y * 0.85 + t);
                float waveB = cos(qPos.x * 0.7 - qPos.y * 1.35 - t * 0.85);
                float waveMask = step(0.55, (waveA + waveB) * 0.5);

                // Zona dangkal dekat tepi pulau dan garis buih berdenyut
                float shallowMask = 1.0 - smoothstep(0.0, 5.5, max(0.0, distToShore));
                float foamWave = sin(distToShore * 4.5 - t * 2.2) * 0.5 + 0.5;
                float nearShore = step(0.0, distToShore) * step(distToShore, 1.35);
                float foamMask = nearShore * step(0.45, foamWave + (1.0 - distToShore));

                half3 col = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(shallowMask * 0.75 + waveMask * 0.25));
                col = lerp(col, _FoamColor.rgb, saturate(foamMask * 0.85));

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
