// Flat, unlit picture projected onto the ground. The mesh or particle only says where the picture lies: every pixel
// looks up the visible ground in the depth texture and takes the colour of the point above it, so the picture bends
// with slopes and bumps. The hero, tools and trees stay clean, because they stand out from the slope of the ground
// or are narrow. It needs the depth texture of URP to be ready before transparent objects are drawn.
Shader "PGK/Ground Marker"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _Tolerance("Follows bumps up to (m)", Range(0.05, 1)) = 0.55
        _Spread("Mesh is bigger than the picture by", Range(1, 3)) = 1.8
        _Pulse("Pulse", Range(0, 0.2)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Tolerance;
                float _Spread;
                float _Pulse;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz * (1 + _Pulse * sin(_Time.y * 4)));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = input.color * _BaseColor;
                // On a slope the picture leaves the outline of the flat mesh, so the mesh has a free margin around it.
                output.uv = (input.uv - 0.5) * _Spread + 0.5;
                return output;
            }

            float3 GroundAt(float2 screenUV)
            {
                float depth = SampleSceneDepth(screenUV);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                return ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
            }

            // Difference to the neighbour on the side where the surface continues, not across the edge of an object.
            float3 Slope(float3 ground, float2 screenUV, float2 offset)
            {
                float3 ahead = GroundAt(screenUV + offset) - ground;
                float3 behind = ground - GroundAt(screenUV - offset);
                return dot(ahead, ahead) < dot(behind, behind) ? ahead : behind;
            }

            // 1 on narrow things such as shafts, twigs and small stones, where the ground on both sides (15 cm away on the
            // screen) is further from the camera. 0 on ground, even on a steep slope, because raw depth changes evenly
            // over a flat surface. The limit grows when the two points lie far apart, on slopes that face away.
            half IsNarrow(float2 screenUV)
            {
                float depth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float2 reach = 0.075 * abs(float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11)) / depth;
                const float2 directions[4] = { float2(1, 0), float2(0, 1), float2(0.7, 0.7), float2(0.7, -0.7) };
                half narrow = 0;
                for (int i = 0; i < 4; i++)
                {
                    float one = SampleSceneDepth(screenUV + directions[i] * reach);
                    float other = SampleSceneDepth(screenUV - directions[i] * reach);
                    float standsOut = LinearEyeDepth((one + other) * 0.5, _ZBufferParams) - depth;
                    float apart = LinearEyeDepth(one, _ZBufferParams) - LinearEyeDepth(other, _ZBufferParams);
                    float limit = 0.06 + 0.3 * apart * apart;
                    narrow = max(narrow, smoothstep(limit, limit + 0.04, standsOut));
                }
                return narrow;
            }

            float2x2 Inverted(float2x2 m)
            {
                return float2x2(m._22, -m._12, -m._21, m._11) / determinant(m);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 pixel = _CameraDepthTexture_TexelSize.xy;
                float3 ground = GroundAt(screenUV);
                float3 normal = normalize(cross(Slope(ground, screenUV, float2(pixel.x, 0)), Slope(ground, screenUV, float2(0, pixel.y))));

                // The picture is flat, so moving in the world changes its UVs evenly: uv = uvPerMetre * (x, z).
                float2x2 uvPerPixel = float2x2(ddx(input.uv), ddy(input.uv));
                float2x2 metresPerPixel = float2x2(ddx(input.positionWS.xz), ddy(input.positionWS.xz));
                float2x2 uvPerMetre = mul(Inverted(metresPerPixel), uvPerPixel);
                float2 uv = input.uv + mul(ground.xz - input.positionWS.xz, uvPerMetre);

                // Ground lies on one slope with the middle of the picture. Everything that stands on it does not.
                float2 metresToMiddle = mul(0.5 - input.uv, Inverted(uvPerMetre));
                float3 middle = float3(input.positionWS.x + metresToMiddle.x, input.positionWS.y, input.positionWS.z + metresToMiddle.y);
                float offSlope = abs(dot(normal, ground - middle));
                half visible = 1 - smoothstep(_Tolerance * 0.8, _Tolerance, offSlope);
                visible *= 1 - IsNarrow(screenUV);
                visible *= abs(normal.y) > 0.45 && all(abs(uv - 0.5) < 0.5);

                half4 color = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(uv, _BaseMap), ddx(input.uv), ddy(input.uv)) * input.color;
                color.a *= visible;
                return color;
            }
            ENDHLSL
        }
    }
}
