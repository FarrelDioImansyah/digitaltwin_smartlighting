Shader "Custom/ACPWallPanelUnlit"
{
    Properties
    {
        [Header(Warna Panel ACP)]
        _PanelColor ("Warna Utama Panel ACP", Color) = (0.78, 0.80, 0.82, 1)
        _SeamColor ("Warna Garis Nat (Sealant)", Color) = (0.52, 0.54, 0.57, 1)
        _EdgeHighlight ("Kilap Tepi Lipatan Panel", Range(0, 0.2)) = 0.04

        [Header(Ukuran Grid Panel dalam Meter)]
        _PanelWidth ("Lebar 1 Panel (Meter)", Float) = 1.2
        _PanelHeight ("Tinggi 1 Panel (Meter)", Float) = 1.2
        _SeamWidth ("Ketebalan Garis Nat", Range(0.002, 0.03)) = 0.012

        [Header(Efek Metalik Satin dan Shading)]
        _MetallicGrain ("Tekstur Halus Metalik", Range(0, 0.05)) = 0.015
        _SatinGloss ("Kilap Satin Permukaan", Range(0, 0.4)) = 0.12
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
            #include "SmartLightingAtmosphere.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
                float4 vertex : SV_POSITION;
            };

            float4 _PanelColor;
            float4 _SeamColor;
            float _EdgeHighlight;

            float _PanelWidth;
            float _PanelHeight;
            float _SeamWidth;

            float _MetallicGrain;
            float _SatinGloss;

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);

                // 1. Proyeksi World Space berdasarkan arah hadap dinding agar panel tidak melar
                float2 wallPos;
                if (abs(N.x) > 0.5)
                    wallPos = i.worldPos.zy;
                else if (abs(N.z) > 0.5)
                    wallPos = i.worldPos.xy;
                else
                    wallPos = i.worldPos.xz;

                float2 panelSize = float2(max(_PanelWidth, 0.1), max(_PanelHeight, 0.1));
                float2 gridUV = wallPos / panelSize;

                float2 panelID = floor(gridUV);
                float2 localUV = frac(gridUV);

                // 2. Hitung jarak dari tepi panel (dalam satuan meter)
                float2 distEdge = min(localUV, 1.0 - localUV) * panelSize;
                float minEdge = min(distEdge.x, distEdge.y);

                // Masking garis nat (seam)
                float isPanel = smoothstep(_SeamWidth * 0.5, _SeamWidth * 0.5 + 0.003, minEdge);

                // Sedikit bevel/highlight tipis di pinggiran tekukan plat ACP
                float bevel = smoothstep(_SeamWidth * 0.5 + 0.025, _SeamWidth * 0.5 + 0.004, minEdge) * isPanel;

                // 3. Variasi warna & kemiringan refleksi sangat tipis antar lembaran plat ACP
                float panelSeed = Hash(panelID);
                float sheetVariation = (panelSeed - 0.5) * 0.025;
                float grain = (Hash(floor(wallPos * 250.0)) - 0.5) * _MetallicGrain;

                float3 baseCol = _PanelColor.rgb + sheetVariation + grain + (bevel * _EdgeHighlight);

                // Gabungkan warna plat ACP dengan garis nat
                float3 surfaceCol = lerp(_SeamColor.rgb, baseCol, isPanel);

                // 4. Shading arah sudut dinding & kilap satin lembut khas aluminium
                float3 sunDir = normalize(float3(0.4, 0.75, 0.5));
                float dirShade = dot(N, sunDir) * 0.14 + 0.90;
                surfaceCol *= dirShade;

                // Kilap satin lebar (soft specular)
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 H = normalize(V + sunDir);
                float satinSpec = pow(saturate(dot(N, H)), 18.0);
                surfaceCol += satinSpec * _SatinGloss * isPanel;

                surfaceCol = ApplySmartLightingAtmosphere(surfaceCol, i.worldPos, N);
                return fixed4(surfaceCol, 1.0);
            }
            ENDCG
        }
    }
}