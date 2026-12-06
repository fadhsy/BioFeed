Shader "Hidden/BioFeed/PauseBlur"
{
    Properties
    {
        _BlurSpread ("Blur Spread", Float) = 0.0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

    float _BlurSpread;

    float4 SampleClamped(float2 uv)
    {
        float2 halfTexel = _BlitTexture_TexelSize.xy * 0.5;
        float2 clampedUv = clamp(uv, halfTexel, 1.0 - halfTexel);
        return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, clampedUv, 0);
    }

    float4 BlurAxis(Varyings input, float2 axis)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 stepUv = axis * _BlitTexture_TexelSize.xy * _BlurSpread;

        // 7-tap separable Gaussian (bobot simetris berjumlah 1.0)
        float4 col = SampleClamped(input.texcoord) * 0.26;
        col += (SampleClamped(input.texcoord - stepUv) + SampleClamped(input.texcoord + stepUv)) * 0.20;
        col += (SampleClamped(input.texcoord - stepUv * 2.0) + SampleClamped(input.texcoord + stepUv * 2.0)) * 0.12;
        col += (SampleClamped(input.texcoord - stepUv * 3.0) + SampleClamped(input.texcoord + stepUv * 3.0)) * 0.05;
        return col;
    }

    float4 FragBlurHorizontal(Varyings input) : SV_Target
    {
        return BlurAxis(input, float2(1.0, 0.0));
    }

    float4 FragBlurVertical(Varyings input) : SV_Target
    {
        return BlurAxis(input, float2(0.0, 1.0));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            Name "PauseBlurHorizontal"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBlurHorizontal
            ENDHLSL
        }

        Pass
        {
            Name "PauseBlurVertical"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBlurVertical
            ENDHLSL
        }
    }
}
