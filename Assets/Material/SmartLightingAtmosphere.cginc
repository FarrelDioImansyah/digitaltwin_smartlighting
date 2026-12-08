#ifndef SMART_LIGHTING_ATMOSPHERE_INCLUDED
#define SMART_LIGHTING_ATMOSPHERE_INCLUDED

// Dikendalikan oleh DayNightAtmosphereController.cs
// _SL_AtmoParams: x = aktif (0/1), y = faktor siang (0..1), z = faktor malam (0..1), w = intensitas bintang (0..1)
float4 _SL_AtmoParams;
float4 _SL_AmbientTint;
float4 _SL_GroundTint;
float4 _SL_SunTint;
float4 _SL_SunDir;

// Mendukung hingga 32 lampu aktif sekaligus (16 Lampu SAW + 11 Lampu Pasca + cadangan)
float _SL_LampCount;
float4 _SL_LampPosRange[32];
float4 _SL_LampColor[32];

float3 EvaluateSmartLightingLamps(float3 worldPos, float3 worldNormal)
{
    float3 lampAccum = float3(0.0, 0.0, 0.0);
    int count = (int)_SL_LampCount;

    for (int k = 0; k < 32; k++)
    {
        if (k >= count) break;

        float3 toLight = _SL_LampPosRange[k].xyz - worldPos;
        float distSq = dot(toLight, toLight);
        float range = max(_SL_LampPosRange[k].w, 0.01);

        if (distSq < range * range)
        {
            float dist = sqrt(distSq);
            float normDist = saturate(dist / range);
            float atten = 1.0 - normDist;
            atten *= atten;

            float3 L = toLight / max(dist, 0.0001);
            float wrapDiff = saturate(dot(worldNormal, L) * 0.5 + 0.5);
            lampAccum += _SL_LampColor[k].rgb * (atten * lerp(0.55, 1.15, wrapDiff));
        }
    }

    return lampAccum;
}

float3 ApplySmartLightingAtmosphere(float3 surfaceCol, float3 worldPos, float3 worldNormal)
{
    if (_SL_AtmoParams.x < 0.5)
    {
        return surfaceCol;
    }

    float3 N = normalize(worldNormal);
    float3 sunDir = normalize(_SL_SunDir.xyz + float3(0.0, 0.0001, 0.0));

    float hemi = saturate(N.y * 0.5 + 0.5);
    float ndotl = saturate(dot(N, sunDir) * 0.5 + 0.5);

    float3 envLight = lerp(_SL_GroundTint.rgb, _SL_AmbientTint.rgb, hemi) + _SL_SunTint.rgb * pow(ndotl, 1.35);
    float3 lampLight = EvaluateSmartLightingLamps(worldPos, N);

    float3 totalLight = min(envLight + lampLight, float3(1.48, 1.44, 1.38));
    float3 lit = surfaceCol * totalLight + min(lampLight, float3(1.0, 0.95, 0.85)) * 0.035;

    return saturate(lit);
}

#endif
