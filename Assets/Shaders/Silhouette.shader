// See-through silhouette for tanks hidden behind buildings.
// Used by two URP "Render Objects" features:
//   pass 0  marks stencil where the tank is actually visible
//   pass 1  draws a flat colour where the tank is BEHIND something (depth Greater) and not already visible
Shader "NeoTanks/Silhouette"
{
    Properties { _BaseColor("Color", Color) = (1,1,1,0.85) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
        CBUFFER_END
        struct A { float4 pos : POSITION; };
        struct V { float4 pos : SV_POSITION; };
        V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); return o; }
        half4 fragMark(V i) : SV_Target { return 0; }
        half4 fragSil(V i) : SV_Target { return _BaseColor; }
        ENDHLSL

        Pass   // 0: stencil mark
        {
            Name "Mark"
            Tags { "LightMode"="UniversalForward" }
            ColorMask 0
            ZWrite Off
            ZTest LEqual
            Stencil { Ref 1 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragMark
            ENDHLSL
        }
        Pass   // 1: silhouette where occluded
        {
            Name "Silhouette"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            ZTest Greater
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 1 Comp NotEqual }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragSil
            ENDHLSL
        }
    }
}
