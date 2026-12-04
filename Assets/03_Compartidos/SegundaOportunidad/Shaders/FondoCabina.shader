// Imagen sin iluminar ni niebla, para el cielo y las nubes que se ven desde la cabina.
Shader "Alas de Gloria/Fondo Cabina"
{
    Properties
    {
        _BaseMap ("Imagen", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
            CBUFFER_END

            struct Entrada { float4 posicion : POSITION; float2 uv : TEXCOORD0; };
            struct Salida { float4 posicion : SV_POSITION; float2 uv : TEXCOORD0; };

            Salida Vert(Entrada e)
            {
                Salida s;
                s.posicion = TransformObjectToHClip(e.posicion.xyz);
                s.uv = e.uv;
                return s;
            }

            half4 Frag(Salida s) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv);
            }
            ENDHLSL
        }
    }
}
