using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class DayNightAtmosphereController : MonoBehaviour
{
    [Serializable]
    public struct AtmosphereKeyframe
    {
        public float jam;
        public Color skyTop;
        public Color skyMiddle;
        public Color skyHorizon;
        public Color skyBottom;
        public Color celestialColor;
        public float celestialSize;
        public float celestialHalo;
        public float starIntensity;
        public Color cloudTop;
        public Color cloudBottom;
        public Color buildingAmbient;
        public Color buildingGround;
        public Color buildingSunTint;
        public Color directionalLightColor;
        public float directionalIntensity;
        public float shadowStrength;
    }

    [Header("Pengaturan Waktu (00:00 - 24:00)")]
    [Range(0f, 24f)]
    public float jamSekarang = 13.0f;

    [Tooltip("Aktifkan agar waktu berjalan otomatis dari pagi -> siang -> sore -> malam")]
    public bool siklusOtomatis = false;

    [Tooltip("Durasi 1 siklus 24 jam penuh dalam satuan detik nyata")]
    public float durasiSatuHariDetik = 60f;

    [Tooltip("Kecepatan transisi halus saat tombol preset Siang / Sore / Malam diklik")]
    public float durasiTransisiPreset = 1.6f;

    [Header("Referensi Cahaya & Manager")]
    public DigitalTwinManager manager;
    public Light matahariAtauBulan;

    [Tooltip("Arah kompas lintasan matahari (derajat Y)")]
    public float arahLintasanMatahariY = -35f;

    [Header("Efek Kabut Atmosfer & Lampu Gedung")]
    public bool aktifkanKabutHalus = true;
    [Range(0f, 0.02f)]
    public float kepekatanKabutSiang = 0.0018f;
    [Range(0f, 0.02f)]
    public float kepekatanKabutMalam = 0.0042f;

    [Tooltip("Pengali jangkauan cahaya lampu gedung pada material shader custom")]
    public float pengaliRadiusLampuShader = 1.05f;
    [Tooltip("Kekuatan pancaran hangat per titik lampu gedung pada material dinding & lantai saat menyala")]
    public float kekuatanCahayaLampuShader = 0.55f;

    [Header("Sinkronisasi dengan Sensor Smart Lighting (BH1750)")]
    [Tooltip("Saat terhubung ke ESP32-S3 (MQTT), suasana Siang/Sore/Malam otomatis mengikuti nilai Lux & isGelap dari sensor BH1750")]
    public bool ikutiSensorBH1750SaatOnline = true;
    [Tooltip("Saat mode lokal (ESP32 offline), perubahan Siang/Malam otomatis mengubah Lux & status Gelap/Terang")]
    public bool sinkronKeSensorLokal = true;
    [Tooltip("Ambang jam mulai dianggap gelap malam oleh sistem (lampu mulai boleh menyala otomatis)")]
    public float jamMulaiGelap = 18.0f;
    public float jamSelesaiGelap = 6.0f;
    [Tooltip("Rentang jam Siang di mana seluruh lampu gedung di Unity dikunci tetap MATI (OFF)")]
    public float jamMulaiSiangKunciMati = 6.0f;
    public float jamSelesaiSiangKunciMati = 17.5f;

    private float targetPresetJam = -1f;
    private float transisiKecepatan = 0f;
    private float giUpdateTimer = 0f;
    private float lastGiHour = -99f;
    private bool lastSyncedIsGelap = false;
    private int lastSyncedLux = -1;

    private const int MaxShaderLamps = 32;
    private readonly Vector4[] shaderLampPosRange = new Vector4[MaxShaderLamps];
    private readonly Vector4[] shaderLampColor = new Vector4[MaxShaderLamps];
    private readonly List<Light> scenePointLights = new List<Light>();

    private static readonly AtmosphereKeyframe[] Keyframes = new AtmosphereKeyframe[]
    {
        // 00:00 - Tengah Malam Berbintang
        new AtmosphereKeyframe
        {
            jam = 0.0f,
            skyTop = new Color(0.03f, 0.05f, 0.13f),
            skyMiddle = new Color(0.06f, 0.10f, 0.22f),
            skyHorizon = new Color(0.10f, 0.15f, 0.28f),
            skyBottom = new Color(0.05f, 0.08f, 0.16f),
            celestialColor = new Color(0.76f, 0.86f, 1.00f),
            celestialSize = 0.020f,
            celestialHalo = 0.18f,
            starIntensity = 1.00f,
            cloudTop = new Color(0.17f, 0.23f, 0.36f),
            cloudBottom = new Color(0.08f, 0.11f, 0.20f),
            buildingAmbient = new Color(0.16f, 0.21f, 0.34f),
            buildingGround = new Color(0.09f, 0.12f, 0.20f),
            buildingSunTint = new Color(0.08f, 0.12f, 0.22f),
            directionalLightColor = new Color(0.56f, 0.70f, 0.96f),
            directionalIntensity = 0.22f,
            shadowStrength = 0.45f
        },
        // 04:45 - Dini Hari Sebelum Fajar
        new AtmosphereKeyframe
        {
            jam = 4.75f,
            skyTop = new Color(0.04f, 0.07f, 0.17f),
            skyMiddle = new Color(0.09f, 0.14f, 0.28f),
            skyHorizon = new Color(0.16f, 0.20f, 0.35f),
            skyBottom = new Color(0.07f, 0.10f, 0.20f),
            celestialColor = new Color(0.78f, 0.86f, 1.00f),
            celestialSize = 0.019f,
            celestialHalo = 0.16f,
            starIntensity = 0.85f,
            cloudTop = new Color(0.22f, 0.27f, 0.42f),
            cloudBottom = new Color(0.10f, 0.14f, 0.24f),
            buildingAmbient = new Color(0.20f, 0.24f, 0.38f),
            buildingGround = new Color(0.12f, 0.15f, 0.24f),
            buildingSunTint = new Color(0.10f, 0.14f, 0.24f),
            directionalLightColor = new Color(0.62f, 0.74f, 0.96f),
            directionalIntensity = 0.26f,
            shadowStrength = 0.45f
        },
        // 06:05 - Pagi / Matahari Terbit (Sunrise)
        new AtmosphereKeyframe
        {
            jam = 6.08f,
            skyTop = new Color(0.19f, 0.38f, 0.70f),
            skyMiddle = new Color(0.58f, 0.63f, 0.80f),
            skyHorizon = new Color(0.97f, 0.67f, 0.46f),
            skyBottom = new Color(0.58f, 0.49f, 0.56f),
            celestialColor = new Color(1.00f, 0.78f, 0.50f),
            celestialSize = 0.032f,
            celestialHalo = 0.48f,
            starIntensity = 0.05f,
            cloudTop = new Color(0.97f, 0.80f, 0.70f),
            cloudBottom = new Color(0.50f, 0.48f, 0.64f),
            buildingAmbient = new Color(0.55f, 0.51f, 0.62f),
            buildingGround = new Color(0.38f, 0.35f, 0.42f),
            buildingSunTint = new Color(0.46f, 0.31f, 0.18f),
            directionalLightColor = new Color(1.00f, 0.76f, 0.52f),
            directionalIntensity = 0.74f,
            shadowStrength = 0.75f
        },
        // 08:30 - Pagi Cerah
        new AtmosphereKeyframe
        {
            jam = 8.5f,
            skyTop = new Color(0.30f, 0.58f, 0.90f),
            skyMiddle = new Color(0.58f, 0.79f, 0.96f),
            skyHorizon = new Color(0.86f, 0.92f, 0.98f),
            skyBottom = new Color(0.73f, 0.82f, 0.93f),
            celestialColor = new Color(1.00f, 0.95f, 0.86f),
            celestialSize = 0.026f,
            celestialHalo = 0.36f,
            starIntensity = 0.0f,
            cloudTop = new Color(0.99f, 0.98f, 0.97f),
            cloudBottom = new Color(0.70f, 0.78f, 0.90f),
            buildingAmbient = new Color(0.72f, 0.75f, 0.81f),
            buildingGround = new Color(0.58f, 0.60f, 0.66f),
            buildingSunTint = new Color(0.30f, 0.28f, 0.24f),
            directionalLightColor = new Color(1.00f, 0.94f, 0.84f),
            directionalIntensity = 0.96f,
            shadowStrength = 0.88f
        },
        // 12:30 - Siang Terik (Midday)
        new AtmosphereKeyframe
        {
            jam = 12.5f,
            skyTop = new Color(0.34f, 0.62f, 0.92f),
            skyMiddle = new Color(0.62f, 0.81f, 0.97f),
            skyHorizon = new Color(0.88f, 0.93f, 0.98f),
            skyBottom = new Color(0.76f, 0.84f, 0.94f),
            celestialColor = new Color(1.00f, 0.98f, 0.92f),
            celestialSize = 0.025f,
            celestialHalo = 0.35f,
            starIntensity = 0.0f,
            cloudTop = new Color(1.00f, 1.00f, 1.00f),
            cloudBottom = new Color(0.72f, 0.80f, 0.92f),
            buildingAmbient = new Color(0.76f, 0.79f, 0.84f),
            buildingGround = new Color(0.62f, 0.64f, 0.69f),
            buildingSunTint = new Color(0.30f, 0.29f, 0.26f),
            directionalLightColor = new Color(1.00f, 0.96f, 0.88f),
            directionalIntensity = 1.05f,
            shadowStrength = 0.92f
        },
        // 16:15 - Sore Hangat
        new AtmosphereKeyframe
        {
            jam = 16.25f,
            skyTop = new Color(0.28f, 0.52f, 0.84f),
            skyMiddle = new Color(0.66f, 0.74f, 0.88f),
            skyHorizon = new Color(0.95f, 0.82f, 0.68f),
            skyBottom = new Color(0.70f, 0.68f, 0.74f),
            celestialColor = new Color(1.00f, 0.86f, 0.64f),
            celestialSize = 0.028f,
            celestialHalo = 0.42f,
            starIntensity = 0.0f,
            cloudTop = new Color(1.00f, 0.92f, 0.82f),
            cloudBottom = new Color(0.66f, 0.66f, 0.78f),
            buildingAmbient = new Color(0.68f, 0.66f, 0.72f),
            buildingGround = new Color(0.50f, 0.48f, 0.54f),
            buildingSunTint = new Color(0.38f, 0.29f, 0.19f),
            directionalLightColor = new Color(1.00f, 0.86f, 0.66f),
            directionalIntensity = 0.90f,
            shadowStrength = 0.85f
        },
        // 17:40 - Senja Keemasan (Golden Sunset)
        new AtmosphereKeyframe
        {
            jam = 17.67f,
            skyTop = new Color(0.15f, 0.21f, 0.47f),
            skyMiddle = new Color(0.62f, 0.37f, 0.47f),
            skyHorizon = new Color(0.99f, 0.53f, 0.25f),
            skyBottom = new Color(0.44f, 0.27f, 0.36f),
            celestialColor = new Color(1.00f, 0.56f, 0.22f),
            celestialSize = 0.036f,
            celestialHalo = 0.58f,
            starIntensity = 0.18f,
            cloudTop = new Color(0.99f, 0.65f, 0.44f),
            cloudBottom = new Color(0.40f, 0.29f, 0.45f),
            buildingAmbient = new Color(0.47f, 0.37f, 0.49f),
            buildingGround = new Color(0.30f, 0.24f, 0.34f),
            buildingSunTint = new Color(0.60f, 0.32f, 0.14f),
            directionalLightColor = new Color(1.00f, 0.58f, 0.28f),
            directionalIntensity = 0.76f,
            shadowStrength = 0.72f
        },
        // 19:05 - Awal Malam (Blue Hour -> Night)
        new AtmosphereKeyframe
        {
            jam = 19.08f,
            skyTop = new Color(0.04f, 0.07f, 0.17f),
            skyMiddle = new Color(0.08f, 0.13f, 0.27f),
            skyHorizon = new Color(0.15f, 0.19f, 0.34f),
            skyBottom = new Color(0.06f, 0.09f, 0.18f),
            celestialColor = new Color(0.76f, 0.86f, 1.00f),
            celestialSize = 0.021f,
            celestialHalo = 0.20f,
            starIntensity = 0.88f,
            cloudTop = new Color(0.20f, 0.26f, 0.40f),
            cloudBottom = new Color(0.09f, 0.12f, 0.22f),
            buildingAmbient = new Color(0.18f, 0.23f, 0.36f),
            buildingGround = new Color(0.10f, 0.13f, 0.22f),
            buildingSunTint = new Color(0.09f, 0.13f, 0.22f),
            directionalLightColor = new Color(0.58f, 0.72f, 0.96f),
            directionalIntensity = 0.25f,
            shadowStrength = 0.48f
        }
    };

    public bool AdalahMalam => jamSekarang < jamSelesaiGelap || jamSekarang >= jamMulaiGelap;
    public bool AdalahSiangKunciMati => jamSekarang >= jamMulaiSiangKunciMati && jamSekarang < jamSelesaiSiangKunciMati;

    public string NamaFaseWaktu
    {
        get
        {
            float h = Mathf.Repeat(jamSekarang, 24f);
            if (h >= 5.25f && h < 7.5f) return "Pagi";
            if (h >= 7.5f && h < 15.75f) return "Siang";
            if (h >= 15.75f && h < 18.5f) return "Sore";
            return "Malam";
        }
    }

    public string JamTerformat
    {
        get
        {
            float h = Mathf.Repeat(jamSekarang, 24f);
            int jamInt = Mathf.FloorToInt(h);
            int menitInt = Mathf.FloorToInt((h - jamInt) * 60f);
            return $"{jamInt:00}:{menitInt:00}";
        }
    }

    public int EstimasiLuxLuar
    {
        get
        {
            float h = Mathf.Repeat(jamSekarang, 24f);
            if (h < 5.0f || h >= 19.2f) return 18;
            if (h < 6.5f)
            {
                float t = Mathf.InverseLerp(5.0f, 6.5f, h);
                return Mathf.RoundToInt(Mathf.Lerp(18f, 240f, t));
            }
            if (h < 12.5f)
            {
                float t = Mathf.InverseLerp(6.5f, 12.5f, h);
                return Mathf.RoundToInt(Mathf.Lerp(240f, 680f, Mathf.Sin(t * Mathf.PI * 0.5f)));
            }
            if (h < 16.5f)
            {
                float t = Mathf.InverseLerp(12.5f, 16.5f, h);
                return Mathf.RoundToInt(Mathf.Lerp(680f, 320f, t));
            }
            float duskT = Mathf.InverseLerp(16.5f, 19.2f, h);
            return Mathf.RoundToInt(Mathf.Lerp(320f, 18f, duskT));
        }
    }

    void OnEnable()
    {
        ResolveReferences();
        RefreshPointLightCache();
        ApplyAtmosphere(true);
    }

    void OnDisable()
    {
        Shader.SetGlobalVector("_SL_AtmoParams", Vector4.zero);
        Shader.SetGlobalFloat("_SL_LampCount", 0f);
    }

    void Start()
    {
        ResolveReferences();
        RefreshPointLightCache();
        ApplyAtmosphere(true);
        SyncToLocalSensorIfNeeded(true);
    }

    void Update()
    {
        ResolveReferences();

        if (Application.isPlaying)
        {
            if (targetPresetJam >= 0f)
            {
                float delta = ShortestHourDelta(jamSekarang, targetPresetJam);
                if (Mathf.Abs(delta) < 0.02f || durasiTransisiPreset <= 0.01f)
                {
                    jamSekarang = Mathf.Repeat(targetPresetJam, 24f);
                    targetPresetJam = -1f;
                    transisiKecepatan = 0f;
                }
                else
                {
                    float unwrappedTarget = jamSekarang + delta;
                    float nextHour = Mathf.SmoothDamp(
                        jamSekarang,
                        unwrappedTarget,
                        ref transisiKecepatan,
                        durasiTransisiPreset * 0.35f,
                        48f,
                        Time.deltaTime
                    );
                    jamSekarang = Mathf.Repeat(nextHour, 24f);
                }
            }
            else if (siklusOtomatis && durasiSatuHariDetik > 0.5f)
            {
                float jamPerDetik = 24f / durasiSatuHariDetik;
                jamSekarang = Mathf.Repeat(jamSekarang + jamPerDetik * Time.deltaTime, 24f);
            }

            SyncToLocalSensorIfNeeded(false);
        }

        ApplyAtmosphere(false);
    }

    // ===== FUNGSI PUBLIK UNTUK UI PANEL & TOMBOL PRESET =====
    public void SetPagi()
    {
        ikutiSensorBH1750SaatOnline = false;
        TransisiKeJam(6.25f);
    }

    public void SetSiang()
    {
        ikutiSensorBH1750SaatOnline = false;
        TransisiKeJam(12.5f);
    }

    public void SetSore()
    {
        ikutiSensorBH1750SaatOnline = false;
        TransisiKeJam(17.6f);
    }

    public void SetMalam()
    {
        ikutiSensorBH1750SaatOnline = false;
        TransisiKeJam(21.5f);
    }

    public void ToggleSiklusAtauSensor()
    {
        if (manager != null && manager.SudahTerimaDataMqtt)
        {
            ikutiSensorBH1750SaatOnline = !ikutiSensorBH1750SaatOnline;
            siklusOtomatis = false;
            if (ikutiSensorBH1750SaatOnline && manager.CurrentData != null)
            {
                SyncDariSensorBH1750(manager.CurrentData.lux, manager.CurrentData.isGelap, true);
            }
            return;
        }

        ToggleSiklusOtomatis();
    }

    public void ToggleSiklusOtomatis()
    {
        siklusOtomatis = !siklusOtomatis;
        if (siklusOtomatis)
        {
            ikutiSensorBH1750SaatOnline = false;
            targetPresetJam = -1f;
        }
    }

    public void TransisiKeJam(float targetJam)
    {
        siklusOtomatis = false;
        float clamped = Mathf.Repeat(targetJam, 24f);
        if (!Application.isPlaying || durasiTransisiPreset <= 0.01f)
        {
            jamSekarang = clamped;
            targetPresetJam = -1f;
            ApplyAtmosphere(true);
            SyncToLocalSensorIfNeeded(true);
            return;
        }

        targetPresetJam = clamped;
    }

    public void SetJamLangsung(float jamBaru)
    {
        ikutiSensorBH1750SaatOnline = false;
        targetPresetJam = -1f;
        transisiKecepatan = 0f;
        jamSekarang = Mathf.Repeat(jamBaru, 24f);
        ApplyAtmosphere(false);
        if (Application.isPlaying)
        {
            SyncToLocalSensorIfNeeded(false);
        }
    }

    /// <summary>
    /// Memetakan pembacaan sensor fisik BH1750 (LUX_GELAP_MASUK = 60, LUX_TERANG_MASUK = 350)
    /// secara halus ke suasana Siang, Sore/Senja, dan Malam di Unity.
    /// </summary>
    public void SyncDariSensorBH1750(int lux, bool isGelap, bool paksa = false)
    {
        if (!paksa && !ikutiSensorBH1750SaatOnline) return;

        siklusOtomatis = false;
        float targetHour;

        if (isGelap)
        {
            if (lux <= 15)
            {
                targetHour = 22.0f; // Malam pekat berbintang
            }
            else if (lux < 60)
            {
                targetHour = Mathf.Lerp(21.6f, 19.3f, Mathf.InverseLerp(15f, 60f, lux));
            }
            else
            {
                // Zona histeresis (60..350 lx) saat mulai terang tapi belum melewati LUX_TERANG_MASUK (350)
                targetHour = Mathf.Lerp(19.2f, 17.8f, Mathf.InverseLerp(60f, 350f, lux));
            }
        }
        else
        {
            if (lux >= 350)
            {
                // Siang terang (> 350 lx)
                targetHour = Mathf.Lerp(14.5f, 12.5f, Mathf.InverseLerp(350f, 750f, lux));
            }
            else
            {
                // Zona histeresis (350..60 lx) saat cahaya mulai meredup -> Sore / Senja Keemasan!
                targetHour = Mathf.Lerp(17.65f, 15.2f, Mathf.InverseLerp(60f, 350f, lux));
            }
        }

        if (Mathf.Abs(ShortestHourDelta(jamSekarang, targetHour)) > 0.08f)
        {
            targetPresetJam = targetHour;
        }
    }

    public void SyncDariKondisiGelapLokal(bool gelap)
    {
        if (gelap && !AdalahMalam)
        {
            TransisiKeJam(21.5f);
        }
        else if (!gelap && AdalahMalam)
        {
            TransisiKeJam(12.5f);
        }
    }

    private void SyncToLocalSensorIfNeeded(bool force)
    {
        if (!sinkronKeSensorLokal || manager == null || manager.SudahTerimaDataMqtt) return;

        bool gelap = AdalahMalam;
        int lux = EstimasiLuxLuar;

        if (force || gelap != lastSyncedIsGelap || Mathf.Abs(lux - lastSyncedLux) >= 8)
        {
            lastSyncedIsGelap = gelap;
            lastSyncedLux = lux;
            manager.SinkronkanSuasanaLokal(lux, gelap);
        }
    }

    private void ResolveReferences()
    {
        if (manager == null)
        {
            manager = FindObjectOfType<DigitalTwinManager>();
        }
        if (manager != null && manager.atmosphereController == null)
        {
            manager.atmosphereController = this;
        }

        if (matahariAtauBulan == null)
        {
            if (manager != null && manager.cahayaLingkungan != null && manager.cahayaLingkungan.type == LightType.Directional)
            {
                matahariAtauBulan = manager.cahayaLingkungan;
            }
            else if (RenderSettings.sun != null)
            {
                matahariAtauBulan = RenderSettings.sun;
            }
            else
            {
                Light[] lights = FindObjectsOfType<Light>();
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i].type == LightType.Directional)
                    {
                        matahariAtauBulan = lights[i];
                        break;
                    }
                }
            }
        }
    }

    public void RefreshPointLightCache()
    {
        scenePointLights.Clear();

        if (manager != null)
        {
            AddLightsUnique(manager.lampuGedung1);
            AddLightsUnique(manager.lampuGedung2);
        }

        Light[] allLights = FindObjectsOfType<Light>(true);
        for (int i = 0; i < allLights.Length; i++)
        {
            if (allLights[i] != null && allLights[i].type != LightType.Directional && !scenePointLights.Contains(allLights[i]))
            {
                scenePointLights.Add(allLights[i]);
            }
        }
    }

    private void AddLightsUnique(Light[] arr)
    {
        if (arr == null) return;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] != null && arr[i].type != LightType.Directional && !scenePointLights.Contains(arr[i]))
            {
                scenePointLights.Add(arr[i]);
            }
        }
    }

    private void ApplyAtmosphere(bool forceGiUpdate)
    {
        float h = Mathf.Repeat(jamSekarang, 24f);
        AtmosphereKeyframe state = EvaluateKeyframe(h);

        // 1. Hitung arah Matahari (06:00 - 18:00) atau Bulan (18:00 - 06:00)
        bool isSunUp = h >= 5.75f && h <= 18.25f;
        Quaternion celestialRot;
        if (isSunUp)
        {
            float dayProgress = Mathf.InverseLerp(5.75f, 18.25f, h);
            float elevation = Mathf.Lerp(6f, 174f, dayProgress); // Terbit timur -> puncak -> terbenam barat
            celestialRot = Quaternion.Euler(elevation, arahLintasanMatahariY, 0f);
        }
        else
        {
            float nightHour = h > 18.25f ? (h - 18.25f) : (h + 24f - 18.25f);
            float nightProgress = Mathf.Clamp01(nightHour / 11.5f);
            float moonElevation = Mathf.Lerp(18f, 162f, nightProgress);
            celestialRot = Quaternion.Euler(moonElevation, arahLintasanMatahariY + 180f, 0f);
        }

        Vector3 rayToLight = -(celestialRot * Vector3.forward);
        if (rayToLight.y < 0.05f)
        {
            rayToLight.y = 0.05f;
            rayToLight.Normalize();
        }

        // 2. Terapkan pada Directional Light Unity
        if (matahariAtauBulan != null)
        {
            matahariAtauBulan.transform.rotation = celestialRot;
            matahariAtauBulan.color = state.directionalLightColor;
            matahariAtauBulan.intensity = state.directionalIntensity;
            matahariAtauBulan.shadowStrength = state.shadowStrength;
        }

        // 3. Terapkan Ambient Lighting & Kabut Atmosfer pada RenderSettings
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = state.buildingAmbient * 0.85f;
        RenderSettings.ambientEquatorColor = Color.Lerp(state.buildingGround, state.buildingAmbient, 0.5f) * 0.75f;
        RenderSettings.ambientGroundColor = state.buildingGround * 0.65f;

        float nightFactor = Mathf.Clamp01(1f - Mathf.InverseLerp(0.24f, 0.95f, state.directionalIntensity));

        if (aktifkanKabutHalus)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(state.skyHorizon, state.skyMiddle, 0.35f);
            RenderSettings.fogDensity = Mathf.Lerp(kepekatanKabutSiang, kepekatanKabutMalam, nightFactor);
        }

        // 4. Kirim Variabel Global ke Skybox, Cloud, dan Seluruh Shader Bangunan
        Shader.SetGlobalVector("_SL_AtmoParams", new Vector4(1f, 1f - nightFactor, nightFactor, state.starIntensity));
        Shader.SetGlobalVector("_SL_SunDir", new Vector4(rayToLight.x, rayToLight.y, rayToLight.z, 0f));

        Shader.SetGlobalColor("_SL_SkyTopColor", state.skyTop);
        Shader.SetGlobalColor("_SL_SkyMiddleColor", state.skyMiddle);
        Shader.SetGlobalColor("_SL_SkyHorizonColor", state.skyHorizon);
        Shader.SetGlobalColor("_SL_SkyBottomColor", state.skyBottom);
        Shader.SetGlobalColor("_SL_SkySunColor", state.celestialColor);
        Shader.SetGlobalVector("_SL_SkySunParams", new Vector4(state.celestialSize, state.celestialHalo, 0f, 0f));

        Shader.SetGlobalColor("_SL_CloudTopColor", state.cloudTop);
        Shader.SetGlobalColor("_SL_CloudBottomColor", state.cloudBottom);

        Shader.SetGlobalColor("_SL_AmbientTint", state.buildingAmbient);
        Shader.SetGlobalColor("_SL_GroundTint", state.buildingGround);
        Shader.SetGlobalColor("_SL_SunTint", state.buildingSunTint);

        // 5. Saat Edit Mode (Preview di Editor), otomatis matikan lampu di Siang/Sore dan nyalakan preview di Malam
        if (!Application.isPlaying && manager != null)
        {
            bool nyalaPreviewEditMode = AdalahMalam;
            SetEditModeLampPreview(manager.lampuGedung1, manager.meshLampuGedung1, nyalaPreviewEditMode, manager);
            SetEditModeLampPreview(manager.lampuGedung2, manager.meshLampuGedung2, nyalaPreviewEditMode, manager);
        }

        // 6. Kirim Posisi & Warna Lampu Gedung Aktif ke Shader Custom
        UpdateActiveShaderLamps(nightFactor);

        // 6. Refresh Environment Reflection secara berkala saat waktu berubah cukup jauh
        giUpdateTimer += Application.isPlaying ? Time.deltaTime : 0.2f;
        if (forceGiUpdate || (Mathf.Abs(ShortestHourDelta(lastGiHour, h)) > 0.35f && giUpdateTimer > 0.4f))
        {
            lastGiHour = h;
            giUpdateTimer = 0f;
            DynamicGI.UpdateEnvironment();
        }
    }

    private void SetEditModeLampPreview(Light[] lights, Renderer[] meshes, bool isOn, DigitalTwinManager mgr)
    {
        if (lights != null)
        {
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].enabled != isOn)
                {
                    lights[i].enabled = isOn;
                }
            }
        }

        if (meshes != null)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            Color targetEmission = isOn ? mgr.warnaEmissionNyala : mgr.warnaEmissionMati;
            for (int i = 0; i < meshes.Length; i++)
            {
                Renderer r = meshes[i];
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_EmissionColor", targetEmission);
                r.SetPropertyBlock(mpb);
            }
        }
    }

    private void UpdateActiveShaderLamps(float nightFactor)
    {
        // Jika di Unity sedang Siang, pastikan tidak ada pancaran lampu gedung ke shader dinding/lantai
        if (AdalahSiangKunciMati)
        {
            Shader.SetGlobalFloat("_SL_LampCount", 0f);
            return;
        }

        if (scenePointLights.Count == 0)
        {
            RefreshPointLightCache();
        }

        int activeCount = 0;
        // Lampu terlihat jauh lebih kontras menyinari dinding & lantai saat sore/malam dibanding siang terik
        float atmosphereLampScale = Mathf.Lerp(0.45f, 1.15f, nightFactor) * kekuatanCahayaLampuShader;

        for (int i = 0; i < scenePointLights.Count && activeCount < MaxShaderLamps; i++)
        {
            Light l = scenePointLights[i];
            if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity <= 0.01f)
            {
                continue;
            }

            Vector3 pos = l.transform.position;
            float range = Mathf.Max(l.range * pengaliRadiusLampuShader, 6f);
            Color c = l.color * (l.intensity * atmosphereLampScale);

            shaderLampPosRange[activeCount] = new Vector4(pos.x, pos.y, pos.z, range);
            shaderLampColor[activeCount] = new Vector4(c.r, c.g, c.b, 1f);
            activeCount++;
        }

        for (int k = activeCount; k < MaxShaderLamps; k++)
        {
            shaderLampPosRange[k] = Vector4.zero;
            shaderLampColor[k] = Vector4.zero;
        }

        Shader.SetGlobalFloat("_SL_LampCount", activeCount);
        Shader.SetGlobalVectorArray("_SL_LampPosRange", shaderLampPosRange);
        Shader.SetGlobalVectorArray("_SL_LampColor", shaderLampColor);
    }

    private static AtmosphereKeyframe EvaluateKeyframe(float hour)
    {
        int count = Keyframes.Length;
        AtmosphereKeyframe prev = Keyframes[count - 1];
        AtmosphereKeyframe next = Keyframes[0];
        float prevHour = prev.jam - 24f;
        float nextHour = next.jam;

        for (int i = 0; i < count; i++)
        {
            if (hour >= Keyframes[i].jam)
            {
                prev = Keyframes[i];
                prevHour = prev.jam;
                if (i + 1 < count)
                {
                    next = Keyframes[i + 1];
                    nextHour = next.jam;
                }
                else
                {
                    next = Keyframes[0];
                    nextHour = next.jam + 24f;
                }
            }
        }

        float span = Mathf.Max(0.001f, nextHour - prevHour);
        float t = Mathf.Clamp01((hour - prevHour) / span);
        t = t * t * (3f - 2f * t); // Smoothstep agar pergantian warna langit lembut alami

        return new AtmosphereKeyframe
        {
            jam = hour,
            skyTop = Color.Lerp(prev.skyTop, next.skyTop, t),
            skyMiddle = Color.Lerp(prev.skyMiddle, next.skyMiddle, t),
            skyHorizon = Color.Lerp(prev.skyHorizon, next.skyHorizon, t),
            skyBottom = Color.Lerp(prev.skyBottom, next.skyBottom, t),
            celestialColor = Color.Lerp(prev.celestialColor, next.celestialColor, t),
            celestialSize = Mathf.Lerp(prev.celestialSize, next.celestialSize, t),
            celestialHalo = Mathf.Lerp(prev.celestialHalo, next.celestialHalo, t),
            starIntensity = Mathf.Lerp(prev.starIntensity, next.starIntensity, t),
            cloudTop = Color.Lerp(prev.cloudTop, next.cloudTop, t),
            cloudBottom = Color.Lerp(prev.cloudBottom, next.cloudBottom, t),
            buildingAmbient = Color.Lerp(prev.buildingAmbient, next.buildingAmbient, t),
            buildingGround = Color.Lerp(prev.buildingGround, next.buildingGround, t),
            buildingSunTint = Color.Lerp(prev.buildingSunTint, next.buildingSunTint, t),
            directionalLightColor = Color.Lerp(prev.directionalLightColor, next.directionalLightColor, t),
            directionalIntensity = Mathf.Lerp(prev.directionalIntensity, next.directionalIntensity, t),
            shadowStrength = Mathf.Lerp(prev.shadowStrength, next.shadowStrength, t)
        };
    }

    private static float ShortestHourDelta(float fromHour, float toHour)
    {
        float diff = Mathf.Repeat(toHour - fromHour, 24f);
        if (diff > 12f) diff -= 24f;
        return diff;
    }
}
