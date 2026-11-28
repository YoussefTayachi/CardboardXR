// Anime-Look für die Monster und den Trainer: zwei Lichtstufen (hell und Schatten) statt weichem Verlauf, ein
// leuchtender Rand (Rim) in der Farbe seines Elements, eine dunkle Umrisslinie und echte Schatten
// aufs Zimmer. Die Umrisslinie ist ein zweiter Durchgang (SRPDefaultUnlit), den URP zusätzlich zu
// UniversalForward zeichnet: das Netz wird entlang der Normalen aufgeblasen und von hinten gezeichnet.
// _FlashColor (per MaterialPropertyBlock) färbt die Figur kurz bei einem Treffer.
Shader "Kampf/Toon"
{
    Properties
    {
        _BaseMap ("Farbe", 2D) = "white" {}
        _BaseColor ("Tönung", Color) = (1,1,1,1)
        _ShadeColor ("Schattenfarbe", Color) = (0.55,0.45,0.55,1)
        _ShadeStep ("Schattengrenze", Range(0,1)) = 0.48
        _RimColor ("Randlicht", Color) = (1,0.45,0.1,1)
        _RimPower ("Randbreite", Range(0.5,8)) = 3.5
        _EmissionColor ("Leuchten", Color) = (0,0,0,1)
        _OutlineColor ("Umriss", Color) = (0.06,0.04,0.05,1)
        _OutlineWidth ("Umrissbreite", Range(0,0.02)) = 0.004
        _FlashColor ("Blitz", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _ShadeColor, _RimColor, _EmissionColor, _OutlineColor, _FlashColor;
            half _ShadeStep, _RimPower, _OutlineWidth;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half halb = dot(n, l.direction) * 0.5 + 0.5;
                half licht = smoothstep(_ShadeStep - 0.03, _ShadeStep + 0.03, halb * l.shadowAttenuation);
                half3 umgebung = SampleSH(n) * 0.35;
                half3 farbe = albedo * (lerp(_ShadeColor.rgb, half3(1, 1, 1), licht) * max(l.color, 0.6) * 0.85 + umgebung);
                half rand = pow(1.0 - saturate(dot(n, v)), _RimPower);
                farbe += _RimColor.rgb * smoothstep(0.25, 0.6, rand) * _RimColor.a;
                farbe += _EmissionColor.rgb;
                farbe = lerp(farbe, _FlashColor.rgb, _FlashColor.a);
                return half4(farbe, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Umriss"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                o.positionCS = TransformWorldToHClip(ws + n * _OutlineWidth);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { return half4(lerp(_OutlineColor.rgb, _FlashColor.rgb, _FlashColor.a), 1); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 Vert(Attributes i) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return cs;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
