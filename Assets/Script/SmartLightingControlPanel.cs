using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.Playables;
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

    [Header("Simulasi Sensor Lokal (Tetap Tersedia Saat ESP32 Online)")]
    [Tooltip("Tetap tampil saat MQTT aktif; input simulasi hanya menjadi preview lokal dan tidak menimpa data hardware.")]
    public GameObject simulationContainer;
    public Button btnSimGelap;
    public TMP_Text txtSimGelap;
    public Button btnSimPir;
    public TMP_Text txtSimPir;

    [Header("Simulasi Karakter Berjalan (Opsional)")]
    public GameObject prefabKarakterBerjalan;
    public AnimationClip clipJalan;
    public Avatar avatarKarakter;
    public Transform titikMulaiJalan;
    public Transform titikAkhirJalan;
    [Tooltip("Opsional: posisi boneka berbalik. Kosongkan untuk memakai posisi otomatis di dalam trigger PIR.")]
    public Transform titikBalikJalan;
    [Tooltip("Opsional: posisi boneka berhenti setelah keluar dari trigger PIR. Kosongkan untuk posisi otomatis.")]
    public Transform titikBerhentiJalan;
    [Min(0.1f)]
    public float kecepatanJalan = 2.5f;
    [Tooltip("Jarak masuk ke trigger sebelum boneka berbalik, jika titik balik tidak diisi.")]
    [Min(0.1f)]
    public float jarakMasukKePIR = 5f;
    [Tooltip("Jarak boneka berhenti di luar batas trigger, jika titik berhenti tidak diisi.")]
    [Min(0.1f)]
    public float jarakKeluarPIR = 0.8f;
    [Tooltip("Batas waktu boneka berjalan/menunggu sebelum disembunyikan. Naikkan jika rute lebih panjang.")]
    [Min(0.1f)]
    public float durasiKarakterBerjalan = 10f;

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
    private readonly HashSet<Button> hoverableButtons = new HashSet<Button>();
    private readonly HashSet<Button> hoveredButtons = new HashSet<Button>();
    private readonly Dictionary<Button, Color> buttonBaseColors = new Dictionary<Button, Color>();
    private readonly HashSet<PIRMotionTrigger> activePirTriggers = new HashSet<PIRMotionTrigger>();
    private GameObject karakterBerjalan;
    private GameObject avatarManusiaSebelumnya;
    private Renderer[] rendererKarakterBerjalan;
    private bool[] statusRendererKarakter;
    private bool modeJelajahAktif;
    private Rigidbody rigidbodyKarakterBerjalan;
    private Coroutine simulasiGerakanCoroutine;
    private PlayableGraph graphJalan;
    private AnimationClipPlayable playableJalan;
    private double waktuAnimasiJalan;
    private Vector3 posisiSpawnKarakter;
    private Quaternion rotasiSpawnKarakter;
    private bool posisiSpawnTersimpan;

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

        RegisterButtonHover(btnG1On);
        RegisterButtonHover(btnG1Off);
        RegisterButtonHover(btnG1Auto);
        RegisterButtonHover(btnG2On);
        RegisterButtonHover(btnG2Off);
        RegisterButtonHover(btnG2Auto);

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

    void RegisterButtonHover(Button button)
    {
        if (button == null || !hoverableButtons.Add(button)) return;

        Graphic targetGraphic = button.targetGraphic;
        if (targetGraphic == null)
        {
            hoverableButtons.Remove(button);
            return;
        }

        buttonBaseColors[button] = targetGraphic.color;

        EventTrigger trigger = button.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = button.gameObject.AddComponent<EventTrigger>();
        }

        if (trigger.triggers == null)
        {
            trigger.triggers = new List<EventTrigger.Entry>();
        }

        EventTrigger.Entry pointerEnter = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerEnter
        };
        pointerEnter.callback.AddListener(_ => hoveredButtons.Add(button));
        trigger.triggers.Add(pointerEnter);

        EventTrigger.Entry pointerExit = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerExit
        };
        pointerExit.callback.AddListener(_ => hoveredButtons.Remove(button));
        trigger.triggers.Add(pointerExit);
    }

    void LateUpdate()
    {
        foreach (Button button in hoverableButtons)
        {
            if (button == null || button.targetGraphic == null) continue;
            if (!buttonBaseColors.TryGetValue(button, out Color baseColor)) continue;

            button.targetGraphic.color = hoveredButtons.Contains(button)
                ? Color.Lerp(baseColor, Color.white, 0.5f)
                : baseColor;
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

    public void ToggleGedungManual(int nomorGedung)
    {
        if (manager == null)
        {
            manager = FindObjectOfType<DigitalTwinManager>();
        }

        if (manager == null)
        {
            Debug.LogError("DigitalTwinManager tidak ditemukan; saklar fisik tidak dapat mengubah mode lampu.", this);
            return;
        }

        if (nomorGedung == 1)
        {
            if (manager.IsGedung1Aktif) OnClickGedung1Off();
            else OnClickGedung1On();
        }
        else if (nomorGedung == 2)
        {
            if (manager.IsGedung2Aktif) OnClickGedung2Off();
            else OnClickGedung2On();
        }
        else
        {
            Debug.LogError($"Nomor gedung saklar tidak valid: {nomorGedung}. Gunakan 1 atau 2.", this);
        }
    }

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
        if (simulasiGerakanCoroutine != null)
        {
            StopCoroutine(simulasiGerakanCoroutine);
            SelesaikanSimulasiGerakan();
            return;
        }

        if (prefabKarakterBerjalan != null)
        {
            MulaiSimulasiGerakan();
            return;
        }

        Debug.LogWarning(
            "Prefab Karakter Berjalan belum diisi pada Smart Lighting Control Panel. Tombol PIR hanya menjalankan simulasi manual.",
            this);
        localPir = (localPir == 1) ? 0 : 1;
        if (manager != null)
        {
            manager.SetSimulasiPirDariUnity(localPir == 1);
        }
        RefreshUI();
    }

    void MulaiSimulasiGerakan()
    {
        if (manager == null)
        {
            manager = FindObjectOfType<DigitalTwinManager>();
        }

        if (manager == null)
        {
            Debug.LogError("DigitalTwinManager tidak ditemukan; simulasi jalan tidak dapat dimulai.", this);
            return;
        }

        if (titikMulaiJalan == null && manager.avatarManusiaSelasar != null)
        {
            titikMulaiJalan = manager.avatarManusiaSelasar.transform;
        }

        if (titikAkhirJalan == null)
        {
            GameObject sensorGerak = GameObject.Find("Sensor Gerak");
            if (sensorGerak != null)
            {
                titikAkhirJalan = sensorGerak.transform;
            }
        }

        if (titikMulaiJalan == null || titikAkhirJalan == null)
        {
            Debug.LogError("Titik mulai atau titik akhir karakter belum ditentukan.", this);
            return;
        }

        if (kecepatanJalan <= 0f || float.IsNaN(kecepatanJalan) || float.IsInfinity(kecepatanJalan))
        {
            Debug.LogError("Kecepatan jalan karakter harus lebih besar dari 0.", this);
            return;
        }

        if (durasiKarakterBerjalan <= 0f ||
            float.IsNaN(durasiKarakterBerjalan) ||
            float.IsInfinity(durasiKarakterBerjalan))
        {
            Debug.LogError("Durasi karakter berjalan harus lebih besar dari 0.", this);
            return;
        }

        if (jarakMasukKePIR <= 0f || float.IsNaN(jarakMasukKePIR) || float.IsInfinity(jarakMasukKePIR) ||
            jarakKeluarPIR <= 0f || float.IsNaN(jarakKeluarPIR) || float.IsInfinity(jarakKeluarPIR))
        {
            Debug.LogError("Jarak rute PIR harus lebih besar dari 0.", this);
            return;
        }

        if (!posisiSpawnTersimpan)
        {
            posisiSpawnKarakter = titikMulaiJalan.position;
            rotasiSpawnKarakter = titikMulaiJalan.rotation;
            posisiSpawnTersimpan = true;
        }

        if (karakterBerjalan == null)
        {
            avatarManusiaSebelumnya = manager.avatarManusiaSelasar;
            karakterBerjalan = Instantiate(prefabKarakterBerjalan, posisiSpawnKarakter, rotasiSpawnKarakter);
            SimpanRendererKarakter();
        }
        else
        {
            karakterBerjalan.transform.SetPositionAndRotation(posisiSpawnKarakter, rotasiSpawnKarakter);
            if (manager.avatarManusiaSelasar != karakterBerjalan)
            {
                avatarManusiaSebelumnya = manager.avatarManusiaSelasar;
            }
        }

        if (avatarManusiaSebelumnya != null)
        {
            avatarManusiaSebelumnya.SetActive(false);
        }
        manager.avatarManusiaSelasar = karakterBerjalan;
        manager.AturAvatarSimulasiBerjalan(true);
        TerapkanVisibilitasKarakter();
        SiapkanColliderKarakter();
        karakterBerjalan.SetActive(true);
        MulaiAnimasiJalan();

        Vector3 tujuan = titikAkhirJalan.position;
        tujuan.y = posisiSpawnKarakter.y;
        Vector3[] rute = BuatRuteMasukKeluarPIR(posisiSpawnKarakter, tujuan);
        activePirTriggers.Clear();
        localPir = 0;
        manager.SetSimulasiPirDariUnity(false);
        RefreshUI();
        simulasiGerakanCoroutine = StartCoroutine(JalankanRuteSimulasi(rute));
    }

    Vector3[] BuatRuteMasukKeluarPIR(Vector3 posisiAwal, Vector3 tujuanAwal)
    {
        Vector3 arah = tujuanAwal - posisiAwal;
        arah.y = 0f;
        float panjangRute = arah.magnitude;
        if (panjangRute <= 0.01f)
        {
            return new[] { tujuanAwal };
        }
        arah /= panjangRute;

        Vector3 tujuanBalikOtomatis = tujuanAwal;
        Vector3 tujuanBerhentiOtomatis = posisiAwal;
        bool rutePIRDitemukan = false;
        PIRMotionTrigger pemicuTerdekat = null;
        RaycastHit hitTerdekat = default(RaycastHit);
        float jarakMasukTerdekat = float.MaxValue;
        foreach (PIRMotionTrigger pemicu in FindObjectsOfType<PIRMotionTrigger>())
        {
            Collider colliderPemicu = pemicu.GetComponent<Collider>();
            if (colliderPemicu == null || !colliderPemicu.enabled || !colliderPemicu.isTrigger)
            {
                continue;
            }

            Vector3 posisiRay = new Vector3(posisiAwal.x, colliderPemicu.bounds.center.y, posisiAwal.z);
            Ray ray = new Ray(posisiRay, arah);
            if (colliderPemicu.Raycast(ray, out RaycastHit hit, panjangRute) &&
                hit.distance < jarakMasukTerdekat)
            {
                pemicuTerdekat = pemicu;
                hitTerdekat = hit;
                jarakMasukTerdekat = hit.distance;
            }
        }

        if (pemicuTerdekat != null)
        {
            Bounds batas = pemicuTerdekat.GetComponent<Collider>().bounds;
            float setengahPanjangSejajarRute =
                Mathf.Abs(arah.x) * batas.extents.x +
                Mathf.Abs(arah.z) * batas.extents.z;
            float jarakBatasKeluar = Vector3.Dot(batas.center - posisiAwal, arah) +
                setengahPanjangSejajarRute;
            float kedalamanYangTersedia = jarakBatasKeluar - hitTerdekat.distance - jarakKeluarPIR;
            if (kedalamanYangTersedia > 0.25f)
            {
                float kedalamanMasuk = Mathf.Min(jarakMasukKePIR, kedalamanYangTersedia);
                float jarakKeluar = Mathf.Max(0f, hitTerdekat.distance - jarakKeluarPIR);
                tujuanBalikOtomatis = posisiAwal + arah * (hitTerdekat.distance + kedalamanMasuk);
                tujuanBerhentiOtomatis = posisiAwal + arah * jarakKeluar;
                tujuanBalikOtomatis.y = posisiAwal.y;
                tujuanBerhentiOtomatis.y = posisiAwal.y;
                rutePIRDitemukan = true;
            }
        }

        bool titikRuteManualDiatur = titikBalikJalan != null || titikBerhentiJalan != null;
        if (!rutePIRDitemukan && !titikRuteManualDiatur)
        {
            return new[] { tujuanAwal };
        }

        Vector3 tujuanBalik = titikBalikJalan != null
            ? titikBalikJalan.position
            : tujuanBalikOtomatis;
        Vector3 tujuanBerhenti = titikBerhentiJalan != null
            ? titikBerhentiJalan.position
            : tujuanBerhentiOtomatis;
        tujuanBalik.y = posisiAwal.y;
        tujuanBerhenti.y = posisiAwal.y;
        return new[] { tujuanBalik, tujuanBerhenti };
    }

    void SiapkanColliderKarakter()
    {
        if (karakterBerjalan.GetComponentInChildren<Collider>(true) == null)
        {
            Vector3 skala = karakterBerjalan.transform.lossyScale;
            float skalaX = Mathf.Max(Mathf.Abs(skala.x), 0.001f);
            float skalaY = Mathf.Max(Mathf.Abs(skala.y), 0.001f);
            float skalaZ = Mathf.Max(Mathf.Abs(skala.z), 0.001f);
            CapsuleCollider capsule = karakterBerjalan.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f / skalaY;
            capsule.radius = 0.35f / Mathf.Max(skalaX, skalaZ);
            capsule.center = new Vector3(0f, 0.9f / skalaY, 0f);
        }

        rigidbodyKarakterBerjalan = karakterBerjalan.GetComponent<Rigidbody>();
        if (rigidbodyKarakterBerjalan == null)
        {
            rigidbodyKarakterBerjalan = karakterBerjalan.AddComponent<Rigidbody>();
        }

        rigidbodyKarakterBerjalan.isKinematic = true;
        rigidbodyKarakterBerjalan.useGravity = false;
    }

    void MulaiAnimasiJalan()
    {
        if (clipJalan == null)
        {
            Debug.LogWarning("Clip Jalan belum diisi; karakter akan bergerak tanpa animasi berjalan.", this);
            return;
        }

        Animator animator = karakterBerjalan.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            animator = karakterBerjalan.AddComponent<Animator>();
        }

        if (animator.avatar == null && avatarKarakter != null)
        {
            animator.avatar = avatarKarakter;
        }

        if (animator.avatar == null)
        {
            Debug.LogWarning("Avatar karakter belum diisi; periksa rig model Walking sebelum memakai animasi.", this);
        }

        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        StopAnimasiJalan();
        graphJalan = PlayableGraph.Create("Simulasi Karakter Berjalan");
        playableJalan = AnimationClipPlayable.Create(graphJalan, clipJalan);
        playableJalan.SetSpeed(0);
        waktuAnimasiJalan = 0;
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graphJalan, "Animasi Jalan", animator);
        output.SetSourcePlayable(playableJalan);
        graphJalan.Play();
    }

    IEnumerator JalankanRuteSimulasi(Vector3[] rute)
    {
        float waktuMulai = Time.time;
        float durasi = durasiKarakterBerjalan;
        yield return new WaitForFixedUpdate();

        foreach (Vector3 tujuan in rute)
        {
            while (Vector3.Distance(karakterBerjalan.transform.position, tujuan) > 0.05f &&
                Time.time - waktuMulai < durasi)
            {
                if (playableJalan.IsValid() && clipJalan != null && clipJalan.length > 0f)
                {
                    waktuAnimasiJalan = (waktuAnimasiJalan + Time.fixedDeltaTime) % clipJalan.length;
                    playableJalan.SetTime(waktuAnimasiJalan);
                }

                Vector3 arah = tujuan - karakterBerjalan.transform.position;
                arah.y = 0f;
                if (arah.sqrMagnitude > 0.0001f)
                {
                    Quaternion arahHadap = Quaternion.LookRotation(arah.normalized, Vector3.up);
                    Quaternion rotasiBaru = Quaternion.RotateTowards(
                        karakterBerjalan.transform.rotation,
                        arahHadap,
                        540f * Time.fixedDeltaTime);
                    rigidbodyKarakterBerjalan.MoveRotation(rotasiBaru);
                }

                Vector3 posisiBaru = Vector3.MoveTowards(
                    karakterBerjalan.transform.position,
                    tujuan,
                    kecepatanJalan * Time.fixedDeltaTime);
                rigidbodyKarakterBerjalan.MovePosition(posisiBaru);
                yield return new WaitForFixedUpdate();
            }

            if (Time.time - waktuMulai >= durasi)
            {
                break;
            }

            if (Vector3.Distance(karakterBerjalan.transform.position, tujuan) <= 0.05f)
            {
                rigidbodyKarakterBerjalan.position = tujuan;
            }
        }

        StopAnimasiJalan();
        float sisaDurasi = durasi - (Time.time - waktuMulai);
        if (sisaDurasi > 0f)
        {
            yield return new WaitForSeconds(sisaDurasi);
        }

        SelesaikanSimulasiGerakan();
    }

    public void AturModeJelajah(bool aktif)
    {
        modeJelajahAktif = aktif;
        if (karakterBerjalan != null && rendererKarakterBerjalan == null)
        {
            SimpanRendererKarakter();
        }
        TerapkanVisibilitasKarakter();
    }

    void SimpanRendererKarakter()
    {
        rendererKarakterBerjalan = karakterBerjalan.GetComponentsInChildren<Renderer>(true);
        statusRendererKarakter = new bool[rendererKarakterBerjalan.Length];
        for (int i = 0; i < rendererKarakterBerjalan.Length; i++)
        {
            statusRendererKarakter[i] = rendererKarakterBerjalan[i].enabled;
        }
    }

    void TerapkanVisibilitasKarakter()
    {
        if (rendererKarakterBerjalan == null || statusRendererKarakter == null)
        {
            return;
        }

        for (int i = 0; i < rendererKarakterBerjalan.Length; i++)
        {
            if (rendererKarakterBerjalan[i] != null)
            {
                rendererKarakterBerjalan[i].enabled = !modeJelajahAktif && statusRendererKarakter[i];
            }
        }
    }

    void SelesaikanSimulasiGerakan()
    {
        StopAnimasiJalan();

        if (karakterBerjalan != null)
        {
            PIRMotionTrigger[] pemicuPir = FindObjectsOfType<PIRMotionTrigger>();
            foreach (PIRMotionTrigger pemicu in pemicuPir)
            {
                pemicu.LepaskanPemain(karakterBerjalan.transform);
            }
        }

        if (manager != null)
        {
            manager.AturAvatarSimulasiBerjalan(false);
            if (manager.avatarManusiaSelasar == karakterBerjalan)
            {
                manager.avatarManusiaSelasar = avatarManusiaSebelumnya;
            }
        }

        if (karakterBerjalan != null)
        {
            karakterBerjalan.SetActive(false);
        }
        avatarManusiaSebelumnya = null;
        SetStatusPirLokal(activePirTriggers.Count > 0 ? 1 : 0);
        simulasiGerakanCoroutine = null;
    }

    public void SetPirDariTrigger(PIRMotionTrigger sumber, bool terdeteksi)
    {
        if (manager == null)
        {
            manager = FindObjectOfType<DigitalTwinManager>();
        }

        if (manager == null)
        {
            Debug.LogError("DigitalTwinManager tidak ditemukan; trigger PIR tidak dapat mengubah status sensor.", this);
            return;
        }

        if (terdeteksi)
        {
            activePirTriggers.Add(sumber);
        }
        else
        {
            activePirTriggers.Remove(sumber);
        }

        SetStatusPirLokal(activePirTriggers.Count > 0 ? 1 : 0);
    }

    void SetStatusPirLokal(int status)
    {
        localPir = status;
        if (manager != null)
        {
            manager.SetSimulasiPirDariUnity(localPir == 1);
        }
        RefreshUI();
    }

    void StopAnimasiJalan()
    {
        if (graphJalan.IsValid())
        {
            graphJalan.Stop();
            graphJalan.Destroy();
        }
        playableJalan = default(AnimationClipPlayable);
        waktuAnimasiJalan = 0;
    }

    void OnDestroy()
    {
        StopAnimasiJalan();
        if (manager != null)
        {
            manager.AturAvatarSimulasiBerjalan(false);
        }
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
            if (manager.IsMqttConnected && manager.SudahTerimaDataMqtt)
            {
                txtKoneksiBadge.text = "ESP32 Aktif";
                txtKoneksiBadge.color = new Color(0.32f, 0.90f, 0.52f, 1f);
            }
            else if (manager.IsMqttConnected)
            {
                txtKoneksiBadge.text = "Broker OK";
                txtKoneksiBadge.color = new Color(0.98f, 0.80f, 0.25f, 1f);
            }
            else if (manager.SudahTerimaDataMqtt)
            {
                txtKoneksiBadge.text = "Data Lama";
                txtKoneksiBadge.color = new Color(0.98f, 0.55f, 0.25f, 1f);
            }
            else if (manager.StatusKoneksi == "Terputus" || manager.StatusKoneksi == "Error Koneksi")
            {
                txtKoneksiBadge.text = "Terputus";
                txtKoneksiBadge.color = new Color(0.98f, 0.45f, 0.40f, 1f);
            }
            else
            {
                txtKoneksiBadge.text = manager.StatusKoneksi == "Menghubungkan..." ? "Menghubungkan" : "Lokal";
                txtKoneksiBadge.color = new Color(0.75f, 0.80f, 0.88f, 1f);
            }
        }

        SmartLightingData data = manager.CurrentData;
        if (data == null)
        {
            if (txtMonitoringInfo != null)
            {
                txtMonitoringInfo.text =
                    $"BH1750: -- lx  |  PIR: --\n" +
                    $"Gedung 1 nyala: {manager.DurasiNyalaGedung1}\n" +
                    $"Gedung 2 nyala: {manager.DurasiNyalaGedung2}\n" +
                    $"Koneksi: {manager.StatusKoneksi}";
            }
            bool siang = manager.ApakahTerkunciMatiKarenaSiang;
            SetBuildingVisual(txtStatusG1, btnG1On, btnG1Off, btnG1Auto, false, siang ? "SIANG" : "AUTO", 0f, "AUTO");
            SetBuildingVisual(txtStatusG2, btnG2On, btnG2Off, btnG2Auto, false, siang ? "SIANG" : "AUTO", 0f, "AUTO");
            return;
        }

        if (manager.HardwareMqttAktif)
        {
            localGelap = manager.SimulasiLokalGelap;
            localPir = manager.SimulasiLokalPir;
        }
        else
        {
            localGelap = data.isGelap;
            localPir = data.pir;
        }

        if (txtMonitoringInfo != null)
        {
            string kondisiCahaya = data.isGelap ? "GELAP" : "TERANG";
            string kondisiPir = data.pirSimulasi
                ? (data.pir == 1 ? "GERAKAN FISIK + UNITY" : "SIMULASI UNITY")
                : (data.pir == 1 ? "ADA GERAKAN" : (data.latch ? "TAHAN 5s (LATCH)" : "DIAM / KOSONG"));
            txtMonitoringInfo.text =
                $"BH1750: {data.lux} lx ({kondisiCahaya})\n" +
                $"PIR SAW: {kondisiPir}\n" +
                $"Gedung 1 nyala: {manager.DurasiNyalaGedung1}\n" +
                $"Gedung 2 nyala: {manager.DurasiNyalaGedung2}\n" +
                $"Koneksi: {manager.StatusKoneksi}";
        }

        string modeG1 = data.gedung1 != null ? data.gedung1.mode : "AUTO";
        string modeG2 = data.gedung2 != null ? data.gedung2.mode : "AUTO";
        bool terkunciSiang = manager.ApakahTerkunciMatiKarenaSiang;

        SetBuildingVisual(txtStatusG1, btnG1On, btnG1Off, btnG1Auto, manager.IsGedung1Aktif, terkunciSiang ? "SIANG" : modeG1, terkunciSiang ? 0f : manager.SisaWaktuTimeout, modeG1);
        SetBuildingVisual(txtStatusG2, btnG2On, btnG2Off, btnG2Auto, manager.IsGedung2Aktif, terkunciSiang ? "SIANG" : modeG2, 0f, modeG2);

        if (txtSimGelap != null)
        {
            txtSimGelap.text = manager.HardwareMqttAktif
                ? (localGelap ? "SIM: GELAP" : "SIM: TERANG")
                : (localGelap ? "Ruangan: GELAP" : "Ruangan: TERANG");
        }
        if (txtSimPir != null)
        {
            txtSimPir.text = manager.HardwareMqttAktif
                ? ((localPir == 1) ? "SIM: GERAKAN" : "SIM: DIAM")
                : ((localPir == 1) ? "PIR: GERAKAN" : "PIR: DIAM");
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

        bool mqttOnline = manager != null && manager.HardwareMqttAktif;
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
            if (hoverableButtons.Contains(btn))
            {
                buttonBaseColors[btn] = color;
            }
            img.color = color;
        }
    }
}
