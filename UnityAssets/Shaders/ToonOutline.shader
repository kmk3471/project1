Shader "LobotomyUIRemake/ToonOutline"
{
    Properties
    {
        _Color ("Main Color", Color) = (1, 1, 1, 1)
        _MainTex ("Base Texture", 2D) = "white" {}
        _ShadowColor ("Shadow Color", Color) = (0.38, 0.42, 0.48, 1)
        _RampThreshold ("Shadow Threshold", Range(0, 1)) = 0.48
        _RampSmooth ("Shadow Smoothness", Range(0.001, 0.3)) = 0.04
        _OutlineColor ("Outline Color", Color) = (0.04, 0.04, 0.05, 1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.02)) = 0.0025
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf ToonRamp fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _ShadowColor;
        float _RampThreshold;
        float _RampSmooth;

        struct Input
        {
            float2 uv_MainTex;
        };

        half4 LightingToonRamp(SurfaceOutput s, half3 lightDir, half atten)
        {
            half NdotL = dot(s.Normal, lightDir) * 0.5 + 0.5;
            half ramp = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, NdotL * atten);
            fixed3 lit = lerp(_ShadowColor.rgb, fixed3(1, 1, 1), ramp);

            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * lit;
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
                float3 clipNormal = mul((float3x3)UNITY_MATRIX_VP, mul((float3x3)unity_ObjectToWorld, v.normal));
                float2 offset = normalize(clipNormal.xy + float2(1e-5, 1e-5)) * _OutlineWidth * clipPos.w;
                clipPos.xy += offset;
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
