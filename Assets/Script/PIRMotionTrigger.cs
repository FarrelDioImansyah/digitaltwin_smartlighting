using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PIRMotionTrigger : MonoBehaviour
{
    public SmartLightingControlPanel controlPanel;
    public DigitalTwinManager manager;

    private readonly HashSet<Collider> collidersBeruangDiDalam = new HashSet<Collider>();

    void Awake()
    {
        Collider triggerCollider = GetComponent<Collider>();
        if (!triggerCollider.isTrigger)
        {
            Debug.LogError("Collider PIR harus mengaktifkan Is Trigger.", this);
        }

        if (controlPanel == null)
        {
            controlPanel = FindObjectOfType<SmartLightingControlPanel>();
        }

        if (manager == null)
        {
            manager = FindObjectOfType<DigitalTwinManager>();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!BeruangSimulasi(other) || !collidersBeruangDiDalam.Add(other))
        {
            return;
        }

        if (collidersBeruangDiDalam.Count == 1)
        {
            KirimStatusPir(true);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!collidersBeruangDiDalam.Remove(other))
        {
            return;
        }

        if (collidersBeruangDiDalam.Count == 0)
        {
            KirimStatusPir(false);
        }
    }

    bool BeruangSimulasi(Collider other)
    {
        GameObject karakter = manager != null ? manager.avatarManusiaSelasar : null;
        return karakter != null &&
            (other.transform == karakter.transform || other.transform.IsChildOf(karakter.transform));
    }

    void KirimStatusPir(bool terdeteksi)
    {
        if (controlPanel == null)
        {
            Debug.LogError("SmartLightingControlPanel tidak ditemukan; trigger PIR tidak dapat mengubah status sensor.", this);
            return;
        }

        controlPanel.SetPirDariTrigger(this, terdeteksi);
    }
}
