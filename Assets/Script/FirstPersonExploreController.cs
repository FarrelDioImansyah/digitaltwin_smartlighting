using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonExploreController : MonoBehaviour
{
    [Header("Referensi")]
    public CameraCurveSwitcher cameraTur;
    public SmartLightingControlPanel controlPanel;
    public GameObject droneObject;
    public Transform titikMulai;
    public GameObject panelKamera;
    public GameObject crosshair;
    public GameObject petunjukJelajah;

    [Header("Kontrol Jelajah")]
    [Min(0.1f)]
    public float kecepatanJalan = 3f;
    [Min(0.1f)]
    public float sensitivitasMouse = 2f;
    [Min(0.1f)]
    public float kecepatanDrone = 6f;
    [Tooltip("Posisi kamera relatif terhadap drone untuk tampilan third-person.")]
    public Vector3 offsetKameraDrone = new Vector3(0f, 1.5f, -4.5f);
    [Min(0f)]
    public float tinggiFokusKameraDrone = 0.5f;
    public Animator animatorDrone;
    public string parameterGerakAnimatorDrone = "IsMoving";
    [Min(0.1f)]
    public float tinggiMata = 1.6f;
    [Min(0.1f)]
    public float tinggiKarakter = 1.8f;
    [Min(0.1f)]
    public float radiusKarakter = 0.3f;
    public float offsetPusatCollider = -0.7f;
    [Min(0f)]
    public float jarakInteraksi = 3f;
    public LayerMask lapisanInteraksi = ~0;

    private CharacterController characterController;
    private bool sedangMenjelajah;
    private bool sedangModeDrone;
    private bool droneAwalnyaAktif;
    private Vector3 posisiJalanSebelumDrone;
    private Quaternion rotasiJalanSebelumDrone;
    private TMP_Text teksPetunjukJelajah;
    private float yaw;
    private float pitch;
    private float kecepatanVertikal;
    private bool animatorPunyaParameterGerak;

    public bool SedangMenjelajah => sedangMenjelajah;

    void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (characterController == null)
        {
            characterController = gameObject.AddComponent<CharacterController>();
        }
        characterController.height = tinggiKarakter;
        characterController.radius = radiusKarakter;
        characterController.center = new Vector3(0f, offsetPusatCollider, 0f);
        characterController.enabled = false;

        if (cameraTur == null)
        {
            cameraTur = GetComponent<CameraCurveSwitcher>();
        }

        if (petunjukJelajah != null)
        {
            teksPetunjukJelajah = petunjukJelajah.GetComponentInChildren<TMP_Text>(true);
        }

        if (crosshair != null)
        {
            crosshair.SetActive(false);
        }
        if (petunjukJelajah != null)
        {
            petunjukJelajah.SetActive(false);
        }
    }

    void Start()
    {
        BuatTombolModeDrone();
    }

    void Update()
    {
        if (!sedangMenjelajah)
        {
            if (Input.GetKeyDown(KeyCode.F))
            {
                MulaiJelajah();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Escape))
        {
            KeluarJelajah();
            return;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (sedangModeDrone)
            {
                KembaliKeModeJalan();
            }
            else
            {
                MulaiModeDrone();
            }
            return;
        }

        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            KunciKursor();
        }

        PerbaruiArahKamera();
        if (sedangModeDrone)
        {
            GerakkanDrone();
            PerbaruiKameraDrone();
        }
        else
        {
            GerakkanPemain();
        }

        if (Input.GetKeyDown(KeyCode.F))
        {
            InteraksiDenganSaklar();
        }
    }

    public void MulaiJelajahDrone()
    {
        if (!TemukanDrone())
        {
            return;
        }

        if (!sedangMenjelajah)
        {
            MulaiJelajah();
        }

        if (sedangMenjelajah && !sedangModeDrone)
        {
            MulaiModeDrone();
        }
    }

    public void ToggleModeJelajah()
    {
        if (sedangMenjelajah)
        {
            KeluarJelajah();
        }
        else
        {
            MulaiJelajah();
        }
    }

    void MulaiJelajah()
    {
        if (cameraTur == null)
        {
            Debug.LogError("CameraCurveSwitcher belum dihubungkan pada mode jelajah.", this);
            return;
        }

        if (titikMulai == null)
        {
            Debug.LogError("Titik mulai jelajah belum ditentukan.", this);
            return;
        }

        cameraTur.HentikanUntukModeJelajah();
        AturVisibilitasSimulasi(true);
        characterController.enabled = false;
        transform.position = titikMulai.position + Vector3.up * tinggiMata;
        yaw = titikMulai.eulerAngles.y;
        pitch = 0f;
        kecepatanVertikal = 0f;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        characterController.enabled = true;

        sedangMenjelajah = true;
        sedangModeDrone = false;
        PerbaruiPetunjukJelajah();
        if (panelKamera != null)
        {
            panelKamera.SetActive(false);
        }
        if (crosshair != null)
        {
            crosshair.SetActive(true);
        }
        if (petunjukJelajah != null)
        {
            petunjukJelajah.SetActive(true);
        }

        KunciKursor();
    }

    void KeluarJelajah()
    {
        if (sedangModeDrone)
        {
            KembaliKeModeJalan();
        }
        LepaskanDariPemicuPir();
        AturVisibilitasSimulasi(false);
        sedangMenjelajah = false;
        characterController.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (panelKamera != null)
        {
            panelKamera.SetActive(true);
        }
        if (crosshair != null)
        {
            crosshair.SetActive(false);
        }
        if (petunjukJelajah != null)
        {
            petunjukJelajah.SetActive(false);
        }

        if (cameraTur != null)
        {
            cameraTur.MulaiOrbit360();
        }
    }

    void LepaskanDariPemicuPir()
    {
        PIRMotionTrigger[] pemicuPir = FindObjectsOfType<PIRMotionTrigger>();
        foreach (PIRMotionTrigger pemicu in pemicuPir)
        {
            pemicu.LepaskanPemain(transform);
        }
    }

    void AturVisibilitasSimulasi(bool modeJelajah)
    {
        if (controlPanel == null)
        {
            controlPanel = FindObjectOfType<SmartLightingControlPanel>();
        }

        if (controlPanel != null)
        {
            controlPanel.AturModeJelajah(modeJelajah);
        }
    }

    void KunciKursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void PerbaruiArahKamera()
    {
        yaw += Input.GetAxisRaw("Mouse X") * sensitivitasMouse;
        pitch = Mathf.Clamp(
            pitch - Input.GetAxisRaw("Mouse Y") * sensitivitasMouse,
            -85f,
            85f);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void GerakkanPemain()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 input = new Vector3(horizontal, 0f, vertical).normalized;
        Vector3 arahJalan = Quaternion.Euler(0f, yaw, 0f) * input;

        if (characterController.isGrounded)
        {
            kecepatanVertikal = -2f;
        }
        else
        {
            kecepatanVertikal += Physics.gravity.y * Time.deltaTime;
        }

        Vector3 gerakan = arahJalan * kecepatanJalan;
        gerakan.y = kecepatanVertikal;
        characterController.Move(gerakan * Time.deltaTime);
    }

    void InteraksiDenganSaklar()
    {
        RaycastHit[] hits = Physics.RaycastAll(
            transform.position,
            transform.forward,
            jarakInteraksi,
            lapisanInteraksi,
            QueryTriggerInteraction.Collide);

        PhysicalLightSwitch saklarTerdekat = null;
        float jarakTerdekat = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            PhysicalLightSwitch saklar = hit.collider.GetComponentInParent<PhysicalLightSwitch>();
            if (saklar != null && hit.distance < jarakTerdekat)
            {
                saklarTerdekat = saklar;
                jarakTerdekat = hit.distance;
            }
        }

        if (saklarTerdekat != null)
        {
            saklarTerdekat.InteractFromExplorer();
        }
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!sedangMenjelajah)
        {
            return;
        }

        if (hasFocus)
        {
            KunciKursor();
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void BuatTombolModeDrone()
    {
        if (panelKamera == null || panelKamera.transform.Find("Btn_ModeDrone") != null)
        {
            return;
        }

        Transform tombolJelajah = panelKamera.transform.Find("Btn_MulaiJelajah");
        Button template = tombolJelajah != null ? tombolJelajah.GetComponent<Button>() : null;
        if (template == null)
        {
            Debug.LogError("Tombol Jelajah tidak ditemukan; tombol Drone tidak dapat dibuat.", this);
            return;
        }

        GameObject objekTombolDrone = Instantiate(template.gameObject, template.transform.parent, false);
        objekTombolDrone.name = "Btn_ModeDrone";
        RectTransform rectTombol = objekTombolDrone.GetComponent<RectTransform>();
        RectTransform rectTemplate = template.GetComponent<RectTransform>();
        rectTombol.anchoredPosition = rectTemplate.anchoredPosition + Vector2.down * 40f;

        RectTransform rectPanel = panelKamera.GetComponent<RectTransform>();
        if (rectPanel != null)
        {
            rectPanel.sizeDelta += Vector2.up * 40f;
        }

        Button tombolDrone = objekTombolDrone.GetComponent<Button>();
        tombolDrone.onClick = new Button.ButtonClickedEvent();
        tombolDrone.onClick.AddListener(MulaiJelajahDrone);

        TMP_Text label = objekTombolDrone.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
        {
            Debug.LogError("Label tombol Jelajah tidak ditemukan; tombol Drone tidak memiliki teks.", this);
            return;
        }
        label.text = "JELAJAH DRONE";
    }

    bool TemukanDrone()
    {
        if (droneObject == null)
        {
            droneObject = GameObject.Find("Drone");
        }

        if (droneObject == null)
        {
            Debug.LogError("GameObject Drone belum ada di scene. Simpan objek Drone atau hubungkan melalui Inspector.", this);
            return false;
        }

        if (droneObject.transform == transform ||
            droneObject.transform.IsChildOf(transform) ||
            transform.IsChildOf(droneObject.transform))
        {
            Debug.LogError("Drone harus berupa objek terpisah dari kamera pemain.", this);
            return false;
        }

        return true;
    }

    void MulaiModeDrone()
    {
        if (!TemukanDrone())
        {
            return;
        }

        posisiJalanSebelumDrone = transform.position;
        rotasiJalanSebelumDrone = transform.rotation;
        droneAwalnyaAktif = droneObject.activeSelf;
        droneObject.SetActive(true);

        Transform transformDrone = droneObject.transform;
        yaw = transformDrone.eulerAngles.y;
        pitch = 10f;
        kecepatanVertikal = 0f;
        characterController.enabled = false;
        sedangModeDrone = true;
        SiapkanAnimatorDrone();
        AturAnimasiDrone(false);
        PerbaruiPetunjukJelajah();
        PerbaruiKameraDrone();
        KunciKursor();
    }

    void KembaliKeModeJalan()
    {
        if (!sedangModeDrone)
        {
            return;
        }

        AturAnimasiDrone(false);
        droneObject.SetActive(droneAwalnyaAktif);
        transform.SetPositionAndRotation(posisiJalanSebelumDrone, rotasiJalanSebelumDrone);
        yaw = transform.eulerAngles.y;
        pitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);
        kecepatanVertikal = 0f;
        sedangModeDrone = false;
        characterController.enabled = true;
        PerbaruiPetunjukJelajah();
    }

    void GerakkanDrone()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float maju = Input.GetAxisRaw("Vertical");
        float naik = (Input.GetKey(KeyCode.Space) ? 1f : 0f) -
            (Input.GetKey(KeyCode.LeftControl) ? 1f : 0f);
        Vector3 inputDatar = new Vector3(horizontal, 0f, maju);
        Vector3 arah = Quaternion.Euler(0f, yaw, 0f) * inputDatar +
            Vector3.up * naik;

        if (arah.sqrMagnitude > 1f)
        {
            arah.Normalize();
        }

        if (kecepatanDrone <= 0f || float.IsNaN(kecepatanDrone) || float.IsInfinity(kecepatanDrone))
        {
            Debug.LogError("Kecepatan drone harus lebih besar dari 0.", this);
            return;
        }

        bool bergerak = arah.sqrMagnitude > 0.001f;
        if (bergerak)
        {
            droneObject.transform.position += arah * kecepatanDrone * Time.deltaTime;
        }
        droneObject.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        AturAnimasiDrone(bergerak);
    }

    void PerbaruiKameraDrone()
    {
        if (droneObject == null)
        {
            return;
        }

        Vector3 target = droneObject.transform.position + Vector3.up * tinggiFokusKameraDrone;
        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = target + orbit * offsetKameraDrone;
        Vector3 arahPandangan = target - transform.position;
        if (arahPandangan.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(arahPandangan, Vector3.up);
        }
    }

    void SiapkanAnimatorDrone()
    {
        animatorPunyaParameterGerak = false;
        if (animatorDrone == null && droneObject != null)
        {
            animatorDrone = droneObject.GetComponentInChildren<Animator>(true);
        }

        if (animatorDrone == null)
        {
            Debug.LogWarning("Drone belum memiliki Animator; gerakan tetap bisa dikendalikan tanpa animasi.", this);
            return;
        }

        if (animatorDrone.runtimeAnimatorController == null)
        {
            Debug.LogWarning("Animator Drone belum diberi Animator Controller.", animatorDrone);
            return;
        }

        foreach (AnimatorControllerParameter parameter in animatorDrone.parameters)
        {
            if (parameter.name == parameterGerakAnimatorDrone &&
                parameter.type == AnimatorControllerParameterType.Bool)
            {
                animatorPunyaParameterGerak = true;
                break;
            }
        }

    }

    void AturAnimasiDrone(bool bergerak)
    {
        if (animatorDrone != null && animatorPunyaParameterGerak)
        {
            animatorDrone.SetBool(parameterGerakAnimatorDrone, bergerak);
        }
    }

    void PerbaruiPetunjukJelajah()
    {
        if (teksPetunjukJelajah == null)
        {
            return;
        }

        teksPetunjukJelajah.text = sedangModeDrone
            ? "WASD: TERBANG  |  MOUSE: PUTAR KAMERA\nSPACE/CTRL: NAIK/TURUN  |  E: JALAN  |  Q: KELUAR"
            : "WASD: GERAK  |  MOUSE: LIHAT\nE: DRONE  |  F: SAKLAR  |  Q: KELUAR";
    }

    void OnDisable()
    {
        if (sedangMenjelajah)
        {
            if (sedangModeDrone)
            {
                KembaliKeModeJalan();
            }
            LepaskanDariPemicuPir();
            AturVisibilitasSimulasi(false);
            sedangMenjelajah = false;
            if (characterController != null)
            {
                characterController.enabled = false;
            }
            if (panelKamera != null)
            {
                panelKamera.SetActive(true);
            }
            if (crosshair != null)
            {
                crosshair.SetActive(false);
            }
            if (petunjukJelajah != null)
            {
                petunjukJelajah.SetActive(false);
            }
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
