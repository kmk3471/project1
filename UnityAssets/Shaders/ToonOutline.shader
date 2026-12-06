Shader "LobotomyUIRemake/ToonOutline"
{
    Properties
    {
        _Color ("Main Color", Color) = (1, 1, 1, 1)
        _MainTex ("Base Texture", 2D) = "white" {}
        _ShadowColor ("Shadow Color", Color) = (0.48, 0.50, 0.54, 1)
        _RampThreshold ("Shadow Threshold", Range(0, 1)) = 0.45
        _RampSmooth ("Shadow Smoothness", Range(0.001, 0.3)) = 0.06
        _SpecColor ("Specular Color", Color) = (1, 0.98, 0.92, 1)
        _Glossiness ("Specular Glossiness", Range(2, 64)) = 24
        _SpecStrength ("Specular Strength", Range(0, 1.5)) = 0.35
        _RimColor ("Rim Color", Color) = (0.88, 0.96, 0.92, 1)
        _RimPower ("Rim Power", Range(1, 8)) = 3.5
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.20
        _OutlineColor ("Outline Color", Color) = (0.04, 0.04, 0.05, 1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.02)) = 0.0025
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf ToonStylized fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _ShadowColor;
        float _RampThreshold;
        float _RampSmooth;
        float _Glossiness;
        float _SpecStrength;
        fixed4 _RimColor;
        float _RimPower;
        float _RimStrength;

        struct Input
        {
            float2 uv_MainTex;
        };

        half4 LightingToonStylized(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half3 N = normalize(s.Normal);
            half3 L = normalize(lightDir);
            half3 V = normalize(viewDir);

            half NdotL = dot(N, L) * 0.5 + 0.5;
            half bandMid = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, NdotL * atten);
            half bandHigh = smoothstep(_RampThreshold + 0.22 - _RampSmooth, _RampThreshold + 0.22 + _RampSmooth, NdotL * atten);
            half tone = lerp(0.0, 0.68, bandMid);
            tone = lerp(tone, 1.0, bandHigh);

            fixed3 lit = lerp(_ShadowColor.rgb, fixed3(1, 1, 1), tone);

            // Blinn-Phong 카툰 스페큘러 하이라이트
            half3 H = normalize(L + V);
            half NdotH = saturate(dot(N, H));
            half specRaw = pow(NdotH, _Glossiness);
            half specBand = smoothstep(0.28, 0.38, specRaw) * _SpecStrength * atten;

            // Fresnel 림 라이트
            half fresnel = pow(1.0 - saturate(dot(V, N)), _RimPower);
            half rim = smoothstep(0.35, 0.65, fresnel) * _RimStrength * saturate(atten + 0.25);

            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * lit
                  + _LightColor0.rgb * _SpecColor.rgb * specBand
                  + _LightColor0.rgb * _RimColor.rgb * rim;
            c.a = s.Alpha;
            return c;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = tex.rgb;
            o.Alpha = tex.a;
        }
        ENDCG

        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode" = "Always" }
            Cull Front
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _OutlineWidth;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 clipPos = UnityObjectToClipPos(v.vertex);
                if (_OutlineWidth > 0.0001)
                {
                    float3 clipNormal = mul((float3x3)UNITY_MATRIX_VP, mul((float3x3)unity_ObjectToWorld, v.normal));
                    float2 offset = normalize(clipNormal.xy + float2(1e-5, 1e-5)) * _OutlineWidth * clipPos.w;
                    clipPos.xy += offset;
                }
                o.pos = clipPos;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }
    }

    FallBack "Diffuse"
}
