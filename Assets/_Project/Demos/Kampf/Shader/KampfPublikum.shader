// Publikum im Arena-Modus: hunderte einfache Zuschauer in wenigen Netzen. Farbe steckt in den
// Vertexfarben. uv2.x ist die Phase des Zuschauers, uv2.y markiert Arme (1) und Kopf (0,5). Der
// Shader lässt sie wippen und springen, bei _Jubel (0 bis 1, vom Spiel gesetzt) höher und mit
// hochgerissenen Armen. Beleuchtet mit Hauptlicht plus Umgebung, kein Schatten (billig fürs Handy).
Shader "Kampf/Publikum"
{
    Properties
    {
        _Jubel ("Jubel", Range(0,1)) = 0
        _Hoehe ("Sprunghöhe", Float) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Jubel, _Hoehe;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float phase = i.uv2.x;
                float t = _Time.y;
                float ruhe = sin(t * 1.3 + phase * 6.28) * 0.015;
                float sprung = abs(sin(t * (5.0 + frac(phase * 7.0) * 2.0) + phase * 6.28)) * _Hoehe * _Jubel;
                float3 p = i.positionOS.xyz;
                p.y += ruhe + sprung;
                // Arme: Spitzen gehen beim Jubeln nach oben
                float arm = step(0.9, i.uv2.y);
                p.y += arm * _Jubel * 0.35 * saturate(sin(t * 7.0 + phase * 9.0) * 0.5 + 0.7);
                float3 ws = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Light l = GetMainLight();
                float3 n = normalize(i.normalWS);
                half licht = saturate(dot(n, l.direction)) * 0.7 + 0.35;
                half3 farbe = i.color.rgb * (licht * l.color + SampleSH(n) * 0.3);
                return half4(farbe, 1);
            }
            ENDHLSL
        }
    }
}
