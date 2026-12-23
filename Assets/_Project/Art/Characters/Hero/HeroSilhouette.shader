// Shows the hero through whatever covers him, as a flat shape in one colour.
// The renderer draws the Hero layer with this material twice, right after opaque objects:
// the first pass marks where he is visible, the second one paints the rest of him. Thanks to the marks his own bag,
// hair or tool never count as a cover, and every point is painted once, so the shape has no darker overlaps.
Shader "PGK/Hero Silhouette"
{
    Properties
    {
        [MainColor] _BaseColor("Colour and opacity", Color) = (1, 0.82, 0.4, 0.85)
        // Boots sink a little into slopes and grass bends over them. This is not a cover, so it must not flicker.
        _MinCover("Ignores covers closer than (m)", Range(0, 2)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _MinCover;
        CBUFFER_END

        // Stays in the same place on the screen, but its depth is moved towards the camera.
        float4 Vert(float3 positionOS : POSITION) : SV_POSITION
        {
            float3 positionVS = TransformWorldToView(TransformObjectToWorld(positionOS));
            float4 positionCS = TransformWViewToHClip(positionVS);
            float4 nearer = TransformWViewToHClip(positionVS * (1 - _MinCover / length(positionVS)));
            positionCS.z = nearer.z / nearer.w * positionCS.w;
            return positionCS;
        }

        half4 Frag() : SV_Target
        {
            return _BaseColor;
        }
        ENDHLSL

        Pass
        {
            Name "MarkVisible"
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZTest LEqual
            Stencil
            {
                Ref 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Name "PaintCovered"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Greater
            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
