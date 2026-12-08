using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SmartLightingLampRestorer
{
    private struct SavedLampEntry
    {
        public string name;
        public Vector3 localPos;
        public long meshLocalId;

        public SavedLampEntry(string name, float x, float y, float z, long meshLocalId)
        {
            this.name = name;
            this.localPos = new Vector3(x, y, z);
            this.meshLocalId = meshLocalId;
        }
    }

    private static readonly Vector3 SawParentPos = new Vector3(-18.599352f, 4.9212317f, -1.8328834f);
    private static readonly Vector3 PascaParentPos = new Vector3(14.280846f, 0.38765308f, 44.22013f);
    private static readonly Quaternion DefaultLampRot = new Quaternion(0.40821788f, -0.23456968f, 0.10938163f, 0.8754261f);
    private static readonly Color WarmLampColor = new Color(1f, 0.95686275f, 0.8392157f, 1f);

    // Data asli 16 Lampu SAW dari backup git stash (2af9dc1:Assets/Scenes/SampleScene.unity)
    private static readonly SavedLampEntry[] SawLamps = new SavedLampEntry[]
    {
        new SavedLampEntry("LampuGedungSAW",      20.044352f, -0.11623192f, -39.077118f,  3309058948690836753L),
        new SavedLampEntry("LampuGedungSAW (1)",  20.044352f, -0.11623192f, -35.168118f,  9217988421591859276L),
        new SavedLampEntry("LampuGedungSAW (2)",  20.044352f, -0.11623192f, -31.210115f,  4517768156788561413L),
        new SavedLampEntry("LampuGedungSAW (3)",  20.044352f, -0.11623192f, -27.259115f, -4248926160563484235L),
        new SavedLampEntry("LampuGedungSAW (4)",  20.044352f, -0.11623192f, -23.351116f,  -678603003855169466L),
        new SavedLampEntry("LampuGedungSAW (5)",  20.044352f, -0.11623192f, -19.363115f, -7762246818438271009L),
        new SavedLampEntry("LampuGedungSAW (6)",  20.044352f, -0.11623192f, -15.427116f, -1478736359212621045L),
        new SavedLampEntry("LampuGedungSAW (7)",  20.044352f, -0.11623192f, -11.445116f,  2324203078227079879L),
        new SavedLampEntry("LampuGedungSAW (8)",  20.044352f, -0.11623192f,  -3.5851169f, -7297638068709803010L),
        new SavedLampEntry("LampuGedungSAW (9)",  20.044352f, -0.11623192f,  -7.519117f,   3174596352889261792L),
        new SavedLampEntry("LampuGedungSAW (10)", 37.097f,    -0.11623192f,   4.793f,      2869600725482049312L),
        new SavedLampEntry("LampuGedungSAW (11)", 33.22f,     -0.11623192f,   4.538f,     -6730496083175122308L),
        new SavedLampEntry("LampuGedungSAW (12)",  9.72f,     -0.11623192f,   7.054f,     -5879458189521499853L),
        new SavedLampEntry("LampuGedungSAW (13)",  9.22f,     -0.11623192f,  11.11f,       -727298320548437753L),
        new SavedLampEntry("LampuGedungSAW (15)",  9.22f,     -0.11623192f,  15.09f,      -4406795751420161434L),
        new SavedLampEntry("LampuGedungSAW (16)", 29.256f,    -0.11623192f,   4.538f,     -3928217124429411833L)
    };

    // Data asli Lampu Pasca dari backup git stash (2af9dc1:Assets/Scenes/SampleScene.unity)
    private static readonly SavedLampEntry[] PascaLamps = new SavedLampEntry[]
    {
        new SavedLampEntry("LampuGedungPasca",      -14.283f,    4.011f,    -17.119f, -6588225048015726481L),
        new SavedLampEntry("LampuGedungPasca (1)",  -14.780846f, 3.915f,    -10.211f,  7011117801984963676L),
        new SavedLampEntry("LampuGedungPasca (2)",  -14.780846f, 3.928f,     -3.51f,   6807918708405219437L),
        new SavedLampEntry("LampuGedungPasca (3)",  -14.780846f, 3.827f,      3.376f,  1227922362702627059L),
        new SavedLampEntry("LampuGedungPasca (4)",  -14.406f,    3.871f,     10.366f,  4085530714594288325L),
        new SavedLampEntry("LampuGedungPasca (6)",  -14.780846f, 3.819f,     17.325f,   124793705607530340L),
        new SavedLampEntry("LampuGedungPasca (8)",  -14.780846f, 3.7123468f, 24.417f,  3286784110561388072L),
        new SavedLampEntry("LampuGedungPasca (9)",  -14.349f,    3.7123468f, 30.933f,  8946011682159537095L),
        new SavedLampEntry("LampuGedungPasca (10)", -14.246f,    3.7123468f, 38.33f,    987385258759768131L),
        new SavedLampEntry("LampuGedungPasca (12)", -14.381f,    3.7123468f, 45.037f, -4169047011456481622L)
    };

    public static bool IsMissingFullLampSetup(DigitalTwinManager manager)
    {
        if (manager == null) manager = Object.FindObjectOfType<DigitalTwinManager>();
        if (manager == null) return false;

        int c1 = CountValidLights(manager.lampuGedung1);
        int c2 = CountValidLights(manager.lampuGedung2);
        return c1 < 16 || c2 < 10;
    }

    private static int CountValidLights(Light[] arr)
    {
        if (arr == null) return 0;
        int n = 0;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] != null) n++;
        }
        return n;
    }

    [MenuItem("Tools/Smart Lighting/Pulihkan 16 Lampu SAW & Lampu Pasca (Dari Stash)")]
    public static void RestoreAllLampsMenu()
    {
        DigitalTwinManager manager = Object.FindObjectOfType<DigitalTwinManager>();
        if (manager == null)
        {
            EditorUtility.DisplayDialog("DigitalTwinManager Tidak Ditemukan",
                "Pastikan scene DigitalTwin sedang terbuka di Unity Editor.", "OK");
            return;
        }
        RestoreAllLamps(manager);
    }

    public static void RestoreAllLamps(DigitalTwinManager manager)
    {
        if (manager == null) return;

        // 1. Kumpulkan seluruh MeshRenderer dari model FBX bangunan untuk mencocokkan mesh lampu (Emission)
        Dictionary<long, MeshRenderer> fbxRenderersById = new Dictionary<long, MeshRenderer>();
        List<MeshRenderer> allBuildingRenderers = new List<MeshRenderer>();

        MeshRenderer[] sceneRenderers = Object.FindObjectsOfType<MeshRenderer>(true);
        for (int i = 0; i < sceneRenderers.Length; i++)
        {
            MeshRenderer mr = sceneRenderers[i];
            if (mr == null) continue;
            if (mr.gameObject.name.StartsWith("CloudPuff_") || mr.GetComponentInParent<LowPolyCloudBaseGenerator>() != null)
            {
                continue;
            }

            allBuildingRenderers.Add(mr);

            MeshRenderer sourceObj = PrefabUtility.GetCorrespondingObjectFromSource(mr);
            if (sourceObj != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sourceObj, out _, out long localId))
            {
                if (!fbxRenderersById.ContainsKey(localId))
                {
                    fbxRenderersById.Add(localId, mr);
                }
            }
        }

        // 2. Hapus grup lama atau 2 lampu tunggal placeholder di root agar tidak duplikat
        RemoveRootObjectIfExists("Lampu SAW");
        RemoveRootObjectIfExists("Lampu Pasca");
        RemoveRootSingleLampIfPlaceholder("LampuGedungSAW");
        RemoveRootSingleLampIfPlaceholder("LampuGedungPasca");

        HashSet<Renderer> usedRenderers = new HashSet<Renderer>();

        // 3. Buat grup "Lampu SAW" beserta 16 Point Light & 16 MeshRenderer
        GameObject sawGroup = new GameObject("Lampu SAW");
        Undo.RegisterCreatedObjectUndo(sawGroup, "Pulihkan 16 Lampu SAW");
        sawGroup.transform.position = SawParentPos;
        sawGroup.transform.rotation = Quaternion.identity;
        sawGroup.transform.localScale = Vector3.one;

        List<Light> sawLights = new List<Light>(SawLamps.Length);
        List<Renderer> sawMeshes = new List<Renderer>(SawLamps.Length);

        for (int i = 0; i < SawLamps.Length; i++)
        {
            Light l = CreatePointLamp(SawLamps[i].name, sawGroup.transform, SawLamps[i].localPos);
            sawLights.Add(l);

            Renderer matchedMesh = MatchLampRenderer(SawLamps[i].meshLocalId, l.transform.position, fbxRenderersById, allBuildingRenderers, usedRenderers);
            if (matchedMesh != null) usedRenderers.Add(matchedMesh);
            sawMeshes.Add(matchedMesh);
        }

        // 4. Buat grup "Lampu Pasca" beserta Point Light & MeshRenderer dari stash
        GameObject pascaGroup = new GameObject("Lampu Pasca");
        Undo.RegisterCreatedObjectUndo(pascaGroup, "Pulihkan Lampu Pasca");
        pascaGroup.transform.position = PascaParentPos;
        pascaGroup.transform.rotation = Quaternion.identity;
        pascaGroup.transform.localScale = Vector3.one;

        List<Light> pascaLights = new List<Light>(PascaLamps.Length + 2);
        List<Renderer> pascaMeshes = new List<Renderer>(PascaLamps.Length + 2);

        Material referencePascaLampMat = null;
        Vector3 referencePascaMeshSize = Vector3.zero;
        Vector3 avgLightOffsetFromMesh = new Vector3(0f, -0.25f, 0f);
        int offsetSampleCount = 0;
        Vector3 offsetSum = Vector3.zero;

        for (int i = 0; i < PascaLamps.Length; i++)
        {
            Light l = CreatePointLamp(PascaLamps[i].name, pascaGroup.transform, PascaLamps[i].localPos);
            pascaLights.Add(l);

            Renderer matchedMesh = MatchLampRenderer(PascaLamps[i].meshLocalId, l.transform.position, fbxRenderersById, allBuildingRenderers, usedRenderers);
            if (matchedMesh != null)
            {
                usedRenderers.Add(matchedMesh);
                if (referencePascaLampMat == null && matchedMesh.sharedMaterial != null)
                {
                    referencePascaLampMat = matchedMesh.sharedMaterial;
                    referencePascaMeshSize = matchedMesh.bounds.size;
                }
                offsetSum += (l.transform.position - matchedMesh.bounds.center);
                offsetSampleCount++;
            }
            pascaMeshes.Add(matchedMesh);
        }

        if (offsetSampleCount > 0)
        {
            avgLightOffsetFromMesh = offsetSum / offsetSampleCount;
        }

        // 5. Cek otomatis apakah ada mesh kap lampu Pasca ke-11 di model 3D PascaSAW yang belum masuk daftar 10 stash
        if (referencePascaLampMat != null)
        {
            float expectedWorldX = PascaParentPos.x - 14.55f; // Jalur koridor Pasca berada di sekitar X ~ -0.27
            List<MeshRenderer> extraPascaMeshes = new List<MeshRenderer>();

            for (int i = 0; i < allBuildingRenderers.Count; i++)
            {
                MeshRenderer candidate = allBuildingRenderers[i];
                if (candidate == null || usedRenderers.Contains(candidate)) continue;
                if (candidate.sharedMaterial != referencePascaLampMat) continue;

                Vector3 cCenter = candidate.bounds.center;
                Vector3 cSize = candidate.bounds.size;

                // Pastikan berada di koridor Gedung Pasca dan ukuran mesh kap lampu serupa
                bool inPascaCorridor = Mathf.Abs(cCenter.x - expectedWorldX) < 5.0f && cCenter.z > 18.0f && cCenter.y > 2.5f && cCenter.y < 6.5f;
                bool similarFixtureSize = referencePascaMeshSize.magnitude < 0.01f ||
                                          (cSize.magnitude > referencePascaMeshSize.magnitude * 0.4f &&
                                           cSize.magnitude < referencePascaMeshSize.magnitude * 2.2f);

                if (inPascaCorridor && similarFixtureSize)
                {
                    extraPascaMeshes.Add(candidate);
                }
            }

            extraPascaMeshes.Sort((a, b) => a.bounds.center.z.CompareTo(b.bounds.center.z));
            for (int e = 0; e < extraPascaMeshes.Count; e++)
            {
                MeshRenderer extraMr = extraPascaMeshes[e];
                usedRenderers.Add(extraMr);

                Vector3 worldLightPos = extraMr.bounds.center + avgLightOffsetFromMesh;
                Vector3 localLightPos = pascaGroup.transform.InverseTransformPoint(worldLightPos);
                string extraName = $"LampuGedungPasca (Auto {pascaLights.Count + 1})";

                Light extraLight = CreatePointLamp(extraName, pascaGroup.transform, localLightPos);
                pascaLights.Add(extraLight);
                pascaMeshes.Add(extraMr);
            }
        }

        // 6. Simpan ke DigitalTwinManager
        Undo.RecordObject(manager, "Pulihkan Daftar Lampu SAW & Pasca");
        manager.lampuGedung1 = sawLights.ToArray();
        manager.meshLampuGedung1 = sawMeshes.ToArray();
        manager.lampuGedung2 = pascaLights.ToArray();
        manager.meshLampuGedung2 = pascaMeshes.ToArray();
        EditorUtility.SetDirty(manager);

        DayNightAtmosphereController atmo = Object.FindObjectOfType<DayNightAtmosphereController>();
        bool shouldEnableLightNow = atmo != null && atmo.AdalahMalam;
        for (int i = 0; i < sawLights.Count; i++)
        {
            if (sawLights[i] != null) sawLights[i].enabled = shouldEnableLightNow;
        }
        for (int i = 0; i < pascaLights.Count; i++)
        {
            if (pascaLights[i] != null) pascaLights[i].enabled = shouldEnableLightNow;
        }
        if (atmo != null)
        {
            atmo.RefreshPointLightCache();
        }

        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Selection.activeGameObject = sawGroup;

        int matchedSawMeshCount = CountNonNull(sawMeshes);
        int matchedPascaMeshCount = CountNonNull(pascaMeshes);

        Debug.Log($"[SmartLighting] Berhasil memulihkan {sawLights.Count} Lampu SAW ({matchedSawMeshCount} mesh) & {pascaLights.Count} Lampu Pasca ({matchedPascaMeshCount} mesh) dari backup git stash!");
        EditorUtility.DisplayDialog(
            "Lampu Berhasil Dipulihkan!",
            $"Berhasil mengembalikan tatanan lampu kamu ke scene DigitalTwin:\n\n" +
            $"• Gedung 1 (Lampu SAW): {sawLights.Count} Point Light + {matchedSawMeshCount} Mesh Emission\n" +
            $"• Gedung 2 (Lampu Pasca): {pascaLights.Count} Point Light + {matchedPascaMeshCount} Mesh Emission\n\n" +
            "Jangan lupa tekan Ctrl + S untuk menyimpan scene!",
            "Mantap!"
        );
    }

    private static int CountNonNull(List<Renderer> list)
    {
        int c = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null) c++;
        }
        return c;
    }

    private static Light CreatePointLamp(string objName, Transform parent, Vector3 localPos)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = DefaultLampRot;
        go.transform.localScale = Vector3.one;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = WarmLampColor;
        light.intensity = 1f;
        light.range = 10f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 1f;
        light.shadowBias = 0.05f;
        light.shadowNormalBias = 0.4f;
        light.shadowNearPlane = 0.2f;

        return light;
    }

    private static Renderer MatchLampRenderer(
        long targetLocalId,
        Vector3 lightWorldPos,
        Dictionary<long, MeshRenderer> byLocalId,
        List<MeshRenderer> allRenderers,
        HashSet<Renderer> usedRenderers)
    {
        if (byLocalId.TryGetValue(targetLocalId, out MeshRenderer exact) && exact != null)
        {
            return exact;
        }

        // Fallback: cari mesh kap lampu berukuran kecil terdekat dari titik lampu
        MeshRenderer nearest = null;
        float bestDist = 3.2f;
        for (int i = 0; i < allRenderers.Count; i++)
        {
            MeshRenderer mr = allRenderers[i];
            if (mr == null || usedRenderers.Contains(mr)) continue;
            if (mr.bounds.size.magnitude > 4.0f) continue; // Abaikan tembok/lantai besar

            float d = Vector3.Distance(mr.bounds.center, lightWorldPos);
            if (d < bestDist)
            {
                bestDist = d;
                nearest = mr;
            }
        }
        return nearest;
    }

    private static void RemoveRootObjectIfExists(string rootName)
    {
        GameObject[] allObjects = Object.FindObjectsOfType<GameObject>(true);
        for (int i = 0; i < allObjects.Length; i++)
        {
            if (allObjects[i] != null && allObjects[i].transform.parent == null && allObjects[i].name == rootName)
            {
                Undo.DestroyObjectImmediate(allObjects[i]);
            }
        }
    }

    private static void RemoveRootSingleLampIfPlaceholder(string lampName)
    {
        GameObject[] allObjects = Object.FindObjectsOfType<GameObject>(true);
        for (int i = 0; i < allObjects.Length; i++)
        {
            GameObject go = allObjects[i];
            if (go != null && go.transform.parent == null && go.name == lampName && go.GetComponent<Light>() != null && go.transform.childCount == 0)
            {
                Undo.DestroyObjectImmediate(go);
            }
        }
    }
}

[CustomEditor(typeof(DigitalTwinManager))]
public class DigitalTwinManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DigitalTwinManager mgr = (DigitalTwinManager)target;

        if (SmartLightingLampRestorer.IsMissingFullLampSetup(mgr))
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.HelpBox(
                "Tatanan lengkap 16 Lampu SAW & Lampu Pasca kamu ditemukan aman di backup Git Stash (SampleScene.unity)!\nKlik tombol hijau di bawah untuk mengembalikan semuanya beserta Mesh Emission ke scene ini.",
                MessageType.Warning
            );
            GUI.backgroundColor = new Color(0.22f, 0.82f, 0.45f, 1f);
            if (GUILayout.Button("Pulihkan 16 Lampu SAW & Lampu Pasca Sekarang", GUILayout.Height(34)))
            {
                SmartLightingLampRestorer.RestoreAllLamps(mgr);
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(6);
        }

        DrawDefaultInspector();
    }
}
