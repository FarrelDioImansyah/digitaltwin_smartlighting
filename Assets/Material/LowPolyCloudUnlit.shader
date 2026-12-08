Shader "Custom/LowPolyCloudUnlit"
{
    Properties
    {
        _TopColor ("Warna Awan Atas (Terang)", Color) = (1.0, 1.0, 1.0, 1)
        _BottomColor ("Warna Awan Bawah (Bayangan)", Color) = (0.72, 0.80, 0.92, 1)
        _FacetStrength ("Ketegasan Sisi Low-Poly", Range(0, 0.4)) = 0.15
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float4 vertex : SV_POSITION;
            };

            float4 _TopColor;
            float4 _BottomColor;
            float _FacetStrength;

            float4 _SL_AtmoParams;
            float4 _SL_CloudTopColor;
            float4 _SL_CloudBottomColor;
            float4 _SL_SunDir;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Hitung normal datar per segitiga agar sudut low-poly terlihat tegas
                float3 dpdx = ddx(i.worldPos);
                float3 dpdy = ddy(i.worldPos);
                float3 flatNormal = normalize(cross(dpdy, dpdx));

                float atmoActive = saturate(_SL_AtmoParams.x);
                float3 topCol = lerp(_TopColor.rgb, _SL_CloudTopColor.rgb, atmoActive);
                float3 bottomCol = lerp(_BottomColor.rgb, _SL_CloudBottomColor.rgb, atmoActive);

                // Gradasi warna berdasarkan arah atas-bawah permukaan awan
                float upFactor = saturate(flatNormal.y * 0.5 + 0.5);
                float3 baseCol = lerp(bottomCol, topCol, upFactor);

                // Cahaya arah matahari/bulan agar tiap sisi segitiga berbeda terang-gelapnya
                float3 defaultSun = normalize(float3(0.45, 0.80, 0.35));
                float3 activeSun = (atmoActive > 0.5 && length(_SL_SunDir.xyz) > 0.001) ? normalize(_SL_SunDir.xyz) : defaultSun;
                float facetScale = lerp(1.0, 0.45, saturate(_SL_AtmoParams.z) * atmoActive);
                float facetLight = dot(flatNormal, activeSun) * (_FacetStrength * facetScale);

                return fixed4(saturate(baseCol + facetLight), 1.0);
            }
            ENDCG
        }
    }
}
