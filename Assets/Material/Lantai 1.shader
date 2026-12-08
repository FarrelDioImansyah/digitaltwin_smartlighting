Shader "Custom/Floor9LobbyGlossyUnlit"
{
    Properties
    {
        [Header(Warna Keramik Lantai 9)]
        _CreamColor ("Warna Keramik Krem", Color) = (0.82, 0.81, 0.76, 1)
        _BrownColor ("Warna Keramik Cokelat Lobi", Color) = (0.28, 0.21, 0.17, 1)
        _BlackColor ("Warna Keramik Hitam Pilar", Color) = (0.07, 0.07, 0.08, 1)
        _GroutColor ("Warna Nat Keramik", Color) = (0.24, 0.22, 0.20, 1)

        [Header(Ukuran Grid dan Pola)]
        _TileSize ("Ukuran 1 Ubin Kotak (Meter)", Float) = 0.6
        _GroutWidth ("Ketebalan Garis Nat", Range(0.002, 0.02)) = 0.008
        _SwapAxis ("Putar Pola 90 Derajat (0 atau 1)", Range(0, 1)) = 0

        [Header(Efek Glossy dan Pantulan)]
        _GlossReflect ("Kekuatan Pantulan Glossy", Range(0, 1)) = 0.45
        _FresnelPower ("Ketajaman Sudut Pantulan", Range(1, 8)) = 3.0
        _SpecularIntensity ("Kilap Lampu Langit-langit", Range(0, 1)) = 0.30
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

            float4 _CreamColor;
            float4 _BrownColor;
            float4 _BlackColor;
            float4 _GroutColor;

            float _TileSize;
            float _GroutWidth;
            float _SwapAxis;

            float _GlossReflect;
            float _FresnelPower;
            float _SpecularIntensity;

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
                // Koordinat ubin bujur sangkar (60x60 cm)
                float2 pos = (_SwapAxis > 0.5) ? i.worldPos.zx : i.worldPos.xz;
                float size = max(_TileSize, 0.05);
                float2 gridUV = pos / size;

                float2 tileID = floor(gridUV);
                float2 localUV = frac(gridUV);

                // 1. Garis nat (Grout) tipis antar ubin kotak
                float2 distEdge = min(localUV, 1.0 - localUV);
                float minDist = min(distEdge.x, distEdge.y);
                float isTile = smoothstep(_GroutWidth, _GroutWidth + 0.003, minDist);

                // 2. Pola Zonasi Lantai 9 (Siklus 12x16 ubin)
                // col (0..11) = melintang dari kiri (pilar) ke kanan (area kursi tunggu)
                // row (0..15) = memanjang dari depan ke area lift belakang
                float col = fmod(abs(tileID.x), 12.0);
                float row = fmod(abs(tileID.y), 16.0);

                // Default: Zona cokelat tua (area lobi & ruang tunggu kanan)
                float3 tileCol = _BrownColor.rgb;

                // Jalur koridor utama krem (4 ubin di kiri-tengah, sepanjang 10 baris)
                if (col >= 1.0 && col < 5.0 && row < 10.0)
                {
                    tileCol = _CreamColor.rgb;
                }

                // Pulau/panel krem persegi di area dalam depan lift (2x3 ubin)
                if (col >= 2.0 && col < 4.0 && row >= 12.0 && row < 15.0)
                {
                    tileCol = _CreamColor.rgb;
                }

                // Aksen bingkai hitam pekat di sekitar kaki pilar (kiri bawah)
                if ((col < 1.0 && row < 4.0) || (col >= 1.0 && col < 2.0 && row < 1.0))
                {
                    tileCol = _BlackColor.rgb;
                }

                // Variasi tone keramik sangat halus per ubin agar natural
                tileCol += (Hash(tileID) - 0.5) * 0.02;

                // Gabungkan keramik dan nat
                float3 baseSurface = lerp(_GroutColor.rgb, tileCol, isTile);

                // 3. Efek Glossy (Pantulan Reflection Probe / Skybox + Fresnel)
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 R = reflect(-V, N);

                half4 skyData = UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, R);
                half3 envReflection = DecodeHDR(skyData, unity_SpecCube0_HDR);

                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                float reflectFactor = saturate((0.20 + fresnel * 0.80) * _GlossReflect) * isTile;

                float3 finalCol = lerp(baseSurface, envReflection, reflectFactor);

                // Kilap lampu koridor di permukaan ubin
                float3 lightDir = normalize(float3(0.1, 0.85, 0.5));
                float3 H = normalize(V + lightDir);
                float spec = pow(saturate(dot(N, H)), 80.0);
                finalCol += spec * _SpecularIntensity * isTile;

                finalCol = ApplySmartLightingAtmosphere(finalCol, i.worldPos, N);
                return fixed4(finalCol, 1.0);
            }
            ENDCG
        }
    }
}