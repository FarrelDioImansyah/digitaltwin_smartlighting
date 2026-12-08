using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

public class SmartLightingControlPanel : MonoBehaviour
{
    [Header("Referensi Utama")]
    public DigitalTwinManager manager;
    public DayNightAtmosphereController atmosphere;

    [Header("Panel & Toggle Minimize (Opsional)")]
    [Tooltip("Objek isi panel yang ingin disembunyikan/ditampilkan saat tombol toggle diklik")]
    public GameObject panelBody;
    public Button btnTogglePanel;
    public TMP_Text txtToggleBtn;
    public bool mulaiTerbuka = true;

    [Header("UI Monitoring (Opsional)")]
    public TMP_Text txtKoneksiBadge;
    public TMP_Text txtMonitoringInfo;

    [Header("Kontrol Gedung 1 (Koridor SAW)")]
    public TMP_Text txtStatusG1;
    public Button btnG1On;
    public Button btnG1Off;
    public Button btnG1Auto;
    public string cmdGedung1On = "G1_ON";
    public string cmdGedung1Off = "G1_OFF";
    public string cmdGedung1Auto = "G1_AUTO";

    [Header("Kontrol Gedung 2 (Pasca)")]
    public TMP_Text txtStatusG2;
    public Button btnG2On;
    public Button btnG2Off;
    public Button btnG2Auto;
    public string cmdGedung2On = "G2_ON";
    public string cmdGedung2Off = "G2_OFF";
    public string cmdGedung2Auto = "G2_AUTO";

    [Header("Kontrol Suasana Siang & Malam (Opsional)")]
    public TMP_Text txtInfoWaktu;
    public Slider sliderWaktu;
    public Button btnWaktuSiang;
    public Button btnWaktuSore;
    public Button btnWaktuMalam;
    public Button btnSiklusWaktu;
    public TMP_Text txtSiklusWaktu;

    [Header("Simulasi Sensor Lokal (Opsional, Saat ESP32 Offline)")]
    public GameObject simulationContainer;
    public Button btnSimGelap;
    public TMP_Text txtSimGelap;
    public Button btnSimPir;
    public TMP_Text txtSimPir;

    [Header("Highlight Warna Tombol (Opsional)")]
    public bool ubahWarnaTombolAktif = true;
    public Color warnaTombolNormal = new Color(0.21f, 0.26f, 0.35f, 1f);
    public Color warnaAktifOn = new Color(0.90f, 0.62f, 0.12f, 1f);
    public Color warnaAktifOff = new Color(0.75f, 0.24f, 0.24f, 1f);
    public Color warnaAktifAuto = new Color(0.14f, 0.58f, 0.82f, 1f);
    public Color warnaAktifSore = new Color(0.92f, 0.45f, 0.18f, 1f);
    public Color warnaAktifMalam = new Color(0.28f, 0.36f, 0.78f, 1f);
    public Color warnaAktifSiklus = new Color(0.18f, 0.68f, 0.44f, 1f);

    private bool isPanelOpen;
    private bool localGelap = true;
    private int localPir = 0;

    void Start()
    {
        if (manager == null)
        {
            manager = FindObjectOfType<DigitalTwinManager>();
        }
        if (atmosphere == null)
        {
            atmosphere = manager != null && manager.atmosphereController != null
                ? manager.atmosphereController
                : FindObjectOfType<DayNightAtmosphereController>();

            if (atmosphere == null && manager != null)
            {
                atmosphere = manager.gameObject.AddComponent<DayNightAtmosphereController>();
                atmosphere.manager = manager;
                manager.atmosphereController = atmosphere;
            }
        }

        isPanelOpen = mulaiTerbuka;
        ApplyPanelOpenState();
        RegisterButtonListeners();
        RefreshUI();
    }

    void Update()
    {
        RefreshUI();
    }

    void RegisterButtonListeners()
    {
        BindButton(btnTogglePanel, TogglePanel, nameof(TogglePanel));

        BindButton(btnG1On, OnClickGedung1On, nameof(OnClickGedung1On));
        BindButton(btnG1Off, OnClickGedung1Off, nameof(OnClickGedung1Off));
        BindButton(btnG1Auto, OnClickGedung1Auto, nameof(OnClickGedung1Auto));

        BindButton(btnG2On, OnClickGedung2On, nameof(OnClickGedung2On));
        BindButton(btnG2Off, OnClickGedung2Off, nameof(OnClickGedung2Off));
        BindButton(btnG2Auto, OnClickGedung2Auto, nameof(OnClickGedung2Auto));

        BindButton(btnSimGelap, ToggleSimulasiGelap, nameof(ToggleSimulasiGelap));
        BindButton(btnSimPir, ToggleSimulasiPir, nameof(ToggleSimulasiPir));

        BindButton(btnWaktuSiang, OnClickWaktuSiang, nameof(OnClickWaktuSiang));
        BindButton(btnWaktuSore, OnClickWaktuSore, nameof(OnClickWaktuSore));
        BindButton(btnWaktuMalam, OnClickWaktuMalam, nameof(OnClickWaktuMalam));
        BindButton(btnSiklusWaktu, OnClickToggleSiklusWaktu, nameof(OnClickToggleSiklusWaktu));

        if (sliderWaktu != null)
        {
            sliderWaktu.minValue = 0f;
            sliderWaktu.maxValue = 24f;
            sliderWaktu.onValueChanged.RemoveListener(OnSliderWaktuChanged);
            if (!HasPersistentSliderListener(sliderWaktu, nameof(OnSliderWaktuChanged)))
            {
                sliderWaktu.onValueChanged.AddListener(OnSliderWaktuChanged);
            }
        }
    }

    void BindButton(Button btn, UnityAction action, string methodName)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(action);
        if (!HasPersistentListener(btn, methodName))
        {
            btn.onClick.AddListener(action);
        }
    }

    bool HasPersistentListener(Button btn, string methodName)
    {
        int count = btn.onClick.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            if (btn.onClick.GetPersistentTarget(i) == this &&
                btn.onClick.GetPersistentMethodName(i) == methodName)
            {
                return true;
            }
        }
        return false;
    }

    bool HasPersistentSliderListener(Slider slider, string methodName)
    {
        int count = slider.onValueChanged.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            if (slider.onValueChanged.GetPersistentTarget(i) == this &&
                slider.onValueChanged.GetPersistentMethodName(i) == methodName)
            {
                return true;
            }
        }
        return false;
    }

    // ===== FUNGSI PUBLIK (Bisa langsung di-bind lewat Button OnClick di Inspector) =====
    public void TogglePanel()
    {
        isPanelOpen = !isPanelOpen;
        ApplyPanelOpenState();
    }

    public void OnClickGedung1On() => Kendalikan(1, "MAN-ON", cmdGedung1On);
    public void OnClickGedung1Off() => Kendalikan(1, "MAN-OFF", cmdGedung1Off);
    public void OnClickGedung1Auto() => Kendalikan(1, "AUTO", cmdGedung1Auto);

    public void OnClickGedung2On() => Kendalikan(2, "MAN-ON", cmdGedung2On);
    public void OnClickGedung2Off() => Kendalikan(2, "MAN-OFF", cmdGedung2Off);
    public void OnClickGedung2Auto() => Kendalikan(2, "AUTO", cmdGedung2Auto);

    public void OnClickWaktuSiang()
    {
        EnsureAtmosphere();
        if (atmosphere != null) atmosphere.SetSiang();
        RefreshUI();
    }

    public void OnClickWaktuSore()
    {
        EnsureAtmosphere();
        if (atmosphere != null) atmosphere.SetSore();
        RefreshUI();
    }

    public void OnClickWaktuMalam()
    {
        EnsureAtmosphere();
        if (atmosphere != null) atmosphere.SetMalam();
        RefreshUI();
    }

    public void OnClickToggleSiklusWaktu()
    {
        EnsureAtmosphere();
        if (atmosphere != null) atmosphere.ToggleSiklusAtauSensor();
        RefreshUI();
    }

    public void OnSliderWaktuChanged(float jamBaru)
    {
        EnsureAtmosphere();
        if (atmosphere != null)
        {
            atmosphere.siklusOtomatis = false;
            atmosphere.SetJamLangsung(jamBaru);
        }
        RefreshUI();
    }

    void EnsureAtmosphere()
    {
        if (atmosphere == null)
        {
            atmosphere = FindObjectOfType<DayNightAtmosphereController>();
        }
    }

    public void ToggleSimulasiGelap()
    {
        localGelap = !localGelap;
        if (manager != null)
        {
            manager.SimulasikanSensorLokal(localGelap, localPir);
        }
        RefreshUI();
    }

    public void ToggleSimulasiPir()
    {
        localPir = (localPir == 1) ? 0 : 1;
        if (manager != null)
        {
            manager.SimulasikanSensorLokal(localGelap, localPir);
        }
        RefreshUI();
    }

    void Kendalikan(int gedung, string modeTarget, string mqttCmd)
    {
        if (manager == null) return;
        manager.KendalikanGedung(gedung, modeTarget, mqttCmd);
        RefreshUI();
    }

    void ApplyPanelOpenState()
    {
        if (panelBody != null && panelBody.activeSelf != isPanelOpen)
        {
            panelBody.SetActive(isPanelOpen);
            RebuildParentLayout(panelBody.transform);
        }
        if (txtToggleBtn != null)
        {
            txtToggleBtn.text = isPanelOpen ? "-" : "+";
        }
    }

    void RebuildParentLayout(Transform childTransform)
    {
        if (childTransform == null || childTransform.parent == null) return;
        RectTransform parentRect = childTransform.parent as RectTransform;
        if (parentRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
        }
    }

    void RefreshUI()
    {
        RefreshAtmosphereUI();
        if (manager == null) return;

        if (txtKoneksiBadge != null)
        {
            if (manager.SudahTerimaDataMqtt)
            {
                txtKoneksiBadge.text = "ESP32 Aktif";
                txtKoneksiBadge.color = new Color(0.32f, 0.90f, 0.52f, 1f);
            }
            else if (manager.IsMqttConnected)
            {
                txtKoneksiBadge.text = "Broker OK";
                txtKoneksiBadge.color = new Color(0.98f, 0.80f, 0.25f, 1f);
            }
            else
            {
                txtKoneksiBadge.text = "Lokal";
                txtKoneksiBadge.color = new Color(0.75f, 0.80f, 0.88f, 1f);
            }
        }

        if (simulationContainer != null)
        {
            bool showSim = !manager.SudahTerimaDataMqtt;
            if (simulationContainer.activeSelf != showSim)
            {
                simulationContainer.SetActive(showSim);
                RebuildParentLayout(simulationContainer.transform);
            }
        }

        SmartLightingData data = manager.CurrentData;
        if (data == null)
        {
            if (txtMonitoringInfo != null)
            {
                txtMonitoringInfo.text = $"Koneksi: {manager.StatusKoneksi}\nLux: -- lx  |  PIR: --";
            }
            bool siang = manager.ApakahTerkunciMatiKarenaSiang;
            SetBuildingVisual(txtStatusG1, btnG1On, btnG1Off, btnG1Auto, false, siang ? "SIANG" : "AUTO", 0f, "AUTO");
            SetBuildingVisual(txtStatusG2, btnG2On, btnG2Off, btnG2Auto, false, siang ? "SIANG" : "AUTO", 0f, "AUTO");
            return;
        }

        localGelap = data.isGelap;
        localPir = data.pir;

        if (txtMonitoringInfo != null)
        {
            string kondisiCahaya = data.isGelap ? "GELAP" : "TERANG";
            string kondisiPir = data.pir == 1
                ? "ADA GERAKAN"
                : (data.latch ? "TAHAN 5s (LATCH)" : "DIAM / KOSONG");
            txtMonitoringInfo.text = $"BH1750: {data.lux} lx ({kondisiCahaya})\nPIR SAW: {kondisiPir}\nKoneksi: {manager.StatusKoneksi}";
        }

        string modeG1 = data.gedung1 != null ? data.gedung1.mode : "AUTO";
        string modeG2 = data.gedung2 != null ? data.gedung2.mode : "AUTO";
        bool terkunciSiang = manager.ApakahTerkunciMatiKarenaSiang;

        SetBuildingVisual(txtStatusG1, btnG1On, btnG1Off, btnG1Auto, manager.IsGedung1Aktif, terkunciSiang ? "SIANG" : modeG1, terkunciSiang ? 0f : manager.SisaWaktuTimeout, modeG1);
        SetBuildingVisual(txtStatusG2, btnG2On, btnG2Off, btnG2Auto, manager.IsGedung2Aktif, terkunciSiang ? "SIANG" : modeG2, 0f, modeG2);

        if (txtSimGelap != null)
        {
            txtSimGelap.text = localGelap ? "Ruangan: GELAP" : "Ruangan: TERANG";
        }
        if (txtSimPir != null)
        {
            txtSimPir.text = (localPir == 1) ? "PIR: GERAKAN" : "PIR: DIAM";
        }
        if (ubahWarnaTombolAktif)
        {
            SetButtonImageColor(btnSimGelap, localGelap ? warnaTombolNormal : warnaAktifOn);
            SetButtonImageColor(btnSimPir, (localPir == 1) ? warnaAktifAuto : warnaTombolNormal);
        }
    }

    void RefreshAtmosphereUI()
    {
        if (atmosphere == null)
        {
            atmosphere = manager != null ? manager.atmosphereController : null;
            if (atmosphere == null) return;
        }

        bool mqttOnline = manager != null && manager.SudahTerimaDataMqtt;
        bool syncSensorAktif = mqttOnline && atmosphere.ikutiSensorBH1750SaatOnline;
        bool autoAktif = mqttOnline ? syncSensorAktif : atmosphere.siklusOtomatis;

        string fase = atmosphere.NamaFaseWaktu;
        if (txtInfoWaktu != null)
        {
            string tagMode = mqttOnline
                ? (syncSensorAktif ? " • BH1750" : " • Manual")
                : (atmosphere.siklusOtomatis ? " • Siklus" : "");
            txtInfoWaktu.text = $"{fase} ({atmosphere.JamTerformat}){tagMode}";
        }

        if (sliderWaktu != null)
        {
            sliderWaktu.SetValueWithoutNotify(atmosphere.jamSekarang);
        }

        if (txtSiklusWaktu != null)
        {
            if (mqttOnline)
            {
                txtSiklusWaktu.text = "BH1750";
            }
            else
            {
                txtSiklusWaktu.text = atmosphere.siklusOtomatis ? "AUTO:ON" : "AUTO";
            }
        }

        if (ubahWarnaTombolAktif)
        {
            bool isSiangOrPagi = (fase == "Siang" || fase == "Pagi");
            bool isSore = (fase == "Sore");
            bool isMalam = (fase == "Malam");

            SetButtonImageColor(btnWaktuSiang, isSiangOrPagi ? warnaAktifOn : warnaTombolNormal);
            SetButtonImageColor(btnWaktuSore, isSore ? warnaAktifSore : warnaTombolNormal);
            SetButtonImageColor(btnWaktuMalam, isMalam ? warnaAktifMalam : warnaTombolNormal);
            SetButtonImageColor(btnSiklusWaktu, autoAktif ? warnaAktifSiklus : warnaTombolNormal);
        }
    }

    void SetBuildingVisual(TMP_Text statusText, Button btnOn, Button btnOff, Button btnAuto, bool isOn, string displayBadge, float sisaTimer, string activeModeBtn)
    {
        if (statusText != null)
        {
            string timerInfo = (sisaTimer > 0f) ? $" ({sisaTimer:F1}s)" : "";
            statusText.text = $"{(isOn ? "ON" : "OFF")} [{displayBadge}]{timerInfo}";
        }

        if (ubahWarnaTombolAktif)
        {
            SetButtonImageColor(btnOn, (activeModeBtn == "MAN-ON" && isOn) ? warnaAktifOn : warnaTombolNormal);
            SetButtonImageColor(btnOff, (activeModeBtn == "MAN-OFF") ? warnaAktifOff : warnaTombolNormal);
            SetButtonImageColor(btnAuto, (activeModeBtn == "AUTO") ? warnaAktifAuto : warnaTombolNormal);
        }
    }

    void SetButtonImageColor(Button btn, Color color)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.color = color;
        }
    }
}
