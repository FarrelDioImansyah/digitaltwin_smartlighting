using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro; // Wajib untuk TextMeshPro Dropdown

public class CameraCurveSwitcher : MonoBehaviour
{
    [System.Serializable]
    public class CameraWaypoint
    {
        public Transform targetPoint;

        [Tooltip("Kecepatan rata-rata dari titik sebelumnya menuju waypoint ini (unit/detik)")]
        [Min(0.01f)]
        public float kecepatan = 2f;
    }

    [System.Serializable]
    public class CameraAnglePath
    {
        public string namaAngle = "Angle Baru";
        [Tooltip("Titik awal sekaligus titik akhir rute berulang (Empty GameObject)")]
        public Transform targetPoint;

        [Tooltip("Titik kontrol 1 untuk menarik lengkungan keluar dari posisi awal")]
        public Transform controlPoint1;

        [Tooltip("Titik kontrol 2 untuk menarik lengkungan masuk ke posisi tujuan")]
        public Transform controlPoint2;

        [Tooltip("Durasi perjalanan kamera di jalur ini (detik)")]
        public float durasiGerak = 2.5f;

        [Tooltip("Waypoint berurutan yang dilalui kamera sebelum kembali ke targetPoint")]
        public List<CameraWaypoint> waypointOtomatis = new List<CameraWaypoint>();

        [Tooltip("Objek yang disorot kamera saat angle ini aktif (opsional)")]
        public Transform targetSorot;

        [Tooltip("Durasi kamera mulai mengarah ke target sorot sebelum bergerak")]
        [Min(0f)]
        public float durasiPutarKeTargetSorot = 0.8f;

        [Tooltip("Kecepatan rata-rata dari waypoint terakhir menuju targetPoint (unit/detik)")]
        [Min(0.01f)]
        public float kecepatanKeTitikAkhir = 2f;

        [Tooltip("Durasi animasi berputar di waypoint terakhir sebelum bergerak ke targetPoint")]
        [Min(0f)]
        public float durasiPutarKeTitikAkhir = 0.8f;
    }

    [Header("Daftar Angle & Jalur Curve")]
    public List<CameraAnglePath> daftarAngle = new List<CameraAnglePath>();

    [Header("UI Navigasi")]
    [Tooltip("Masukkan TMP_Dropdown dari Canvas di sini")]
    public TMP_Dropdown locationDropdown;

    [Header("Pengaturan Mode Otomatis")]
    [Tooltip("Centang jika ingin kamera otomatis berkeliling sendiri")]
    public bool autoSwitch = false;
    [Tooltip("Jeda waktu sebelum pindah otomatis ke angle berikutnya (detik)")]
    public float intervalPindah = 5f;
    public bool loop = true;

    [Header("Pengaturan Kamera 360° Awal")]
    [Tooltip("Aktifkan untuk memulai kamera dengan orbit 360° pelan mengelilingi gedung")]
    public bool mulaiDenganOrbit360 = true;
    [Tooltip("Nama opsi orbit 360° yang muncul pertama di Dropdown")]
    public string namaModeOrbit = "Overview 360°";
    [Tooltip("Titik pusat orbit (opsional, otomatis cari tengah gedung jika kosong)")]
    public Transform orbitCenter;
    [Tooltip("Offset tambahan untuk titik pusat orbit")]
    public Vector3 orbitCenterOffset = Vector3.zero;
    [Tooltip("Jarak radius kamera dari titik pusat orbit")]
    public float orbitRadius = 30f;
    [Tooltip("Ketinggian kamera saat melakukan orbit 360°")]
    public float orbitHeight = 16f;
    [Tooltip("Aktifkan untuk mengatur rotasi X (kemiringan atas-bawah) secara manual; matikan agar otomatis menatap titik pusat")]
    public bool aturRotasiXManual = true;
    [Tooltip("Sudut rotasi X kamera saat orbit (positif = nunduk, negatif = dongak)")]
    [Range(-89f, 89f)]
    public float rotasiXOrbit = 25f;
    [Tooltip("Kecepatan putar kamera dalam derajat per detik (pelan: ~5-10)")]
    public float kecepatanOrbit = 8f;
    [Tooltip("Sudut awal kamera saat mulai orbit (derajat)")]
    public float sudutAwalOrbit = 0f;
    [Tooltip("Durasi transisi halus saat kembali ke mode orbit 360° (detik)")]
    public float durasiKembaliOrbit = 2f;

    [Header("Pengaturan Sorot Otomatis")]
    [Tooltip("Kecepatan kamera mengarah ke target sorot (derajat/detik); 0 untuk langsung")]
    [Min(0f)]
    public float kecepatanSorot = 360f;

    private int currentIndex = -1;
    private bool isOrbiting = false;
    private float currentOrbitAngle = 0f;
    private Vector3 resolvedOrbitCenter = Vector3.zero;
    private Transform currentTargetSorot;
    private Coroutine activeMoveCoroutine;
    private Coroutine autoSwitchCoroutine;
    private Coroutine waypointCoroutine;

    void Start()
    {
        resolvedOrbitCenter = CalculateDefaultOrbitCenter();
        currentOrbitAngle = Mathf.Repeat(sudutAwalOrbit, 360f);

        SetupDropdown();

        if (mulaiDenganOrbit360)
        {
            currentIndex = -1;
            isOrbiting = true;

            CalculateOrbitPose(currentOrbitAngle, out Vector3 orbitPos, out Quaternion orbitRot);
            transform.position = orbitPos;
            transform.rotation = orbitRot;

            if (autoSwitch && daftarAngle.Count > 0)
            {
                autoSwitchCoroutine = StartCoroutine(AutoSwitchRoutine());
            }
        }
        else if (daftarAngle.Count > 0 && daftarAngle[0].targetPoint != null)
        {
            currentIndex = 0;
            currentTargetSorot = daftarAngle[0].targetSorot;
            // Set posisi & rotasi awal kamera sesuai angle pertama
            transform.position = daftarAngle[0].targetPoint.position;
            transform.rotation = daftarAngle[0].targetPoint.rotation;

            if (autoSwitch)
            {
                autoSwitchCoroutine = StartCoroutine(AutoSwitchRoutine());
            }
        }
    }

    void Update()
    {
        if (isOrbiting && activeMoveCoroutine == null)
        {
            currentOrbitAngle = Mathf.Repeat(currentOrbitAngle + kecepatanOrbit * Time.deltaTime, 360f);
            CalculateOrbitPose(currentOrbitAngle, out Vector3 orbitPos, out Quaternion orbitRot);
            transform.position = orbitPos;
            transform.rotation = orbitRot;
        }
    }

    void LateUpdate()
    {
        if (currentTargetSorot == null) return;

        Vector3 direction = currentTargetSorot.position - transform.position;
        if (direction.sqrMagnitude <= 0.0001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = kecepatanSorot <= 0f
            ? targetRotation
            : Quaternion.RotateTowards(transform.rotation, targetRotation, kecepatanSorot * Time.deltaTime);
    }

    Vector3 CalculateDefaultOrbitCenter()
    {
        if (orbitCenter != null)
        {
            return orbitCenter.position + orbitCenterOffset;
        }

        MeshRenderer[] renderers = FindObjectsOfType<MeshRenderer>();
        bool hasBuildingBounds = false;
        Bounds combinedBounds = new Bounds();

        for (int i = 0; i < renderers.Length; i++)
        {
            // Abaikan gumpalan awan agar pusat orbit tetap fokus di tengah gedung utama
            if (renderers[i].gameObject.name.StartsWith("CloudPuff_") ||
                renderers[i].GetComponentInParent<LowPolyCloudBaseGenerator>() != null)
            {
                continue;
            }

            if (!hasBuildingBounds)
            {
                combinedBounds = renderers[i].bounds;
                hasBuildingBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(renderers[i].bounds);
            }
        }

        if (hasBuildingBounds)
        {
            return combinedBounds.center + orbitCenterOffset;
        }

        Vector3 sum = Vector3.zero;
        int count = 0;
        foreach (var angle in daftarAngle)
        {
            if (angle.targetPoint != null)
            {
                sum += angle.targetPoint.position;
                count++;
            }
        }

        if (count > 0)
        {
            return (sum / count) + orbitCenterOffset;
        }

        return orbitCenterOffset;
    }

    Vector3 GetOrbitCenterPosition()
    {
        return orbitCenter != null ? orbitCenter.position + orbitCenterOffset : resolvedOrbitCenter;
    }

    void CalculateOrbitPose(float angleDeg, out Vector3 position, out Quaternion rotation)
    {
        Vector3 center = GetOrbitCenterPosition();
        float rad = angleDeg * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Sin(rad) * orbitRadius, orbitHeight, Mathf.Cos(rad) * orbitRadius);
        position = center + offset;

        if (aturRotasiXManual)
        {
            float yaw = Mathf.Abs(orbitRadius) > 0.0001f
                ? Mathf.Atan2(-offset.x, -offset.z) * Mathf.Rad2Deg
                : angleDeg + 180f;
            rotation = Quaternion.Euler(rotasiXOrbit, yaw, 0f);
        }
        else
        {
            Vector3 lookDir = center - position;
            rotation = lookDir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(lookDir, Vector3.up) : transform.rotation;
        }
    }

    // Mengisi opsi Dropdown otomatis dari daftarAngle
    void SetupDropdown()
    {
        if (locationDropdown == null) return;

        locationDropdown.onValueChanged.RemoveListener(OnDropdownChanged);
        locationDropdown.ClearOptions();
        List<string> options = new List<string>();

        if (mulaiDenganOrbit360)
        {
            options.Add(namaModeOrbit);
        }

        foreach (var angle in daftarAngle)
        {
            options.Add(angle.namaAngle);
        }

        locationDropdown.AddOptions(options);
        locationDropdown.SetValueWithoutNotify(0);
        locationDropdown.RefreshShownValue();

        // Daftarkan event saat user memilih item di dropdown
        locationDropdown.onValueChanged.AddListener(OnDropdownChanged);
    }

    void OnDropdownChanged(int dropdownIndex)
    {
        if (mulaiDenganOrbit360)
        {
            if (dropdownIndex == 0)
            {
                MulaiOrbit360();
            }
            else
            {
                PindahKeIndex(dropdownIndex - 1);
            }
        }
        else
        {
            PindahKeIndex(dropdownIndex);
        }
    }

    void SyncDropdownUI()
    {
        if (locationDropdown == null) return;

        int targetDropdownIndex = mulaiDenganOrbit360
            ? (currentIndex < 0 ? 0 : currentIndex + 1)
            : Mathf.Clamp(currentIndex, 0, Mathf.Max(0, daftarAngle.Count - 1));

        if (locationDropdown.value != targetDropdownIndex)
        {
            locationDropdown.SetValueWithoutNotify(targetDropdownIndex);
        }
    }

    // Mengaktifkan kembali mode kamera orbit 360° secara halus
    public void MulaiOrbit360()
    {
        currentTargetSorot = null;

        if (autoSwitchCoroutine != null)
        {
            StopCoroutine(autoSwitchCoroutine);
            autoSwitchCoroutine = null;
        }

        if (waypointCoroutine != null)
        {
            StopCoroutine(waypointCoroutine);
            waypointCoroutine = null;
        }

        if (isOrbiting && activeMoveCoroutine == null) return;

        if (activeMoveCoroutine != null)
        {
            StopCoroutine(activeMoveCoroutine);
            activeMoveCoroutine = null;
        }

        currentIndex = -1;
        SyncDropdownUI();

        Vector3 center = GetOrbitCenterPosition();
        Vector3 dirFromCenter = transform.position - center;
        if (new Vector2(dirFromCenter.x, dirFromCenter.z).sqrMagnitude > 0.0001f)
        {
            currentOrbitAngle = Mathf.Repeat(Mathf.Atan2(dirFromCenter.x, dirFromCenter.z) * Mathf.Rad2Deg, 360f);
        }

        activeMoveCoroutine = StartCoroutine(TransitionToOrbit());
    }

    public void HentikanUntukModeJelajah()
    {
        currentTargetSorot = null;
        isOrbiting = false;
        HentikanCoroutine(ref autoSwitchCoroutine);
        HentikanCoroutine(ref waypointCoroutine);
        HentikanCoroutine(ref activeMoveCoroutine);
    }

    void HentikanCoroutine(ref Coroutine coroutine)
    {
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            coroutine = null;
        }
    }

    IEnumerator TransitionToOrbit()
    {
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        CalculateOrbitPose(currentOrbitAngle, out Vector3 targetPos, out Quaternion targetRot);

        if (durasiKembaliOrbit <= 0f)
        {
            transform.position = targetPos;
            transform.rotation = targetRot;
            isOrbiting = true;
            activeMoveCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < durasiKembaliOrbit)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / durasiKembaliOrbit);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(startPos, targetPos, smoothT);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, smoothT);

            yield return null;
        }

        transform.position = targetPos;
        transform.rotation = targetRot;
        isOrbiting = true;
        activeMoveCoroutine = null;
    }

    // Fungsi utama untuk dipanggil oleh Dropdown atau Button (berdasarkan Index)
    public void PindahKeIndex(int targetIndex)
    {
        if (targetIndex < 0 || targetIndex >= daftarAngle.Count) return;
        if (!isOrbiting && targetIndex == currentIndex && activeMoveCoroutine == null) return;

        // Hentikan mode auto-switch jika user mengambil alih kontrol lewat UI
        if (autoSwitchCoroutine != null)
        {
            StopCoroutine(autoSwitchCoroutine);
            autoSwitchCoroutine = null;
        }

        if (waypointCoroutine != null)
        {
            StopCoroutine(waypointCoroutine);
            waypointCoroutine = null;
        }

        // Hentikan pergerakan curve yang sedang berjalan agar tidak tabrakan
        if (activeMoveCoroutine != null)
        {
            StopCoroutine(activeMoveCoroutine);
            activeMoveCoroutine = null;
        }

        isOrbiting = false;
        currentIndex = targetIndex;
        currentTargetSorot = daftarAngle[targetIndex].targetSorot;
        SyncDropdownUI();

        activeMoveCoroutine = StartCoroutine(MoveToAngleAndFollowWaypoints(daftarAngle[targetIndex]));
    }

    IEnumerator MoveToAngleAndFollowWaypoints(CameraAnglePath path)
    {
        if (path.targetPoint == null)
        {
            activeMoveCoroutine = null;
            yield break;
        }

        if (path.targetSorot != null)
        {
            currentTargetSorot = null;
            yield return TurnTowardPoint(
                path.targetSorot.position - transform.position,
                path.durasiPutarKeTargetSorot);
            currentTargetSorot = path.targetSorot;
        }

        yield return MoveAlongCurve(path);
        activeMoveCoroutine = null;

        if (path.waypointOtomatis != null && path.waypointOtomatis.Count > 0)
        {
            waypointCoroutine = StartCoroutine(FollowWaypoints(path));
        }
    }

    IEnumerator FollowWaypoints(CameraAnglePath path)
    {
        while (true)
        {
            for (int i = 0; i < path.waypointOtomatis.Count; i++)
            {
                CameraWaypoint waypoint = path.waypointOtomatis[i];
                if (waypoint == null || waypoint.targetPoint == null) continue;

                if (!IsValidSpeed(waypoint.kecepatan))
                {
                    Debug.LogError($"Kecepatan waypoint pada angle '{path.namaAngle}' harus lebih besar dari 0.", this);
                    waypointCoroutine = null;
                    yield break;
                }

                yield return MoveToWaypoint(waypoint.targetPoint, waypoint.kecepatan);
            }

            if (path.targetPoint != null)
            {
                if (!IsValidSpeed(path.kecepatanKeTitikAkhir))
                {
                    Debug.LogError($"Kecepatan ke titik akhir pada angle '{path.namaAngle}' harus lebih besar dari 0.", this);
                    waypointCoroutine = null;
                    yield break;
                }

                yield return TurnTowardPoint(
                    path.targetPoint.position - transform.position,
                    path.durasiPutarKeTitikAkhir);
                yield return MoveToWaypoint(path.targetPoint, path.kecepatanKeTitikAkhir, false);
            }

            yield return null;
        }
    }

    bool IsValidSpeed(float speed)
    {
        return speed > 0f && !float.IsNaN(speed) && !float.IsInfinity(speed);
    }

    IEnumerator TurnTowardPoint(Vector3 direction, float duration)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            yield break;
        }

        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

        if (duration <= 0f)
        {
            transform.rotation = targetRotation;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothT);
            yield return null;
        }

        transform.rotation = targetRotation;
    }

    IEnumerator MoveToWaypoint(Transform waypoint, float speed, bool rotateWhileMoving = true)
    {
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        Vector3 endPos = waypoint.position;
        Quaternion endRot = waypoint.rotation;
        Vector3 movement = endPos - startPos;
        float distance = movement.magnitude;
        float duration = distance / speed;

        if (rotateWhileMoving && currentTargetSorot == null && distance > 0.0001f &&
            Vector3.Dot(endRot * Vector3.forward, movement / distance) < 0f)
        {
            endRot = Quaternion.LookRotation(-(endRot * Vector3.forward), endRot * Vector3.up);
        }

        if (duration <= 0.0001f)
        {
            transform.position = endPos;
            if (rotateWhileMoving && currentTargetSorot == null)
            {
                transform.rotation = endRot;
            }
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(startPos, endPos, smoothT);
            if (rotateWhileMoving && currentTargetSorot == null)
            {
                transform.rotation = Quaternion.Slerp(startRot, endRot, smoothT);
            }
            yield return null;
        }

        transform.position = endPos;
        if (rotateWhileMoving && currentTargetSorot == null)
        {
            transform.rotation = endRot;
        }
    }

    // Fungsi opsional jika ingin memakai tombol UI "Next" & "Previous"
    public void PindahBerikutnya()
    {
        if (daftarAngle.Count == 0) return;

        int nextIndex = currentIndex + 1;
        if (nextIndex >= daftarAngle.Count)
        {
            if (loop) nextIndex = 0;
            else return;
        }
        PindahKeIndex(nextIndex);
    }

    public void PindahSebelumnya()
    {
        if (daftarAngle.Count == 0) return;

        int prevIndex = currentIndex - 1;
        if (prevIndex < 0)
        {
            if (loop || currentIndex < 0) prevIndex = daftarAngle.Count - 1;
            else return;
        }
        PindahKeIndex(prevIndex);
    }

    IEnumerator AutoSwitchRoutine()
    {
        if (daftarAngle.Count == 0) yield break;

        while (true)
        {
            yield return new WaitForSeconds(intervalPindah);

            int nextIndex = currentIndex + 1;
            if (nextIndex >= daftarAngle.Count)
            {
                if (loop) nextIndex = 0;
                else yield break;
            }

            isOrbiting = false;
            currentIndex = nextIndex;
            currentTargetSorot = daftarAngle[nextIndex].targetSorot;
            SyncDropdownUI();

            activeMoveCoroutine = StartCoroutine(MoveAlongCurve(daftarAngle[nextIndex]));
            yield return activeMoveCoroutine;
        }
    }

    IEnumerator MoveAlongCurve(CameraAnglePath path)
    {
        if (path.targetPoint == null) yield break;

        Vector3 p0 = transform.position;
        Quaternion startRot = transform.rotation;

        Vector3 p3 = path.targetPoint.position;
        Quaternion endRot = path.targetPoint.rotation;

        if (path.durasiGerak <= 0f)
        {
            transform.position = p3;
            transform.rotation = endRot;
            activeMoveCoroutine = null;
            yield break;
        }

        Vector3 p1 = path.controlPoint1 != null ? path.controlPoint1.position : Vector3.Lerp(p0, p3, 0.33f);
        Vector3 p2 = path.controlPoint2 != null ? path.controlPoint2.position : Vector3.Lerp(p0, p3, 0.66f);

        float elapsed = 0f;
        while (elapsed < path.durasiGerak)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / path.durasiGerak);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.position = CalculateCubicBezier(smoothT, p0, p1, p2, p3);
            if (currentTargetSorot == null)
            {
                transform.rotation = Quaternion.Slerp(startRot, endRot, smoothT);
            }

            yield return null;
        }

        transform.position = p3;
        if (currentTargetSorot == null)
        {
            transform.rotation = endRot;
        }
        activeMoveCoroutine = null;
    }

    Vector3 CalculateCubicBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;

        Vector3 point = uuu * p0;
        point += 3f * uu * t * p1;
        point += 3f * u * tt * p2;
        point += ttt * p3;
        return point;
    }

    void OnDrawGizmos()
    {
        if (mulaiDenganOrbit360)
        {
            Vector3 center = orbitCenter != null
                ? orbitCenter.position + orbitCenterOffset
                : (Application.isPlaying ? resolvedOrbitCenter : orbitCenterOffset);

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(center, 0.5f);

            int segments = 36;
            Vector3 prevOrbitPoint = center + new Vector3(0f, orbitHeight, orbitRadius);
            for (int step = 1; step <= segments; step++)
            {
                float rad = (step / (float)segments) * Mathf.PI * 2f;
                Vector3 nextOrbitPoint = center + new Vector3(Mathf.Sin(rad) * orbitRadius, orbitHeight, Mathf.Cos(rad) * orbitRadius);
                Gizmos.DrawLine(prevOrbitPoint, nextOrbitPoint);
                prevOrbitPoint = nextOrbitPoint;
            }
        }

        if (daftarAngle == null) return;

        for (int i = 0; i < daftarAngle.Count; i++)
        {
            CameraAnglePath path = daftarAngle[i];
            if (path.targetPoint == null || path.waypointOtomatis == null || path.waypointOtomatis.Count == 0) continue;

            Gizmos.color = Color.magenta;
            Vector3 previousPoint = path.targetPoint.position;
            foreach (CameraWaypoint waypoint in path.waypointOtomatis)
            {
                if (waypoint == null || waypoint.targetPoint == null) continue;
                Gizmos.DrawLine(previousPoint, waypoint.targetPoint.position);
                Gizmos.DrawSphere(waypoint.targetPoint.position, 0.2f);
                previousPoint = waypoint.targetPoint.position;
            }
            Gizmos.DrawLine(previousPoint, path.targetPoint.position);
        }

        if (daftarAngle.Count < 2) return;

        for (int i = 0; i < daftarAngle.Count; i++)
        {
            int prevIndex = (i == 0) ? daftarAngle.Count - 1 : i - 1;
            if (!loop && i == 0) continue;

            var startNode = daftarAngle[prevIndex].targetPoint;
            var endNode = daftarAngle[i].targetPoint;

            if (startNode == null || endNode == null) continue;

            Vector3 p0 = startNode.position;
            Vector3 p3 = endNode.position;
            Vector3 p1 = daftarAngle[i].controlPoint1 != null ? daftarAngle[i].controlPoint1.position : Vector3.Lerp(p0, p3, 0.33f);
            Vector3 p2 = daftarAngle[i].controlPoint2 != null ? daftarAngle[i].controlPoint2.position : Vector3.Lerp(p0, p3, 0.66f);

            Gizmos.color = Color.cyan;
            Vector3 prevPoint = p0;
            for (int step = 1; step <= 25; step++)
            {
                float t = step / 25f;
                Vector3 currentPoint = CalculateCubicBezier(t, p0, p1, p2, p3);
                Gizmos.DrawLine(prevPoint, currentPoint);
                prevPoint = currentPoint;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(p0, p1);
            Gizmos.DrawLine(p3, p2);
        }
    }
}