using UnityEngine;
using UnityEngine.EventSystems;

public class PhysicalLightSwitch : MonoBehaviour
{
    [Header("Kontrol Saklar")]
    public SmartLightingControlPanel controlPanel;
    [Range(1, 2)]
    public int nomorGedung = 1;

    [Header("Sorotan Hover")]
    public Renderer rendererSorot;
    [ColorUsage(true, true)]
    public Color warnaSorot = new Color(1f, 0.85f, 0.2f, 1f);
    [Min(0f)]
    public float intensitasEmission = 2f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Material materialSorot;
    private Color warnaAwal;
    private int propertiWarnaId;
    private bool gunakanEmission;
    private bool emissionAwalAktif;

    void Awake()
    {
        if (GetComponent<Collider>() == null)
        {
            Debug.LogError($"Saklar '{name}' memerlukan Collider agar bisa di-hover dan diklik.", this);
        }

        if (controlPanel == null)
        {
            controlPanel = FindObjectOfType<SmartLightingControlPanel>();
        }

        if (rendererSorot == null)
        {
            rendererSorot = GetComponentInChildren<Renderer>();
        }

        if (rendererSorot == null) return;

        materialSorot = rendererSorot.material;
        if (materialSorot.HasProperty(EmissionColorId))
        {
            propertiWarnaId = EmissionColorId;
            gunakanEmission = true;
            emissionAwalAktif = materialSorot.IsKeywordEnabled("_EMISSION");
        }
        else if (materialSorot.HasProperty(BaseColorId))
        {
            propertiWarnaId = BaseColorId;
        }
        else if (materialSorot.HasProperty(ColorId))
        {
            propertiWarnaId = ColorId;
        }
        else
        {
            Debug.LogWarning($"Material saklar '{name}' tidak memiliki properti warna untuk efek hover.", this);
            return;
        }

        warnaAwal = materialSorot.GetColor(propertiWarnaId);
    }

    void OnMouseEnter()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        TerapkanSorot(true);
    }

    void OnMouseExit()
    {
        TerapkanSorot(false);
    }

    void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        InteractFromExplorer();
    }

    public void InteractFromExplorer()
    {
        if (controlPanel == null)
        {
            Debug.LogError($"SmartLightingControlPanel belum dihubungkan pada saklar '{name}'.", this);
            return;
        }

        controlPanel.ToggleGedungManual(nomorGedung);
    }

    void OnDisable()
    {
        TerapkanSorot(false);
    }

    void OnDestroy()
    {
        if (materialSorot != null)
        {
            Destroy(materialSorot);
        }
    }

    void TerapkanSorot(bool aktif)
    {
        if (materialSorot == null) return;

        if (aktif)
        {
            if (gunakanEmission)
            {
                materialSorot.EnableKeyword("_EMISSION");
                materialSorot.SetColor(propertiWarnaId, warnaSorot * intensitasEmission);
            }
            else
            {
                materialSorot.SetColor(propertiWarnaId, Color.Lerp(warnaAwal, warnaSorot, 0.65f));
            }
            return;
        }

        materialSorot.SetColor(propertiWarnaId, warnaAwal);
        if (gunakanEmission && !emissionAwalAktif)
        {
            materialSorot.DisableKeyword("_EMISSION");
        }
    }
}
