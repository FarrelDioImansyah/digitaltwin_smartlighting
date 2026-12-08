using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonExploreController : MonoBehaviour
{
    [Header("Referensi")]
    public CameraCurveSwitcher cameraTur;
    public SmartLightingControlPanel controlPanel;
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
    private float yaw;
    private float pitch;
    private float kecepatanVertikal;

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

        if (crosshair != null)
        {
            crosshair.SetActive(false);
        }
        if (petunjukJelajah != null)
        {
            petunjukJelajah.SetActive(false);
        }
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

        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            KunciKursor();
        }

        PerbaruiArahKamera();
        GerakkanPemain();

        if (Input.GetKeyDown(KeyCode.E))
        {
            InteraksiDenganSaklar();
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

    void OnDisable()
    {
        if (sedangMenjelajah)
        {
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
