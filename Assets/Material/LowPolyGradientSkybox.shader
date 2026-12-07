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

                // 1. Gradasi langit bagian atas (Horizon -> Tengah -> Zenith)
                float upMask = saturate(y);
                float midBlend = pow(upMask, 1.0 / _HorizonExponent);
                float topBlend = pow(upMask, _TopExponent);

                float3 upperSky = lerp(_HorizonColor.rgb, _MiddleColor.rgb, smoothstep(0.0, 0.55, midBlend));
                upperSky = lerp(upperSky, _TopColor.rgb, smoothstep(0.35, 1.0, topBlend));

                // 2. Gradasi bagian bawah cakrawala (menyelimuti bawah awan low-poly)
                float downMask = saturate(-y);
                float3 lowerSky = lerp(_HorizonColor.rgb, _BottomColor.rgb, pow(downMask, 0.75));

                // Gabungkan bagian atas & bawah dengan transisi lembut di garis y = 0
                float3 skyCol = (y >= 0.0) ? upperSky : lowerSky;

                // 3. Piringan & pendar matahari mengikuti arah Directional Light
                float3 sunDir = normalize(_WorldSpaceLightPos0.xyz);
                float sunDot = saturate(dot(d, sunDir));

                // Pendar atmosfer lembut di sekitar arah cahaya
                float halo = pow(sunDot, 12.0) * _SunHalo;
                skyCol += _SunColor.rgb * halo;

                // Piringan matahari tajam
                float sunDisc = smoothstep(1.0 - _SunSize * 0.1, 1.0 - _SunSize * 0.02, sunDot);
                skyCol = lerp(skyCol, _SunColor.rgb * 1.3, sunDisc * 0.85);

                return fixed4(skyCol, 1.0);
            }
            ENDCG
        }
    }
}