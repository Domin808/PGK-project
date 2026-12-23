// Look of a building that is only being placed: see-through, lightly shaded, optionally striped.
// The stripes are planes in the world, so they keep their width when the camera zooms.
// The first pass fills the depth buffer, which hides the inside of the model and its far walls.
Shader "PGK/Placement"
{
    Properties
    {
        [MainColor] _BaseColor("Colour and opacity", Color) = (0.8, 1, 0.7, 0.6)
        _StripeColor("Stripe colour and opacity", Color) = (0.3, 0, 0, 0.8)
        _StripeShare("Share covered by stripes", Range(0, 1)) = 0
        _StripeSpacing("Distance between stripes (m)", Range(0.1, 2)) = 0.5
        _EdgeColor("Colour of the edges", Color) = (1, 1, 1, 1)
        _EdgeStrength("Strength of the edges", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _StripeColor;
            half4 _EdgeColor;
            float _StripeShare;
            float _StripeSpacing;
            float _EdgeStrength;
        CBUFFER_END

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

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float along = dot(input.positionWS, float3(1, 1, -1)) / (_StripeSpacing * 1.732);
                float fromMiddle = abs(frac(along) - 0.5) * 2;
                float blur = max(fwidth(along) * 2, 0.001);
                half stripe = _StripeShare > 0 ? smoothstep(_StripeShare + blur, _StripeShare - blur, fromMiddle) : 0;
                half4 color = lerp(_BaseColor, _StripeColor, stripe);

                // the same soft light in every scene: tops are the brightest, sides differ from each other
                color.rgb *= 0.74 + 0.26 * saturate(dot(normal, normalize(float3(-0.5, 1, -0.1))));

                float facing = saturate(dot(normal, GetWorldSpaceNormalizeViewDir(input.positionWS)));
                half edge = pow(1 - facing, 3) * _EdgeStrength;
                return lerp(color, _EdgeColor, edge);
            }
            ENDHLSL
        }
    }
}
