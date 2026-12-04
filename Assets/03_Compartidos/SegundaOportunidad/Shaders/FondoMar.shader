// Mar que se ve desde la cabina. Usa las olas y la espuma exportadas de Blender (RG = normal, B = espuma).
// No depende de las luces del nivel. Cerca del horizonte se funde con la imagen del cielo.
Shader "Alas de Gloria/Fondo Mar"
{
    Properties
    {
        [NoScaleOffset] _Olas ("Olas (RG normal, B espuma)", 2D) = "gray" {}
        _MetrosPorUnidad ("Metros por unidad", Float) = 10
        _Relieve ("Relieve de las olas", Range(0, 6)) = 2.5
        [HDR] _Agua ("Agua", Color) = (0.025, 0.065, 0.075, 1)
        [HDR] _Espuma ("Espuma", Color) = (0.30, 0.27, 0.22, 1)
        [HDR] _CieloAlto ("Reflejo del cielo alto", Color) = (0.05, 0.07, 0.09, 1)
        [HDR] _CieloBajo ("Reflejo del horizonte", Color) = (0.42, 0.26, 0.15, 1)
        [HDR] _Sol ("Brillo del sol", Color) = (2.2, 1.5, 0.8, 1)
        _DireccionSol ("Dirección del sol", Vector) = (-0.24, 0.122, 0.963, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-90" "RenderType" = "Transparent" }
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

            TEXTURE2D(_Olas); SAMPLER(sampler_Olas);
            CBUFFER_START(UnityPerMaterial)
                float4 _Agua, _Espuma, _CieloAlto, _CieloBajo, _Sol, _DireccionSol;
                float _MetrosPorUnidad, _Relieve;
            CBUFFER_END
            float4 _Avance; // xy = metros recorridos, z = segundos (lo escribe FondoCabina)

            struct Salida { float4 posicion : SV_POSITION; float3 local : TEXCOORD0; };

            Salida Vert(float4 posicion : POSITION)
            {
                Salida s;
                s.posicion = TransformObjectToHClip(posicion.xyz);
                s.local = posicion.xyz;
                return s;
            }

            half4 Frag(Salida s) : SV_Target
            {
                float3 haciaOjo = (TransformWorldToObject(_WorldSpaceCameraPos) - s.local) * _MetrosPorUnidad;
                float3 v = normalize(haciaOjo);
                float2 p = s.local.xz * _MetrosPorUnidad + _Avance.xy;
                float t = _Avance.z;

                // Dos capas a distinta escala que se cruzan: las olas se mueven y no se nota la repetición.
                float3 a = SAMPLE_TEXTURE2D(_Olas, sampler_Olas, p / 300 + float2(0.004, 0.006) * t).rgb;
                float3 b = SAMPLE_TEXTURE2D(_Olas, sampler_Olas, p.yx / 131 + float2(-0.013, 0.009) * t).rgb;
                float2 pendiente = ((a.rg - 0.5) * 2 + (b.gr - 0.5) * 1.4) * _Relieve;
                float3 n = normalize(float3(pendiente.x, 1, pendiente.y));

                float3 r = reflect(-v, n);
                float fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(n, v)), 5);
                float3 cielo = lerp(_CieloBajo.rgb, _CieloAlto.rgb, saturate(r.y * 2.2));
                float3 color = lerp(_Agua.rgb, _Espuma.rgb, saturate(a.b * 0.8 + b.b * a.b * 0.2));
                color *= 1 + pendiente.y * 0.5;
                color = lerp(color, cielo, fresnel);
                color += _Sol.rgb * pow(saturate(dot(r, normalize(_DireccionSol.xyz))), 60) * saturate(fresnel * 3 + 0.05);

                // Continúa la franja de sol de la imagen del cielo y la deshace en destellos al acercarse.
                float franja = pow(saturate(dot(normalize(-v.xz), normalize(_DireccionSol.xz))), 500);
                float cerca = smoothstep(0.09, 0.32, v.y);
                color += _Sol.rgb * franja * (1 - cerca) * lerp(1, saturate(0.5 + pendiente.x * 6), saturate(cerca * 3 + 0.3));

                // De 4 a 7,5 grados bajo el horizonte se funde con la imagen del cielo.
                return half4(color, smoothstep(0.07, 0.13, v.y));
            }
            ENDHLSL
        }
    }
}
