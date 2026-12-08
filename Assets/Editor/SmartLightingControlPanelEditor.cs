using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[CustomEditor(typeof(SmartLightingControlPanel))]
public class SmartLightingControlPanelEditor : Editor
{
    private const string PanelRootName = "Panel_SmartLighting";

    public override void OnInspectorGUI()
    {
        SmartLightingControlPanel panel = (SmartLightingControlPanel)target;

        EditorGUILayout.Space(4);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Canvas Panel Builder & Suasana Siang/Malam", EditorStyles.boldLabel);

        DigitalTwinManager activeMgr = panel.manager != null ? panel.manager : Object.FindObjectOfType<DigitalTwinManager>();
        if (SmartLightingLampRestorer.IsMissingFullLampSetup(activeMgr))
        {
            EditorGUILayout.HelpBox(
                "Tatanan 16 Lampu SAW & Lampu Pasca ditemukan di backup Git Stash! Klik tombol hijau ini untuk mengembalikannya ke scene.",
                MessageType.Warning
            );
            GUI.backgroundColor = new Color(0.22f, 0.82f, 0.45f, 1f);
            if (GUILayout.Button("Pulihkan 16 Lampu SAW & Lampu Pasca (Dari Backup Stash)", GUILayout.Height(32)))
            {
                SmartLightingLampRestorer.RestoreAllLamps(activeMgr);
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.Space(4);
        }

        bool lengkap = IsReferencesComplete(panel);
        EditorGUILayout.HelpBox(
            lengkap
                ? "Semua komponen Panel Kontrol & Suasana Siang/Malam sudah terhubung ke Canvas."
                : "Klik tombol biru di bawah untuk membuat/memperbarui Panel UI di Canvas (lengkap dengan kontrol Lampu Gedung + Suasana Siang/Sore/Malam & Slider Jam).",
            lengkap ? MessageType.Info : MessageType.Warning
        );

        GUI.backgroundColor = new Color(0.20f, 0.72f, 0.95f, 1f);
        if (GUILayout.Button("Setup / Buat Panel UI Otomatis di Canvas", GUILayout.Height(34)))
        {
            SetupPanelOnCanvas(panel);
        }

        GUI.backgroundColor = Color.white;
        if (GUILayout.Button("Auto-Bind Referensi dari Child Canvas", GUILayout.Height(24)))
        {
            AutoBindExistingChildren(panel);
        }

        // Tombol Preview Cepat Siang / Sore / Malam langsung di Scene & Game View
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Preview Cepat Suasana di Scene:", EditorStyles.miniBoldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Pagi (06:15)")) PreviewTime(panel, 6.25f);
        if (GUILayout.Button("Siang (12:30)")) PreviewTime(panel, 12.5f);
        if (GUILayout.Button("Sore (17:35)")) PreviewTime(panel, 17.6f);
        if (GUILayout.Button("Malam (21:30)")) PreviewTime(panel, 21.5f);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(6);

        DrawDefaultInspector();
    }

    private static void PreviewTime(SmartLightingControlPanel panel, float hour)
    {
        DayNightAtmosphereController atmo = EnsureAtmosphereController(panel != null ? panel.manager : null);
        if (panel != null && panel.atmosphere == null)
        {
            Undo.RecordObject(panel, "Assign Atmosphere Reference");
            panel.atmosphere = atmo;
            EditorUtility.SetDirty(panel);
        }
        if (atmo != null)
        {
            Undo.RecordObject(atmo, "Preview Suasana Waktu");
            atmo.siklusOtomatis = false;
            atmo.SetJamLangsung(hour);
            if (panel != null && panel.sliderWaktu != null)
            {
                panel.sliderWaktu.SetValueWithoutNotify(hour);
            }
            EditorUtility.SetDirty(atmo);
            SceneView.RepaintAll();
        }
    }

    [MenuItem("Tools/Smart Lighting/Setup Panel Kontrol di Canvas")]
    public static void MenuSetupPanel()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            canvas = CreateDefaultCanvas();
        }

        EnsureEventSystem();

        SmartLightingControlPanel controller = Object.FindObjectOfType<SmartLightingControlPanel>();
        if (controller == null)
        {
            controller = Undo.AddComponent<SmartLightingControlPanel>(canvas.gameObject);
        }

        SetupPanelOnCanvas(controller);
    }

    [MenuItem("GameObject/UI/Smart Lighting Control Panel", false, 10)]
    public static void HierarchyContextSetupPanel(MenuCommand menuCommand)
    {
        GameObject contextObj = menuCommand.context as GameObject;
        Canvas canvas = contextObj != null ? contextObj.GetComponentInParent<Canvas>() : null;
        if (canvas == null)
        {
            canvas = Object.FindObjectOfType<Canvas>();
        }
        if (canvas == null)
        {
            canvas = CreateDefaultCanvas();
        }

        EnsureEventSystem();

        SmartLightingControlPanel controller = canvas.GetComponent<SmartLightingControlPanel>();
        if (controller == null)
        {
            controller = Object.FindObjectOfType<SmartLightingControlPanel>();
        }
        if (controller == null)
        {
            controller = Undo.AddComponent<SmartLightingControlPanel>(canvas.gameObject);
        }

        SetupPanelOnCanvas(controller);
    }

    private static bool IsReferencesComplete(SmartLightingControlPanel p)
    {
        return p != null &&
               p.panelBody != null &&
               p.btnTogglePanel != null &&
               p.txtMonitoringInfo != null &&
               p.btnG1On != null && p.btnG1Off != null && p.btnG1Auto != null &&
               p.btnG2On != null && p.btnG2Off != null && p.btnG2Auto != null &&
               p.sliderWaktu != null &&
               p.btnWaktuSiang != null && p.btnWaktuSore != null && p.btnWaktuMalam != null;
    }

    private static DayNightAtmosphereController EnsureAtmosphereController(DigitalTwinManager manager)
    {
        if (manager == null)
        {
            manager = Object.FindObjectOfType<DigitalTwinManager>();
        }

        DayNightAtmosphereController atmo = Object.FindObjectOfType<DayNightAtmosphereController>();
        if (atmo == null)
        {
            GameObject host = manager != null ? manager.gameObject : new GameObject("DayNightAtmosphere");
            if (manager == null)
            {
                Undo.RegisterCreatedObjectUndo(host, "Create DayNightAtmosphere");
            }
            atmo = Undo.AddComponent<DayNightAtmosphereController>(host);
        }

        if (manager != null)
        {
            atmo.manager = manager;
            Undo.RecordObject(manager, "Sync DigitalTwinManager with ESP32-S3 Settings");
            manager.atmosphereController = atmo;
            manager.sinkronSuasanaDariSensorMqtt = true;
            if (Mathf.Approximately(manager.durasiTimeoutGerakan, 10f))
            {
                manager.durasiTimeoutGerakan = 5f; // Sesuai MOTION_HOLD_MS = 5000 di ESP32-S3
            }
            EditorUtility.SetDirty(manager);
        }

        return atmo;
    }

    public static void SetupPanelOnCanvas(SmartLightingControlPanel controller)
    {
        if (controller == null) return;

        Canvas canvas = controller.GetComponent<Canvas>();
        if (canvas == null) canvas = controller.GetComponentInParent<Canvas>();
        if (canvas == null) canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) canvas = CreateDefaultCanvas();

        EnsureEventSystem();

        if (controller.manager == null)
        {
            controller.manager = Object.FindObjectOfType<DigitalTwinManager>();
        }
        DayNightAtmosphereController atmosphere = EnsureAtmosphereController(controller.manager);

        Transform existingPanel = canvas.transform.Find(PanelRootName);
        if (existingPanel != null)
        {
            bool rebuild = EditorUtility.DisplayDialog(
                "Perbarui Panel di Canvas",
                $"Objek '{PanelRootName}' sudah ada di dalam Canvas.\nIngin memperbarui / membuat ulang panel lengkap dengan kontrol Siang & Malam?",
                "Perbarui Panel",
                "Batal"
            );
            if (!rebuild) return;

            Undo.DestroyObjectImmediate(existingPanel.gameObject);
        }

        Sprite roundedSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        }

        // ===== 1. ROOT PANEL (Pojok Kanan Atas Canvas) =====
        GameObject panelRoot = CreateUIObject(PanelRootName, canvas.transform);
        Undo.RegisterCreatedObjectUndo(panelRoot, "Setup Smart Lighting Panel");

        RectTransform rootRect = panelRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(1f, 1f);
        rootRect.anchorMax = new Vector2(1f, 1f);
        rootRect.pivot = new Vector2(1f, 1f);
        rootRect.anchoredPosition = new Vector2(-18f, -18f);
        rootRect.sizeDelta = new Vector2(320f, 0f);

        AddCardImage(panelRoot, roundedSprite, new Color(0.08f, 0.11f, 0.17f, 0.93f));

        VerticalLayoutGroup rootLayout = panelRoot.AddComponent<VerticalLayoutGroup>();
        rootLayout.padding = new RectOffset(14, 14, 12, 14);
        rootLayout.spacing = 9f;
        rootLayout.childAlignment = TextAnchor.UpperLeft;
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;

        ContentSizeFitter rootFitter = panelRoot.AddComponent<ContentSizeFitter>();
        rootFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        rootFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ===== 2. HEADER (Judul + Badge Koneksi + Tombol Minimize) =====
        GameObject headerObj = CreateUIObject("Header", panelRoot.transform);
        HorizontalLayoutGroup headerLayout = headerObj.AddComponent<HorizontalLayoutGroup>();
        headerLayout.spacing = 8f;
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        LayoutElement headerLE = headerObj.AddComponent<LayoutElement>();
        headerLE.minHeight = 28f;
        headerLE.preferredHeight = 28f;

        TextMeshProUGUI txtTitle = CreateText(
            "Txt_Title",
            headerObj.transform,
            font,
            "SMART LIGHTING",
            14f,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.MidlineLeft
        );
        txtTitle.enableWordWrapping = false;
        LayoutElement titleLE = txtTitle.gameObject.AddComponent<LayoutElement>();
        titleLE.flexibleWidth = 1f;
        titleLE.minHeight = 24f;

        GameObject badgeObj = CreateUIObject("Badge_Koneksi", headerObj.transform);
        AddCardImage(badgeObj, roundedSprite, new Color(0.14f, 0.19f, 0.27f, 1f));
        LayoutElement badgeLE = badgeObj.AddComponent<LayoutElement>();
        badgeLE.minWidth = 84f;
        badgeLE.preferredWidth = 84f;
        badgeLE.minHeight = 24f;
        badgeLE.preferredHeight = 24f;

        TextMeshProUGUI txtKoneksiBadge = CreateText(
            "Txt_KoneksiBadge",
            badgeObj.transform,
            font,
            "Lokal",
            11f,
            FontStyles.Bold,
            new Color(0.75f, 0.80f, 0.88f, 1f),
            TextAlignmentOptions.Center
        );
        StretchFull(txtKoneksiBadge.rectTransform);

        Button btnToggle = CreateButton(
            "Btn_TogglePanel",
            headerObj.transform,
            roundedSprite,
            font,
            "-",
            16f,
            controller.warnaTombolNormal,
            out TextMeshProUGUI txtToggleBtn
        );
        txtToggleBtn.gameObject.name = "Txt_Toggle";
        LayoutElement toggleLE = btnToggle.gameObject.AddComponent<LayoutElement>();
        toggleLE.minWidth = 28f;
        toggleLE.preferredWidth = 28f;
        toggleLE.minHeight = 28f;
        toggleLE.preferredHeight = 28f;

        // ===== 3. PANEL BODY =====
        GameObject panelBody = CreateUIObject("PanelBody", panelRoot.transform);
        VerticalLayoutGroup bodyLayout = panelBody.AddComponent<VerticalLayoutGroup>();
        bodyLayout.spacing = 8f;
        bodyLayout.childAlignment = TextAnchor.UpperLeft;
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandWidth = true;
        bodyLayout.childForceExpandHeight = false;

        // --- 3A. Card Monitoring Sensor ---
        GameObject cardMon = CreateCard("Card_Monitoring", panelBody.transform, roundedSprite, new Color(0.04f, 0.06f, 0.10f, 0.82f), 4f);
        CreateText(
            "Txt_SectionMonitoring",
            cardMon.transform,
            font,
            "MONITORING SENSOR",
            10f,
            FontStyles.Bold,
            new Color(0.45f, 0.78f, 0.98f, 1f),
            TextAlignmentOptions.MidlineLeft
        );

        TextMeshProUGUI txtMonitoringInfo = CreateText(
            "Txt_MonitoringInfo",
            cardMon.transform,
            font,
            "Lux: -- lx  |  PIR: --\nStatus: Siap (Mode Lokal / MQTT)",
            11.5f,
            FontStyles.Normal,
            new Color(0.88f, 0.92f, 0.97f, 1f),
            TextAlignmentOptions.TopLeft
        );
        txtMonitoringInfo.lineSpacing = 3f;
        LayoutElement monInfoLE = txtMonitoringInfo.gameObject.AddComponent<LayoutElement>();
        monInfoLE.minHeight = 44f;

        // --- 3B. Card Suasana Siang & Malam ---
        GameObject cardWaktu = CreateCard("Card_WaktuSuasana", panelBody.transform, roundedSprite, new Color(0.11f, 0.15f, 0.24f, 0.90f), 6f);

        GameObject waktuHeaderRow = CreateUIObject("Row_HeaderWaktu", cardWaktu.transform);
        HorizontalLayoutGroup waktuHeaderLayout = waktuHeaderRow.AddComponent<HorizontalLayoutGroup>();
        waktuHeaderLayout.spacing = 6f;
        waktuHeaderLayout.childAlignment = TextAnchor.MiddleLeft;
        waktuHeaderLayout.childControlWidth = true;
        waktuHeaderLayout.childControlHeight = true;
        waktuHeaderLayout.childForceExpandWidth = false;
        waktuHeaderLayout.childForceExpandHeight = false;
        LayoutElement waktuHeaderLE = waktuHeaderRow.AddComponent<LayoutElement>();
        waktuHeaderLE.minHeight = 18f;

        TextMeshProUGUI txtLabelWaktu = CreateText(
            "Txt_SectionWaktu",
            waktuHeaderRow.transform,
            font,
            "SUASANA & WAKTU",
            10f,
            FontStyles.Bold,
            new Color(0.98f, 0.80f, 0.36f, 1f),
            TextAlignmentOptions.MidlineLeft
        );
        txtLabelWaktu.enableWordWrapping = false;
        LayoutElement lblWaktuLE = txtLabelWaktu.gameObject.AddComponent<LayoutElement>();
        lblWaktuLE.flexibleWidth = 1f;

        string initialTimeInfo = atmosphere != null
            ? $"{atmosphere.NamaFaseWaktu} ({atmosphere.JamTerformat})"
            : "Siang (13:00)";
        TextMeshProUGUI txtInfoWaktu = CreateText(
            "Txt_InfoWaktu",
            waktuHeaderRow.transform,
            font,
            initialTimeInfo,
            11f,
            FontStyles.Bold,
            new Color(0.82f, 0.92f, 1f, 1f),
            TextAlignmentOptions.MidlineRight
        );
        txtInfoWaktu.enableWordWrapping = false;
        LayoutElement infoWaktuLE = txtInfoWaktu.gameObject.AddComponent<LayoutElement>();
        infoWaktuLE.preferredWidth = 125f;

        Slider sliderWaktu = CreateTimeSlider(
            "Slider_Waktu",
            cardWaktu.transform,
            roundedSprite,
            knobSprite != null ? knobSprite : roundedSprite,
            atmosphere != null ? atmosphere.jamSekarang : 13f
        );

        GameObject waktuBtnRow = CreateUIObject("Row_ButtonsWaktu", cardWaktu.transform);
        HorizontalLayoutGroup waktuBtnLayout = waktuBtnRow.AddComponent<HorizontalLayoutGroup>();
        waktuBtnLayout.spacing = 5f;
        waktuBtnLayout.childControlWidth = true;
        waktuBtnLayout.childControlHeight = true;
        waktuBtnLayout.childForceExpandWidth = true;
        waktuBtnLayout.childForceExpandHeight = true;
        LayoutElement waktuBtnLE = waktuBtnRow.AddComponent<LayoutElement>();
        waktuBtnLE.minHeight = 28f;
        waktuBtnLE.preferredHeight = 28f;

        Button btnWaktuSiang = CreateButton("Btn_WaktuSiang", waktuBtnRow.transform, roundedSprite, font, "SIANG", 10.5f, controller.warnaAktifOn, out _);
        Button btnWaktuSore = CreateButton("Btn_WaktuSore", waktuBtnRow.transform, roundedSprite, font, "SORE", 10.5f, controller.warnaTombolNormal, out _);
        Button btnWaktuMalam = CreateButton("Btn_WaktuMalam", waktuBtnRow.transform, roundedSprite, font, "MALAM", 10.5f, controller.warnaTombolNormal, out _);
        Button btnSiklusWaktu = CreateButton("Btn_SiklusWaktu", waktuBtnRow.transform, roundedSprite, font, "AUTO", 10.5f, controller.warnaTombolNormal, out TextMeshProUGUI txtSiklusWaktu);
        txtSiklusWaktu.gameObject.name = "Txt_SiklusWaktu";

        // --- 3C. Card Kontrol Gedung 1 ---
        BuildBuildingCard(
            "Card_Gedung1",
            "Gedung 1 (SAW • Lux+PIR)",
            "G1",
            panelBody.transform,
            roundedSprite,
            font,
            controller.warnaTombolNormal,
            controller.warnaAktifAuto,
            out TextMeshProUGUI txtStatusG1,
            out Button btnG1On,
            out Button btnG1Off,
            out Button btnG1Auto
        );

        // --- 3D. Card Kontrol Gedung 2 ---
        BuildBuildingCard(
            "Card_Gedung2",
            "Gedung 2 (Pasca • Lux)",
            "G2",
            panelBody.transform,
            roundedSprite,
            font,
            controller.warnaTombolNormal,
            controller.warnaAktifAuto,
            out TextMeshProUGUI txtStatusG2,
            out Button btnG2On,
            out Button btnG2Off,
            out Button btnG2Auto
        );

        // --- 3E. Card Simulasi Sensor Lokal ---
        GameObject simContainer = CreateCard("SimulationContainer", panelBody.transform, roundedSprite, new Color(0.10f, 0.14f, 0.21f, 0.85f), 6f);
        CreateText(
            "Txt_SectionSimulasi",
            simContainer.transform,
            font,
            "SIMULASI SENSOR LOKAL (SAAT OFFLINE)",
            10f,
            FontStyles.Bold,
            new Color(0.96f, 0.78f, 0.34f, 1f),
            TextAlignmentOptions.MidlineLeft
        );

        GameObject simBtnRow = CreateUIObject("Row_SimButtons", simContainer.transform);
        HorizontalLayoutGroup simRowLayout = simBtnRow.AddComponent<HorizontalLayoutGroup>();
        simRowLayout.spacing = 6f;
        simRowLayout.childControlWidth = true;
        simRowLayout.childControlHeight = true;
        simRowLayout.childForceExpandWidth = true;
        simRowLayout.childForceExpandHeight = true;

        LayoutElement simRowLE = simBtnRow.AddComponent<LayoutElement>();
        simRowLE.minHeight = 28f;
        simRowLE.preferredHeight = 28f;

        Button btnSimGelap = CreateButton(
            "Btn_SimGelap",
            simBtnRow.transform,
            roundedSprite,
            font,
            "Ruangan: TERANG",
            10.5f,
            controller.warnaTombolNormal,
            out TextMeshProUGUI txtSimGelap
        );
        txtSimGelap.gameObject.name = "Txt_SimGelap";

        Button btnSimPir = CreateButton(
            "Btn_SimPir",
            simBtnRow.transform,
            roundedSprite,
            font,
            "PIR: DIAM",
            10.5f,
            controller.warnaTombolNormal,
            out TextMeshProUGUI txtSimPir
        );
        txtSimPir.gameObject.name = "Txt_SimPir";

        // ===== 4. HUBUNGKAN SEMUA REFERENSI & EVENT KE INSPECTOR =====
        Undo.RecordObject(controller, "Assign Smart Lighting Panel References");

        controller.atmosphere = atmosphere;

        controller.panelBody = panelBody;
        controller.btnTogglePanel = btnToggle;
        controller.txtToggleBtn = txtToggleBtn;

        controller.txtKoneksiBadge = txtKoneksiBadge;
        controller.txtMonitoringInfo = txtMonitoringInfo;

        controller.txtInfoWaktu = txtInfoWaktu;
        controller.sliderWaktu = sliderWaktu;
        controller.btnWaktuSiang = btnWaktuSiang;
        controller.btnWaktuSore = btnWaktuSore;
        controller.btnWaktuMalam = btnWaktuMalam;
        controller.btnSiklusWaktu = btnSiklusWaktu;
        controller.txtSiklusWaktu = txtSiklusWaktu;

        controller.txtStatusG1 = txtStatusG1;
        controller.btnG1On = btnG1On;
        controller.btnG1Off = btnG1Off;
        controller.btnG1Auto = btnG1Auto;

        controller.txtStatusG2 = txtStatusG2;
        controller.btnG2On = btnG2On;
        controller.btnG2Off = btnG2Off;
        controller.btnG2Auto = btnG2Auto;

        controller.simulationContainer = simContainer;
        controller.btnSimGelap = btnSimGelap;
        controller.txtSimGelap = txtSimGelap;
        controller.btnSimPir = btnSimPir;
        controller.txtSimPir = txtSimPir;

        WirePersistentClick(btnToggle, controller.TogglePanel);
        WirePersistentClick(btnWaktuSiang, controller.OnClickWaktuSiang);
        WirePersistentClick(btnWaktuSore, controller.OnClickWaktuSore);
        WirePersistentClick(btnWaktuMalam, controller.OnClickWaktuMalam);
        WirePersistentClick(btnSiklusWaktu, controller.OnClickToggleSiklusWaktu);
        UnityEventTools.AddPersistentListener(sliderWaktu.onValueChanged, controller.OnSliderWaktuChanged);
        EditorUtility.SetDirty(sliderWaktu);

        WirePersistentClick(btnG1On, controller.OnClickGedung1On);
        WirePersistentClick(btnG1Off, controller.OnClickGedung1Off);
        WirePersistentClick(btnG1Auto, controller.OnClickGedung1Auto);
        WirePersistentClick(btnG2On, controller.OnClickGedung2On);
        WirePersistentClick(btnG2Off, controller.OnClickGedung2Off);
        WirePersistentClick(btnG2Auto, controller.OnClickGedung2Auto);
        WirePersistentClick(btnSimGelap, controller.ToggleSimulasiGelap);
        WirePersistentClick(btnSimPir, controller.ToggleSimulasiPir);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rootRect);

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        Selection.activeGameObject = panelRoot;

        Debug.Log("[SmartLighting] Panel UI & Kontrol Suasana Siang/Malam berhasil disetup di Canvas!");
    }

    public static void AutoBindExistingChildren(SmartLightingControlPanel controller)
    {
        if (controller == null) return;

        Canvas canvas = controller.GetComponent<Canvas>();
        if (canvas == null) canvas = controller.GetComponentInParent<Canvas>();
        Transform searchRoot = canvas != null ? canvas.transform : controller.transform;

        Undo.RecordObject(controller, "Auto-Bind Smart Lighting References");

        if (controller.manager == null)
        {
            controller.manager = Object.FindObjectOfType<DigitalTwinManager>();
        }
        if (controller.atmosphere == null)
        {
            controller.atmosphere = EnsureAtmosphereController(controller.manager);
        }

        controller.panelBody = FindGameObject(searchRoot, "PanelBody") ?? controller.panelBody;
        controller.btnTogglePanel = FindComponent<Button>(searchRoot, "Btn_TogglePanel") ?? controller.btnTogglePanel;
        controller.txtToggleBtn = FindComponent<TMP_Text>(searchRoot, "Txt_Toggle")
                                  ?? FindComponent<TMP_Text>(searchRoot, "Txt_Btn_TogglePanel")
                                  ?? controller.txtToggleBtn;

        controller.txtKoneksiBadge = FindComponent<TMP_Text>(searchRoot, "Txt_KoneksiBadge") ?? controller.txtKoneksiBadge;
        controller.txtMonitoringInfo = FindComponent<TMP_Text>(searchRoot, "Txt_MonitoringInfo") ?? controller.txtMonitoringInfo;

        controller.txtInfoWaktu = FindComponent<TMP_Text>(searchRoot, "Txt_InfoWaktu") ?? controller.txtInfoWaktu;
        controller.sliderWaktu = FindComponent<Slider>(searchRoot, "Slider_Waktu") ?? controller.sliderWaktu;
        controller.btnWaktuSiang = FindComponent<Button>(searchRoot, "Btn_WaktuSiang") ?? controller.btnWaktuSiang;
        controller.btnWaktuSore = FindComponent<Button>(searchRoot, "Btn_WaktuSore") ?? controller.btnWaktuSore;
        controller.btnWaktuMalam = FindComponent<Button>(searchRoot, "Btn_WaktuMalam") ?? controller.btnWaktuMalam;
        controller.btnSiklusWaktu = FindComponent<Button>(searchRoot, "Btn_SiklusWaktu") ?? controller.btnSiklusWaktu;
        controller.txtSiklusWaktu = FindComponent<TMP_Text>(searchRoot, "Txt_SiklusWaktu") ?? controller.txtSiklusWaktu;

        controller.txtStatusG1 = FindComponent<TMP_Text>(searchRoot, "Txt_StatusG1") ?? controller.txtStatusG1;
        controller.btnG1On = FindComponent<Button>(searchRoot, "Btn_G1_On") ?? controller.btnG1On;
        controller.btnG1Off = FindComponent<Button>(searchRoot, "Btn_G1_Off") ?? controller.btnG1Off;
        controller.btnG1Auto = FindComponent<Button>(searchRoot, "Btn_G1_Auto") ?? controller.btnG1Auto;

        controller.txtStatusG2 = FindComponent<TMP_Text>(searchRoot, "Txt_StatusG2") ?? controller.txtStatusG2;
        controller.btnG2On = FindComponent<Button>(searchRoot, "Btn_G2_On") ?? controller.btnG2On;
        controller.btnG2Off = FindComponent<Button>(searchRoot, "Btn_G2_Off") ?? controller.btnG2Off;
        controller.btnG2Auto = FindComponent<Button>(searchRoot, "Btn_G2_Auto") ?? controller.btnG2Auto;

        controller.simulationContainer = FindGameObject(searchRoot, "SimulationContainer") ?? controller.simulationContainer;
        controller.btnSimGelap = FindComponent<Button>(searchRoot, "Btn_SimGelap") ?? controller.btnSimGelap;
        controller.txtSimGelap = FindComponent<TMP_Text>(searchRoot, "Txt_SimGelap") ?? controller.txtSimGelap;
        controller.btnSimPir = FindComponent<Button>(searchRoot, "Btn_SimPir") ?? controller.btnSimPir;
        controller.txtSimPir = FindComponent<TMP_Text>(searchRoot, "Txt_SimPir") ?? controller.txtSimPir;

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        Debug.Log("[SmartLighting] Auto-Bind referensi UI selesai.");
    }

    private static Slider CreateTimeSlider(string name, Transform parent, Sprite trackSprite, Sprite handleSprite, float initialHour)
    {
        GameObject sliderRoot = CreateUIObject(name, parent);
        LayoutElement le = sliderRoot.AddComponent<LayoutElement>();
        le.minHeight = 20f;
        le.preferredHeight = 20f;

        GameObject bgObj = CreateUIObject("Background", sliderRoot.transform);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.30f);
        bgRect.anchorMax = new Vector2(1f, 0.70f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        AddCardImage(bgObj, trackSprite, new Color(0.06f, 0.08f, 0.13f, 1f));

        GameObject fillArea = CreateUIObject("Fill Area", sliderRoot.transform);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.30f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.70f);
        fillAreaRect.offsetMin = new Vector2(4f, 0f);
        fillAreaRect.offsetMax = new Vector2(-4f, 0f);

        GameObject fillObj = CreateUIObject("Fill", fillArea.transform);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        AddCardImage(fillObj, trackSprite, new Color(0.26f, 0.68f, 0.96f, 1f));

        GameObject handleArea = CreateUIObject("Handle Slide Area", sliderRoot.transform);
        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(8f, 0f);
        handleAreaRect.offsetMax = new Vector2(-8f, 0f);

        GameObject handleObj = CreateUIObject("Handle", handleArea.transform);
        RectTransform handleRect = handleObj.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(16f, 0f);
        Image handleImg = handleObj.AddComponent<Image>();
        if (handleSprite != null)
        {
            handleImg.sprite = handleSprite;
        }
        handleImg.color = new Color(0.98f, 0.92f, 0.72f, 1f);

        Slider slider = sliderRoot.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 24f;
        slider.wholeNumbers = false;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImg;
        slider.SetValueWithoutNotify(Mathf.Clamp(initialHour, 0f, 24f));

        return slider;
    }

    private static void BuildBuildingCard(
        string cardName,
        string labelGedung,
        string prefix,
        Transform parent,
        Sprite roundedSprite,
        TMP_FontAsset font,
        Color normalColor,
        Color activeAutoColor,
        out TextMeshProUGUI txtStatus,
        out Button btnOn,
        out Button btnOff,
        out Button btnAuto)
    {
        GameObject card = CreateCard(cardName, parent, roundedSprite, new Color(0.12f, 0.16f, 0.23f, 0.90f), 6f);

        GameObject headerRow = CreateUIObject($"Row_Header_{prefix}", card.transform);
        HorizontalLayoutGroup headerLayout = headerRow.AddComponent<HorizontalLayoutGroup>();
        headerLayout.spacing = 6f;
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        LayoutElement headerLE = headerRow.AddComponent<LayoutElement>();
        headerLE.minHeight = 19f;

        TextMeshProUGUI txtLabel = CreateText(
            $"Txt_Label{prefix}",
            headerRow.transform,
            font,
            labelGedung,
            12f,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.MidlineLeft
        );
        txtLabel.enableWordWrapping = false;
        LayoutElement labelLE = txtLabel.gameObject.AddComponent<LayoutElement>();
        labelLE.flexibleWidth = 1f;

        txtStatus = CreateText(
            $"Txt_Status{prefix}",
            headerRow.transform,
            font,
            "OFF [AUTO]",
            11f,
            FontStyles.Bold,
            new Color(0.48f, 0.85f, 1f, 1f),
            TextAlignmentOptions.MidlineRight
        );
        txtStatus.enableWordWrapping = false;
        LayoutElement statusLE = txtStatus.gameObject.AddComponent<LayoutElement>();
        statusLE.preferredWidth = 115f;

        GameObject btnRow = CreateUIObject($"Row_Buttons_{prefix}", card.transform);
        HorizontalLayoutGroup btnLayout = btnRow.AddComponent<HorizontalLayoutGroup>();
        btnLayout.spacing = 6f;
        btnLayout.childControlWidth = true;
        btnLayout.childControlHeight = true;
        btnLayout.childForceExpandWidth = true;
        btnLayout.childForceExpandHeight = true;

        LayoutElement btnRowLE = btnRow.AddComponent<LayoutElement>();
        btnRowLE.minHeight = 28f;
        btnRowLE.preferredHeight = 28f;

        btnOn = CreateButton($"Btn_{prefix}_On", btnRow.transform, roundedSprite, font, "ON", 11.5f, normalColor, out _);
        btnOff = CreateButton($"Btn_{prefix}_Off", btnRow.transform, roundedSprite, font, "OFF", 11.5f, normalColor, out _);
        btnAuto = CreateButton($"Btn_{prefix}_Auto", btnRow.transform, roundedSprite, font, "AUTO", 11.5f, activeAutoColor, out _);
    }

    private static GameObject CreateCard(string name, Transform parent, Sprite sprite, Color bgColor, float spacing)
    {
        GameObject card = CreateUIObject(name, parent);
        AddCardImage(card, sprite, bgColor);

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(10, 10, 7, 9);
        vlg.spacing = spacing;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        return card;
    }

    private static Button CreateButton(
        string name,
        Transform parent,
        Sprite sprite,
        TMP_FontAsset font,
        string label,
        float fontSize,
        Color bgColor,
        out TextMeshProUGUI labelText)
    {
        GameObject btnObj = CreateUIObject(name, parent);
        Image img = AddCardImage(btnObj, sprite, bgColor);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
        cb.pressedColor = new Color(0.82f, 0.85f, 0.90f, 1f);
        cb.selectedColor = Color.white;
        btn.colors = cb;

        labelText = CreateText(
            $"Txt_{name}",
            btnObj.transform,
            font,
            label,
            fontSize,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.Center
        );
        labelText.raycastTarget = false;
        StretchFull(labelText.rectTransform);

        return btn;
    }

    private static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject txtObj = CreateUIObject(name, parent);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Image AddCardImage(GameObject go, Sprite sprite, Color color)
    {
        Image img = go.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }
        img.color = color;
        return img;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI") >= 0 ? LayerMask.NameToLayer("UI") : 5;
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void WirePersistentClick(Button button, UnityAction action)
    {
        if (button == null || action == null) return;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static Canvas CreateDefaultCanvas()
    {
        GameObject canvasObj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.layer = 5;
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");

        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
    }

    private static GameObject FindGameObject(Transform root, string targetName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == targetName) return t.gameObject;
        }
        return null;
    }

    private static T FindComponent<T>(Transform root, string targetName) where T : Component
    {
        GameObject go = FindGameObject(root, targetName);
        return go != null ? go.GetComponent<T>() : null;
    }
}
