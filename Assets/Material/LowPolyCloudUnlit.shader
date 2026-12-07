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

                // Gradasi warna berdasarkan arah atas-bawah permukaan awan
                float upFactor = saturate(flatNormal.y * 0.5 + 0.5);
                float3 baseCol = lerp(_BottomColor.rgb, _TopColor.rgb, upFactor);

                // Cahaya arah matahari simulasi agar tiap sisi segitiga berbeda terang-gelapnya
                float3 sunDir = normalize(float3(0.45, 0.80, 0.35));
                float facetLight = dot(flatNormal, sunDir) * _FacetStrength;

                return fixed4(saturate(baseCol + facetLight), 1.0);
            }
            ENDCG
        }
    }
}