using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PIRMotionTrigger : MonoBehaviour
{
    public SmartLightingControlPanel controlPanel;
    public DigitalTwinManager manager;

    private readonly HashSet<Collider> collidersPemainDiDalam = new HashSet<Collider>();

    void Awake()
    {
        Collider triggerCollider = GetComponent<Collider>();
        if (!triggerCollider.isTrigger)
        {
            Debug.LogError("Collider PIR harus mengaktifkan Is Trigger.", this);
        }
        else if (GetComponent<Rigidbody>() == null)
        {
            Rigidbody body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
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
        if (!PemainValid(other) || !collidersPemainDiDalam.Add(other))
        {
            return;
        }

        if (collidersPemainDiDalam.Count == 1)
        {
            KirimStatusPir(true);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!collidersPemainDiDalam.Remove(other))
        {
            return;
        }

        if (collidersPemainDiDalam.Count == 0)
        {
            KirimStatusPir(false);
        }
    }

    bool PemainValid(Collider other)
    {
        GameObject karakter = manager != null ? manager.avatarManusiaSelasar : null;
        if (karakter != null &&
            (other.transform == karakter.transform || other.transform.IsChildOf(karakter.transform)))
        {
            return true;
        }

        FirstPersonExploreController explorer = other.GetComponentInParent<FirstPersonExploreController>();
        return explorer != null && explorer.SedangMenjelajah;
    }

    public void LepaskanPemain(Transform sumber)
    {
        if (sumber == null)
        {
            return;
        }

        int removed = collidersPemainDiDalam.RemoveWhere(
            collider => collider == null ||
                collider.transform == sumber ||
                collider.transform.IsChildOf(sumber));

        if (removed > 0 && collidersPemainDiDalam.Count == 0)
        {
            KirimStatusPir(false);
        }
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
