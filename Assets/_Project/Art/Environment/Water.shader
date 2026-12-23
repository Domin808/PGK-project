// Calm stylised sea. The colour depends on how deep the bottom is, so the shore gets a bright band and moving foam
// without any painted textures. Needs the depth texture, which is enabled in the project's URP asset.
Shader "PGK/Water"
{
    Properties
    {
        [Header(Colours)]
        _ShallowColor ("Shallow", Color) = (0.365, 0.690, 0.710, 1)
        _WaterColor ("Water", Color) = (0.184, 0.498, 0.584, 1)
        _DeepColor ("Deep", Color) = (0.114, 0.329, 0.439, 1)
        _FoamColor ("Foam", Color) = (0.957, 0.973, 0.965, 1)

        [Header(Depth in metres)]
        _WaterDepth ("Depth of the water colour", Float) = 1.3
        _DeepDepth ("Depth of the deep colour", Float) = 5
        _ShoreAlpha ("Opacity at the shore", Range(0, 1)) = 0.78

        [Header(Foam)]
        _FoamDepth ("Depth of the foam edge", Float) = 0.05
        _WaveDepth ("Depth where waves start", Float) = 0.95
        _WaveCount ("Waves at once", Float) = 1.7
        _WaveStrength ("Wave strength", Range(0, 1)) = 0.42
        _WaveSpeed ("Wave speed", Float) = 0.14

        [Header(Ripples)]
        _RippleStrength ("Ripple strength", Range(0, 1)) = 0.045
        _RippleSize ("Ripple size", Float) = 3.4
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _WaterColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaterDepth;
                float _DeepDepth;
                float _ShoreAlpha;
                float _FoamDepth;
                float _WaveDepth;
                float _WaveCount;
                float _WaveStrength;
                float _WaveSpeed;
                float _RippleStrength;
                float _RippleSize;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.position);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float Hash(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            // Smooth noise from 0 to 1.
            float Noise(float2 position)
            {
                float2 cell = floor(position);
                float2 blend = frac(position);
                blend = blend * blend * (3.0 - 2.0 * blend);
                float south = lerp(Hash(cell), Hash(cell + float2(1, 0)), blend.x);
                float north = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), blend.x);
                return lerp(south, north, blend.y);
            }

            float WaterDepth(Varyings input)
            {
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(screen);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 bottom = ComputeWorldSpacePosition(screen, depth, UNITY_MATRIX_I_VP);
                return max(0, input.positionWS.y - bottom.y);
            }

            // Lines that slowly wander towards the shore and break up on the way.
            float ShoreWaves(float2 position, float depth)
            {
                float closeness = saturate(1 - depth / _WaveDepth);
                float bend = 0.55 * Noise(position * 0.22) + 0.15 * Noise(position * 0.9);
                float phase = frac(_WaveCount * depth / _WaveDepth + bend * 2 + _Time.y * _WaveSpeed);
                float lines = smoothstep(0.80, 0.88, phase) * smoothstep(1.0, 0.93, phase);
                float gaps = smoothstep(0.32, 0.5, Noise(position * 0.45 + 17 + _Time.y * 0.05));
                return lines * gaps * smoothstep(0, 0.45, closeness);
            }

            // Thin, winding highlights on the open water.
            float Ripples(float2 position)
            {
                float2 scaled = position / _RippleSize;
                float first = Noise(scaled + _Time.y * float2(0.10, 0.06));
                float second = Noise(scaled * 1.27 + 40 - _Time.y * float2(0.07, 0.09));
                float lines = smoothstep(0.055, 0.015, abs(first - second));
                float patches = smoothstep(0.45, 0.75, Noise(position * 0.06 + _Time.y * 0.03));
                return lines * patches;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 position = input.positionWS.xz;
                float depth = WaterDepth(input);

                half3 color = lerp(_ShallowColor.rgb, _WaterColor.rgb, smoothstep(0.15, _WaterDepth, depth));
                color = lerp(color, _DeepColor.rgb, smoothstep(_WaterDepth, _DeepDepth, depth));
                float alpha = lerp(_ShoreAlpha, 1, smoothstep(0, _WaterDepth, depth));

                // From far away the thin lines would only flicker.
                float distance = length(input.positionWS - GetCameraPositionWS());
                float ripples = Ripples(position) * _RippleStrength * saturate(1.7 - distance / 120);
                color = lerp(color, _FoamColor.rgb, ripples);

                float edge = _FoamDepth * (0.6 + 0.8 * Noise(position * 0.8 + _Time.y * 0.12) + 0.25 * sin(_Time.y * 0.9));
                float foam = smoothstep(edge + 0.02, edge, depth);
                // Weaker than the rings of a fishing spot, which is the only thing on the water worth noticing.
                foam = max(foam, _WaveStrength * ShoreWaves(position, depth));
                color = lerp(color, _FoamColor.rgb, foam);
                alpha = max(alpha, foam);

                // The same light as on the matte land, so both react alike to the time of day.
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 light = SampleSH(half3(0, 1, 0)) + sun.color * (saturate(sun.direction.y) * lerp(0.35, 1, sun.shadowAttenuation));
                color = MixFog(color * light, input.fog);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
