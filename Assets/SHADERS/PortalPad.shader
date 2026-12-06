Shader "BioFeed/PortalPad"
{
    Properties
    {
        _Color ("Portal Color", Color) = (0.18, 0.92, 0.56, 1)
        _CoreColor ("Core Color", Color) = (0.72, 1.0, 0.85, 1)
        _PulseSpeed ("Pulse Speed", Float) = 2.6
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "PortalPad"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _CoreColor;
                half _PulseSpeed;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Kuantisasi UV tipis agar pinggiran portal selaras dengan estetika pixel art
                float2 qUv = floor(input.uv * 32.0) / 32.0 + (0.5 / 32.0);
                float2 d = qUv - float2(0.5, 0.5);
                float r = length(d) * 2.0;
                float angle = atan2(d.y, d.x);

                float pulse = 0.82 + 0.18 * sin(_Time.y * _PulseSpeed);
                float outerRing = smoothstep(0.96, 0.86, r) * smoothstep(0.62, 0.72, r);
                float swirl = 0.7 + 0.3 * sin(angle * 4.0 - _Time.y * 2.5 + r * 6.0);
                float innerGlow = smoothstep(0.75, 0.0, r) * 0.48 * swirl * pulse;

                half alpha = saturate(outerRing * 0.92 + innerGlow);
                if (alpha <= 0.02) discard;

                half3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(innerGlow * 1.4 + outerRing * 0.25));
                return half4(col, alpha * _Color.a);
            }
            ENDHLSL
        }
    }
}
