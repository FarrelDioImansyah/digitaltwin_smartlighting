using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using NativeWebSocket;

[Serializable]
public class GedungStatus
{
    public bool relay;
    public string mode;
}

[Serializable]
public class SmartLightingData
{
    public int lux;
    public bool isGelap;
    public int pir;
    public bool pirSimulasi;
    public bool latch;
    public GedungStatus gedung1;
    public GedungStatus gedung2;
}

public class DigitalTwinManager : MonoBehaviour
{
    [Header("Konfigurasi MQTT Broker")]
    public string brokerUrl = "wss://broker.hivemq.com:8884/mqtt";
    public string topicStatus = "saw/lantai9/smartlighting/status";
    public string topicCmd = "saw/lantai9/smartlighting/cmd";

    [Header("Pengaturan Sensor & Auto-Off (Sesuai ESP32-S3)")]
    [Tooltip("Sesuai MOTION_HOLD_MS = 5000 pada kode Arduino ESP32-S3")]
    public float durasiTimeoutGerakan = 5f;
    [Tooltip("Sesuai LUX_GELAP_MASUK = 60 & LUX_TERANG_MASUK = 350 pada BH1750 ESP32-S3")]
    public int luxGelapMasuk = 60;
    public int luxTerangMasuk = 350;
    private float timerTanpaGerakan = 0f;
    private float durasiNyalaGedung1;
    private float durasiNyalaGedung2;
    private bool localPrevIsGelap = false;
    private bool avatarDikendalikanSimulasiBerjalan;
    private bool statusGedung1Aktif = false;
    private bool statusGedung2Aktif = false;
    private SmartLightingData lastData;
    private bool simulasiLokalGelap = true;
    private int simulasiLokalPir;

    [Header("Mode Simulasi Lokal / Fallback")]
    [Tooltip("Izinkan tombol panel mengontrol lampu di scene secara lokal saat MQTT belum terhubung")]
    public bool izinkanKontrolLokalSaatOffline = true;
    [Tooltip("Langsung tampilkan perubahan di scene sebelum balasan status dari ESP32 masuk")]
    public bool previewLokalJikaBelumAdaDataESP32 = true;

    [Header("Objek Lampu Gedung 1 (Koridor SAW Lt. 9)")]
    public Light[] lampuGedung1;
    public Renderer[] meshLampuGedung1;

    [Header("Objek Lampu Gedung 2")]
    public Light[] lampuGedung2;
    public Renderer[] meshLampuGedung2;

    [Header("Visualisasi Manusia & Pencahayaan Ruangan")]
    public GameObject avatarManusiaSelasar;
    public Light cahayaLingkungan;
    public DayNightAtmosphereController atmosphereController;
    [Tooltip("Jika aktif, suasana langit Siang/Sore/Malam ikut berubah otomatis mengikuti sensor BH1750 ESP32 (MQTT)")]
    public bool sinkronSuasanaDariSensorMqtt = true;
    [Tooltip("Di mode lokal, suasana Siang mematikan lampu otomatis. Saat MQTT aktif, status ESP32 menjadi sumber utama.")]
    public bool kunciLampuMatiSaatSiang = true;

    [Header("Material Emission")]
    public Color warnaEmissionNyala = new Color(1f, 0.92f, 0.5f) * 2.5f;
    public Color warnaEmissionMati = Color.black;

    [Header("UI Monitoring (Opsional)")]
    public Text textStatusUI;

    private WebSocket websocket;
    private float pingTimer = 0f;
    private float mqttReconnectTimer;
    private bool mqttConnecting;
    private const float MqttReconnectInterval = 5f;
    private const float UnityPirPulseInterval = 1f;
    private float unityPirPulseTimer;
    private bool unityPirSimulationActive;

    public bool IsMqttConnected => websocket != null && websocket.State == WebSocketState.Open;
    public bool SudahTerimaDataMqtt { get; private set; } = false;
    public bool HardwareMqttAktif => IsMqttConnected && SudahTerimaDataMqtt;
    public string StatusKoneksi { get; private set; } = "Menghubungkan...";
    public SmartLightingData CurrentData => lastData;
    public bool SimulasiLokalGelap => simulasiLokalGelap;
    public int SimulasiLokalPir => simulasiLokalPir;
    public bool IsGedung1Aktif => statusGedung1Aktif;
    public bool IsGedung2Aktif => statusGedung2Aktif;
    public string DurasiNyalaGedung1 => FormatDurasi(durasiNyalaGedung1);
    public string DurasiNyalaGedung2 => FormatDurasi(durasiNyalaGedung2);
    public bool ApakahTerkunciMatiKarenaSiang =>
        !HardwareMqttAktif &&
        kunciLampuMatiSaatSiang &&
        atmosphereController != null &&
        atmosphereController.isActiveAndEnabled &&
        atmosphereController.AdalahSiangKunciMati;
    public float SisaWaktuTimeout =>
        (statusGedung1Aktif && lastData != null && lastData.pir == 0 && lastData.gedung1 != null && lastData.gedung1.mode == "AUTO")
            ? Mathf.Max(0f, durasiTimeoutGerakan - timerTanpaGerakan)
            : 0f;

    void Start()
    {
        if (atmosphereController == null)
        {
            atmosphereController = FindObjectOfType<DayNightAtmosphereController>();
            if (atmosphereController == null)
            {
                atmosphereController = gameObject.AddComponent<DayNightAtmosphereController>();
                atmosphereController.manager = this;
            }
        }

        // Pastikan data awal langsung siap sejak frame pertama (misal mulai di Siang -> seluruh lampu langsung OFF)
        EnsureLocalDataInitialized();
        if (atmosphereController != null)
        {
            lastData.isGelap = atmosphereController.AdalahMalam;
            lastData.lux = atmosphereController.EstimasiLuxLuar;
        }
        simulasiLokalGelap = lastData.isGelap;
        simulasiLokalPir = lastData.pir;
        UpdateLogikaTimeoutUnity();

        ConnectMqtt();
    }

    void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        if (websocket != null)
        {
            websocket.DispatchMessageQueue();
        }
#endif
        if (websocket == null || websocket.State == WebSocketState.Closed)
        {
            if (!mqttConnecting)
            {
                mqttReconnectTimer += Time.unscaledDeltaTime;
                if (mqttReconnectTimer >= MqttReconnectInterval)
                {
                    mqttReconnectTimer = 0f;
                    ConnectMqtt();
                }
            }
        }
        else
        {
            mqttReconnectTimer = 0f;
        }

        if (unityPirSimulationActive)
        {
            unityPirPulseTimer += Time.unscaledDeltaTime;
            if (unityPirPulseTimer >= UnityPirPulseInterval)
            {
                unityPirPulseTimer = 0f;
                if (IsMqttConnected)
                {
                    KirimPerintahKeESP32("PIR_SIM_PULSE");
                }
            }
        }

        // Keep-alive PING setiap 20 detik
        if (websocket != null && websocket.State == WebSocketState.Open)
        {
            pingTimer += Time.deltaTime;
            if (pingTimer >= 20f)
            {
                pingTimer = 0f;
                websocket.Send(new byte[] { 0xC0, 0x00 });
            }
        }

        float deltaTime = Time.unscaledDeltaTime;
        if (statusGedung1Aktif)
        {
            durasiNyalaGedung1 += deltaTime;
        }
        if (statusGedung2Aktif)
        {
            durasiNyalaGedung2 += deltaTime;
        }

        // ===== LOGIKA TIMER 10 DETIK DI UNITY =====
        UpdateLogikaTimeoutUnity();
    }

    private async void ConnectMqtt()
    {
        if (mqttConnecting)
        {
            return;
        }

        mqttConnecting = true;
        StatusKoneksi = "Menghubungkan...";
        try
        {
            websocket = new WebSocket(brokerUrl, new List<string> { "mqtt" });
            websocket.OnOpen += () => {
                Debug.Log("[Unity MQTT] Terhubung ke HiveMQ Broker!");
                StatusKoneksi = "Terhubung (MQTT)";
                SendMqttConnect();
                SendMqttSubscribe(topicStatus);
            };

            websocket.OnError += (e) => {
                Debug.LogError("[Unity MQTT] Error: " + e);
                StatusKoneksi = "Error Koneksi";
            };
            websocket.OnClose += (e) => {
                Debug.Log("[Unity MQTT] Koneksi ditutup.");
                StatusKoneksi = "Terputus";
                mqttReconnectTimer = 0f;
            };
            websocket.OnMessage += (bytes) => ParseMqttPacket(bytes);

            await websocket.Connect();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Unity MQTT] Gagal connect ke broker: " + ex.Message);
            StatusKoneksi = "Mode Lokal (Offline)";
        }
        finally
        {
            mqttConnecting = false;
        }
    }

    private void UpdateLogikaTimeoutUnity()
    {
        if (lastData == null) return;
        EnsureDataStructures(lastData);

        if (HardwareMqttAktif)
        {
            // ===== MODE ONLINE (MENGIKUTI STATUS REAL-TIME ESP32-S3) =====
            statusGedung1Aktif = lastData.gedung1.relay;
            statusGedung2Aktif = lastData.gedung2.relay;

            // Hitung mundur visual di UI selama latch MOTION_HOLD_MS (5 detik) di ESP32 masih menahan lampu menyala
            if (lastData.gedung1.mode == "AUTO" && statusGedung1Aktif)
            {
                if (lastData.pir == 1)
                {
                    timerTanpaGerakan = 0f;
                }
                else
                {
                    timerTanpaGerakan = Mathf.Min(durasiTimeoutGerakan, timerTanpaGerakan + Time.deltaTime);
                }
            }
            else
            {
                timerTanpaGerakan = 0f;
            }
        }
        else
        {
            // ===== MODE SIMULASI LOKAL (PERSIS LOGIKA ARDUINO ESP32-S3) =====
            // Jika transisi dari GELAP -> TERANG, otomatis reset kedua gedung ke AUTO & lampu OFF (sesuai baris 211-214 Arduino)
            if (localPrevIsGelap && !lastData.isGelap)
            {
                lastData.gedung1.mode = "AUTO";
                lastData.gedung2.mode = "AUTO";
                lastData.gedung1.relay = false;
                lastData.gedung2.relay = false;
                timerTanpaGerakan = 0f;
            }
            localPrevIsGelap = lastData.isGelap;

            // Gedung 1 (SAW): AUTO = WAJIB Gelap DAN Ada Gerakan (dengan hold 5 detik setelah gerakan berhenti)
            if (lastData.gedung1.mode == "AUTO")
            {
                if (!lastData.isGelap)
                {
                    timerTanpaGerakan = 0f;
                    statusGedung1Aktif = false;
                }
                else
                {
                    if (lastData.pir == 1)
                    {
                        timerTanpaGerakan = 0f;
                        statusGedung1Aktif = true;
                    }
                    else if (statusGedung1Aktif)
                    {
                        timerTanpaGerakan += Time.deltaTime;
                        if (timerTanpaGerakan >= durasiTimeoutGerakan)
                        {
                            statusGedung1Aktif = false;
                            timerTanpaGerakan = 0f;
                        }
                    }
                }
                lastData.gedung1.relay = statusGedung1Aktif;
                lastData.latch = (lastData.pir == 1) || statusGedung1Aktif;
            }
            else
            {
                timerTanpaGerakan = 0f;
                statusGedung1Aktif = (lastData.gedung1.mode == "MAN-ON");
                lastData.gedung1.relay = statusGedung1Aktif;
            }

            // Gedung 2 (Pasca): AUTO = Cukup Gelap saja (isGelap), tanpa PIR (sesuai baris 239 Arduino)
            if (lastData.gedung2.mode == "AUTO")
            {
                statusGedung2Aktif = lastData.isGelap;
            }
            else
            {
                statusGedung2Aktif = (lastData.gedung2.mode == "MAN-ON");
            }
            lastData.gedung2.relay = statusGedung2Aktif;
        }

        // ===== ATURAN SIANG DI UNITY: LAMPU OTOMATIS TIDAK MENYALA SAAT SIANG =====
        bool siangDiUnity = ApakahTerkunciMatiKarenaSiang;
        if (siangDiUnity)
        {
            statusGedung1Aktif = false;
            statusGedung2Aktif = false;
            timerTanpaGerakan = 0f;
            if (!HardwareMqttAktif)
            {
                lastData.gedung1.relay = false;
                lastData.gedung2.relay = false;
                lastData.gedung1.mode = "AUTO";
                lastData.gedung2.mode = "AUTO";
            }
        }

        // Terapkan visual ke Gedung 1, Gedung 2 & Avatar Manusia
        SetLampuGedung(lampuGedung1, meshLampuGedung1, statusGedung1Aktif);
        SetLampuGedung(lampuGedung2, meshLampuGedung2, statusGedung2Aktif);

        if (avatarManusiaSelasar != null && !avatarDikendalikanSimulasiBerjalan)
        {
            bool adaOrangDiKoridor = !siangDiUnity && (HardwareMqttAktif
                ? (lastData.pir == 1 || lastData.latch)
                : (lastData.pir == 1 || (statusGedung1Aktif && lastData.gedung1.mode == "AUTO")));
            avatarManusiaSelasar.SetActive(adaOrangDiKoridor);
        }

        UpdateTeksUI();
    }

    private void OnMqttData(string jsonPayload)
    {
        try
        {
            SmartLightingData data = JsonUtility.FromJson<SmartLightingData>(jsonPayload);
            if (data == null) return;
            EnsureDataStructures(data);

            SudahTerimaDataMqtt = true;
            lastData = data;

            // Suasana Siang/Sore/Malam mengikuti sensor BH1750 (Lux & isGelap) jika diaktifkan
            if (atmosphereController != null && atmosphereController.isActiveAndEnabled)
            {
                if (sinkronSuasanaDariSensorMqtt)
                {
                    atmosphereController.SyncDariSensorBH1750(data.lux, data.isGelap);
                }
            }
            else if (cahayaLingkungan != null)
            {
                float targetIntensity = Mathf.Clamp(data.lux / 500f, 0.15f, 1.2f);
                cahayaLingkungan.intensity = targetIntensity;
            }

            bool siangDiUnity = ApakahTerkunciMatiKarenaSiang;
            statusGedung1Aktif = !siangDiUnity && data.gedung1.relay;
            statusGedung2Aktif = !siangDiUnity && data.gedung2.relay;
            SetLampuGedung(lampuGedung1, meshLampuGedung1, statusGedung1Aktif);
            SetLampuGedung(lampuGedung2, meshLampuGedung2, statusGedung2Aktif);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Unity MQTT] Gagal parsing JSON: " + ex.Message);
        }
    }

    private void EnsureDataStructures(SmartLightingData data)
    {
        if (data.gedung1 == null)
        {
            data.gedung1 = new GedungStatus { relay = false, mode = "AUTO" };
        }
        if (string.IsNullOrEmpty(data.gedung1.mode))
        {
            data.gedung1.mode = "AUTO";
        }
        if (data.gedung2 == null)
        {
            data.gedung2 = new GedungStatus { relay = false, mode = "AUTO" };
        }
        if (string.IsNullOrEmpty(data.gedung2.mode))
        {
            data.gedung2.mode = "AUTO";
        }
    }

    private void EnsureLocalDataInitialized()
    {
        if (lastData == null)
        {
            lastData = new SmartLightingData
            {
                lux = 50,
                isGelap = true,
                pir = 0,
                latch = false,
                gedung1 = new GedungStatus { relay = false, mode = "AUTO" },
                gedung2 = new GedungStatus { relay = false, mode = "AUTO" }
            };
        }
        EnsureDataStructures(lastData);
    }

    private void UpdateTeksUI()
    {
        if (textStatusUI == null || lastData == null) return;

        string infoTimer = (statusGedung1Aktif && lastData.pir == 0 && lastData.gedung1.mode == "AUTO")
            ? $" (Mati dalam {(durasiTimeoutGerakan - timerTanpaGerakan):F1}s)"
            : "";

        textStatusUI.text = $"Lux: {lastData.lux} lx ({(lastData.isGelap ? "GELAP" : "TERANG")})\n" +
                            $"PIR: {(lastData.pir == 1 ? "ADA GERAKAN" : "DIAM / KOSONG")}\n" +
                            $"Gedung 1: {(statusGedung1Aktif ? "ON" : "OFF")} [{lastData.gedung1.mode}] | Nyala {DurasiNyalaGedung1}{infoTimer}\n" +
                            $"Gedung 2: {(statusGedung2Aktif ? "ON" : "OFF")} [{lastData.gedung2.mode}] | Nyala {DurasiNyalaGedung2}";
    }

    private static string FormatDurasi(float durasiDetik)
    {
        int totalDetik = Mathf.FloorToInt(durasiDetik);
        int jam = totalDetik / 3600;
        int menit = (totalDetik % 3600) / 60;
        int detik = totalDetik % 60;
        return $"{jam:00}:{menit:00}:{detik:00}";
    }

    private void SetLampuGedung(Light[] lights, Renderer[] renderers, bool isOn)
    {
        if (lights != null)
        {
            foreach (Light l in lights)
            {
                if (l != null) l.enabled = isOn;
            }
        }
        if (renderers != null)
        {
            foreach (Renderer r in renderers)
            {
                if (r != null)
                {
                    r.SetPropertyBlock(null);
                    r.material.EnableKeyword("_EMISSION");
                    r.material.SetColor("_EmissionColor", isOn ? warnaEmissionNyala : warnaEmissionMati);
                }
            }
        }
    }

    public void KendalikanGedung(int nomorGedung, string modeTarget, string mqttCmd)
    {
        if (IsMqttConnected && !string.IsNullOrEmpty(mqttCmd))
        {
            KirimPerintahKeESP32(mqttCmd);
        }

        bool bolehSimulasiLokal = (!IsMqttConnected && izinkanKontrolLokalSaatOffline) ||
                                  (previewLokalJikaBelumAdaDataESP32 && !HardwareMqttAktif);
        if (!bolehSimulasiLokal) return;

        EnsureLocalDataInitialized();
        GedungStatus targetStatus = (nomorGedung == 1) ? lastData.gedung1 : lastData.gedung2;
        targetStatus.mode = modeTarget;

        if (modeTarget == "MAN-ON")
        {
            targetStatus.relay = true;
            if (nomorGedung == 1)
            {
                timerTanpaGerakan = 0f;
                statusGedung1Aktif = true;
            }
            else
            {
                statusGedung2Aktif = true;
            }
        }
        else if (modeTarget == "MAN-OFF")
        {
            targetStatus.relay = false;
            if (nomorGedung == 1)
            {
                timerTanpaGerakan = 0f;
                statusGedung1Aktif = false;
            }
            else
            {
                statusGedung2Aktif = false;
            }
        }
        else // AUTO
        {
            if (nomorGedung == 1)
            {
                timerTanpaGerakan = 0f;
                statusGedung1Aktif = lastData.isGelap && lastData.pir == 1;
                targetStatus.relay = statusGedung1Aktif;
            }
            else
            {
                statusGedung2Aktif = lastData.isGelap;
                targetStatus.relay = statusGedung2Aktif;
            }
        }

        UpdateLogikaTimeoutUnity();
    }

    public void SimulasikanSensorLokal(bool gelap, int pir)
    {
        simulasiLokalGelap = gelap;
        simulasiLokalPir = pir;
        if (HardwareMqttAktif)
        {
            return;
        }

        EnsureLocalDataInitialized();
        lastData.isGelap = gelap;
        lastData.lux = gelap ? 20 : 620;
        lastData.pir = pir;
        lastData.pirSimulasi = pir == 1;

        if (atmosphereController != null && atmosphereController.isActiveAndEnabled)
        {
            atmosphereController.SyncDariKondisiGelapLokal(gelap);
        }
        else if (cahayaLingkungan != null)
        {
            cahayaLingkungan.intensity = Mathf.Clamp(lastData.lux / 500f, 0.15f, 1.2f);
        }

        UpdateLogikaTimeoutUnity();
    }

    public void SetSimulasiPirDariUnity(bool aktif)
    {
        simulasiLokalPir = aktif ? 1 : 0;
        unityPirSimulationActive = aktif;
        unityPirPulseTimer = 0f;

        if (aktif && IsMqttConnected)
        {
            KirimPerintahKeESP32("PIR_SIM_PULSE");
        }

        if (!HardwareMqttAktif)
        {
            SimulasikanSensorLokal(simulasiLokalGelap, simulasiLokalPir);
        }
    }

    public void AturAvatarSimulasiBerjalan(bool aktif)
    {
        avatarDikendalikanSimulasiBerjalan = aktif;
    }

    public void SinkronkanSuasanaLokal(int luxBaru, bool gelap)
    {
        if (HardwareMqttAktif) return;
        EnsureLocalDataInitialized();
        lastData.lux = luxBaru;

        // Terapkan histeresis BH1750 (60 lx / 350 lx) seperti kode Arduino
        if (luxBaru < luxGelapMasuk)
        {
            lastData.isGelap = true;
        }
        else if (luxBaru > luxTerangMasuk)
        {
            lastData.isGelap = false;
        }
        else
        {
            lastData.isGelap = gelap;
        }
        simulasiLokalGelap = lastData.isGelap;

        UpdateLogikaTimeoutUnity();
    }

    public void KirimPerintahKeESP32(string cmd)
    {
        if (websocket != null && websocket.State == WebSocketState.Open)
        {
            SendMqttPublish(topicCmd, cmd);
            Debug.Log("[Unity -> Wokwi] Mengirim perintah: " + cmd);
        }
    }

    // ===== HELPER PAKET MQTT 3.1.1 RINGAN =====
    private async void SendMqttConnect()
    {
        string clientId = "UnitySAW9_" + UnityEngine.Random.Range(1000, 9999);
        byte[] idBytes = Encoding.UTF8.GetBytes(clientId);
        List<byte> packet = new List<byte> {
            0x10, (byte)(12 + idBytes.Length),
            0x00, 0x04, (byte)'M', (byte)'Q', (byte)'T', (byte)'T',
            0x04, 0x02, 0x00, 0x3C,
            (byte)(idBytes.Length >> 8), (byte)(idBytes.Length & 0xFF)
        };
        packet.AddRange(idBytes);
        await websocket.Send(packet.ToArray());
    }

    private async void SendMqttSubscribe(string topic)
    {
        byte[] topicBytes = Encoding.UTF8.GetBytes(topic);
        List<byte> packet = new List<byte> {
            0x82, (byte)(5 + topicBytes.Length),
            0x00, 0x01,
            (byte)(topicBytes.Length >> 8), (byte)(topicBytes.Length & 0xFF)
        };
        packet.AddRange(topicBytes);
        packet.Add(0x00);
        await websocket.Send(packet.ToArray());
    }

    private async void SendMqttPublish(string topic, string message)
    {
        byte[] topicBytes = Encoding.UTF8.GetBytes(topic);
        byte[] msgBytes = Encoding.UTF8.GetBytes(message);
        int remainingLength = 2 + topicBytes.Length + msgBytes.Length;

        List<byte> packet = new List<byte> { 0x30 };
        do
        {
            byte encodedByte = (byte)(remainingLength % 128);
            remainingLength /= 128;
            if (remainingLength > 0) encodedByte |= 128;
            packet.Add(encodedByte);
        } while (remainingLength > 0);

        packet.Add((byte)(topicBytes.Length >> 8));
        packet.Add((byte)(topicBytes.Length & 0xFF));
        packet.AddRange(topicBytes);
        packet.AddRange(msgBytes);
        await websocket.Send(packet.ToArray());
    }

    private void ParseMqttPacket(byte[] data)
    {
        if (data.Length < 4) return;
        if ((data[0] & 0xF0) == 0x30)
        {
            int multiplier = 1;
            int value = 0;
            int index = 1;
            byte encodedByte;
            do
            {
                if (index >= data.Length) return;
                encodedByte = data[index++];
                value += (encodedByte & 127) * multiplier;
                multiplier *= 128;
            } while ((encodedByte & 128) != 0);

            if (index + 2 > data.Length) return;
            int topicLen = (data[index] << 8) | data[index + 1];
            index += 2 + topicLen;

            if (((data[0] >> 1) & 0x03) > 0) index += 2;

            if (index < data.Length)
            {
                string payload = Encoding.UTF8.GetString(data, index, data.Length - index);
                OnMqttData(payload);
            }
        }
    }

    private async void OnApplicationQuit()
    {
        if (websocket != null)
        {
            await websocket.Close();
        }
    }
}