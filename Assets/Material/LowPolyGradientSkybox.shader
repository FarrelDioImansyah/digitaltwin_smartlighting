Shader "Custom/LowPolyGradientSkybox"
{
    Properties
    {
        [Header(Warna Gradasi Langit)]
        _TopColor ("Warna Langit Atas (Zenith)", Color) = (0.34, 0.62, 0.92, 1)
        _MiddleColor ("Warna Langit Tengah", Color) = (0.62, 0.81, 0.97, 1)
        _HorizonColor ("Warna Cakrawala (Menyatu dengan Awan)", Color) = (0.88, 0.93, 0.98, 1)
        _BottomColor ("Warna Bawah Awan (Nadir)", Color) = (0.76, 0.84, 0.94, 1)

        [Header(Pengaturan Transisi Gradasi)]
        _HorizonExponent ("Ketajaman Garis Cakrawala", Range(0.5, 5.0)) = 1.6
        _TopExponent ("Ketinggian Biru Atas", Range(0.5, 4.0)) = 1.2

        [Header(Matahari dan Cahaya Atmosfer)]
        _SunColor ("Warna Piringan Matahari", Color) = (1.0, 0.98, 0.92, 1)
        _SunSize ("Ukuran Matahari", Range(0.005, 0.1)) = 0.025
        _SunHalo ("Pendar Cahaya Matahari", Range(0.0, 1.0)) = 0.35
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float3 dir : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            float4 _TopColor;
            float4 _MiddleColor;
            float4 _HorizonColor;
            float4 _BottomColor;

            float _HorizonExponent;
            float _TopExponent;

            float4 _SunColor;
            float _SunSize;
            float _SunHalo;

            // Global Day-Night Overrides (otomatis jatuh ke nilai Inspector jika controller tidak aktif)
            float4 _SL_AtmoParams;
            float4 _SL_SkyTopColor;
            float4 _SL_SkyMiddleColor;
            float4 _SL_SkyHorizonColor;
            float4 _SL_SkyBottomColor;
            float4 _SL_SkySunColor;
            float4 _SL_SkySunParams;
            float4 _SL_SunDir;

            float Hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;

                float atmoActive = saturate(_SL_AtmoParams.x);
                float3 topCol     = lerp(_TopColor.rgb,     _SL_SkyTopColor.rgb,     atmoActive);
                float3 midCol     = lerp(_MiddleColor.rgb,  _SL_SkyMiddleColor.rgb,  atmoActive);
                float3 horizonCol = lerp(_HorizonColor.rgb, _SL_SkyHorizonColor.rgb, atmoActive);
                float3 bottomCol  = lerp(_BottomColor.rgb,  _SL_SkyBottomColor.rgb,  atmoActive);
                float3 sunCol     = lerp(_SunColor.rgb,     _SL_SkySunColor.rgb,     atmoActive);
                float  sunSize    = lerp(_SunSize,          _SL_SkySunParams.x,      atmoActive);
                float  sunHalo    = lerp(_SunHalo,          _SL_SkySunParams.y,      atmoActive);

                // 1. Gradasi langit bagian atas (Horizon -> Tengah -> Zenith)
                float upMask = saturate(y);
                float midBlend = pow(upMask, 1.0 / _HorizonExponent);
                float topBlend = pow(upMask, _TopExponent);

                float3 upperSky = lerp(horizonCol, midCol, smoothstep(0.0, 0.55, midBlend));
                upperSky = lerp(upperSky, topCol, smoothstep(0.35, 1.0, topBlend));

                // 2. Gradasi bagian bawah cakrawala (menyelimuti bawah awan low-poly)
                float downMask = saturate(-y);
                float3 lowerSky = lerp(horizonCol, bottomCol, pow(downMask, 0.75));

                float3 skyCol = (y >= 0.0) ? upperSky : lowerSky;

                // 3. Piringan & pendar Matahari / Bulan
                float3 fallbackDir = length(_WorldSpaceLightPos0.xyz) > 0.001 ? normalize(_WorldSpaceLightPos0.xyz) : normalize(float3(0.3, 0.7, 0.5));
                float3 celestialDir = (atmoActive > 0.5 && length(_SL_SunDir.xyz) > 0.001) ? normalize(_SL_SunDir.xyz) : fallbackDir;
                float sunDot = saturate(dot(d, celestialDir));

                float halo = pow(sunDot, 12.0) * sunHalo;
                skyCol += sunCol * halo;

                float sunDisc = smoothstep(1.0 - sunSize * 0.1, 1.0 - sunSize * 0.02, sunDot);

                // 4. Taburan Bintang Malam (muncul halus saat sore gelap -> malam)
                float starIntensity = _SL_AtmoParams.w * atmoActive;
                if (starIntensity > 0.01 && y > 0.01)
                {
                    float gridDensity = 95.0;
                    float3 scaledDir = d * gridDensity;
                    float3 cell = floor(scaledDir);
                    float seed = Hash31(cell);

                    if (seed > 0.935)
                    {
                        float3 rndOffset = Hash33(cell);
                        float3 starCenter = normalize((cell + 0.2 + rndOffset * 0.6) / gridDensity);
                        float angularDist = length(d - starCenter);
                        float starRadius = lerp(0.0018, 0.0038, rndOffset.x);
                        float starMask = smoothstep(starRadius, starRadius * 0.15, angularDist);

                        float twinkle = 0.72 + 0.28 * sin(_Time.y * (1.5 + rndOffset.y * 2.5) + seed * 40.0);
                        float horizonFade = smoothstep(0.02, 0.28, y) * (1.0 - saturate(halo * 2.5)) * (1.0 - sunDisc);
                        float3 starTint = lerp(float3(0.78, 0.88, 1.0), float3(1.0, 0.95, 0.84), rndOffset.z);

                        skyCol += starTint * (starMask * twinkle * horizonFade * starIntensity);
                    }
                }

                skyCol = lerp(skyCol, sunCol * 1.28, sunDisc * 0.88);

                return fixed4(saturate(skyCol), 1.0);
            }
            ENDCG
        }
    }
}
