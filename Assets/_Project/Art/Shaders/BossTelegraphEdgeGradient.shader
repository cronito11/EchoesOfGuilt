// Telegraph quad that is strongest at its border and fades toward the centre.
// The fade width is in world units (it reads the object's scale), so stretched quads keep an even border.
// BossTelegraph drives _BaseColor through a MaterialPropertyBlock for the colour and the blink alpha.
Shader "Echoes of Guilt/Boss Telegraph Edge Gradient"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _EdgeWidth ("Fade Width (world units)", Float) = 0.6
        _InnerAlpha ("Centre Strength", Range(0, 1)) = 0.15
        _Falloff ("Falloff Curve", Range(0.1, 8)) = 1.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "EdgeGradient"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _EdgeWidth;
                float _InnerAlpha;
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
                float2 scale : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                float4x4 m = GetObjectToWorldMatrix();
                output.scale = float2(length(m._m00_m10_m20), length(m._m01_m11_m21));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Distance from this pixel to the nearest edge, in world units.
                float2 toEdge = min(input.uv, 1.0 - input.uv) * input.scale;
                float dist = min(toEdge.x, toEdge.y);
                float edge = pow(1.0 - saturate(dist / max(_EdgeWidth, 1e-4)), _Falloff);
                float alpha = _BaseColor.a * lerp(_InnerAlpha, 1.0, edge);
                return half4(_BaseColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
