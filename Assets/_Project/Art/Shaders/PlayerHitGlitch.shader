// Glitch shell drawn over a character for a moment when it is hit.
// It displaces the mesh itself (horizontal slices + a downward smear) and draws its own colour,
// so it needs no screen texture and works on Overlay cameras in a camera stack.
// Driven by HitGlitchEffect, which adds this material as an extra slot and animates _GlitchAmount.
Shader "Echoes of Guilt/Player Hit Glitch"
{
    Properties
    {
        _GlitchAmount ("Glitch Amount", Range(0, 1)) = 0
        [HDR] _GlitchColor ("Glitch Colour", Color) = (1, 0.1, 0.25, 0.8)
        _SliceDensity ("Slices Per Unit", Float) = 8
        _SliceSpeed ("Slice Change Speed", Float) = 12
        _SliceChance ("Share Of Slices Shifted", Range(0, 1)) = 0.45
        _Displacement ("Horizontal Shift", Float) = 0.35
        _Smear ("Downward Smear", Float) = 0.25
        _ScanlineDensity ("Scanlines Per Unit", Float) = 40
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "HitGlitch"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _GlitchAmount;
                float4 _GlitchColor;
                float _SliceDensity;
                float _SliceSpeed;
                float _SliceChance;
                float _Displacement;
                float _Smear;
                float _ScanlineDensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float heightOS : TEXCOORD0;
                float shifted : TEXCOORD1;
            };

            float Hash(float n)
            {
                return frac(sin(n * 127.1) * 43758.5453);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;

                // Quantise time so the slices jump between patterns instead of sliding smoothly.
                float tick = floor(_Time.y * _SliceSpeed);
                float slice = floor(pos.y * _SliceDensity);
                float seed = slice * 13.7 + tick * 7.3;
                float shifted = step(1.0 - _SliceChance, Hash(seed));

                pos.x += (Hash(seed + 1.9) - 0.5) * 2.0 * _Displacement * _GlitchAmount * shifted;
                pos.y -= Hash(seed + 4.2) * _Smear * _GlitchAmount * shifted;

                output.positionCS = TransformObjectToHClip(pos);
                output.heightOS = input.positionOS.y;
                output.shifted = shifted;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float scanline = 0.6 + 0.4 * step(0.5, frac(input.heightOS * _ScanlineDensity));
                // Shifted slices read strongest; the rest of the body only gets a faint tint.
                float alpha = _GlitchColor.a * _GlitchAmount * scanline * lerp(0.25, 1.0, input.shifted);
                return half4(_GlitchColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
