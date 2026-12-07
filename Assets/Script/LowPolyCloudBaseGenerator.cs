using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class LowPolyCloudBaseGenerator : MonoBehaviour
{
    [Header("Material Awan")]
    public Material cloudMaterial;

    [Header("Area Hamparan Awan (Sesuaikan Ukuran Gedung)")]
    public Vector2 areaSize = new Vector2(45f, 30f);
    public float yOffset = -1.2f;
    public int jumlahGumpalan = 85;

    [Header("Ukuran & Bentuk Gumpalan")]
    public Vector2 skalaHorizontal = new Vector2(3.5f, 8.5f);
    public Vector2 skalaVertikal = new Vector2(1.5f, 3.5f);
    public int seed = 42;

    [Header("Animasi Mengambang (Saat Play)")]
    public bool animasiMengambang = true;
    public float kecepatanAmbang = 0.6f;
    public float tinggiAmbang = 0.25f;

    private List<Transform> cloudPuffs = new List<Transform>();
    private List<Vector3> initialLocalPos = new List<Vector3>();

    void Start()
    {
        if (transform.childCount == 0)
        {
            GenerateClouds();
        }
        else
        {
            CacheChildren();
        }
    }

    [ContextMenu("Generate Low Poly Clouds")]
    public void GenerateClouds()
    {
        // Hapus awan lama jika ada
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
        cloudPuffs.Clear();
        initialLocalPos.Clear();

        Random.InitState(seed);
        Mesh lowPolyMesh = CreateIcosphereMesh();

        for (int i = 0; i < jumlahGumpalan; i++)
        {
            GameObject puff = new GameObject("CloudPuff_" + i);
            puff.transform.SetParent(transform, false);

            // Sebar posisi dengan distribusi elips agar lebih padat di bawah bangunan & tipis di pinggir
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Mathf.Sqrt(Random.Range(0f, 1f)); // Akar kuadrat agar sebaran merata
            float posX = Mathf.Cos(angle) * dist * (areaSize.x * 0.5f);
            float posZ = Mathf.Sin(angle) * dist * (areaSize.y * 0.5f);

            // Bagian pinggir dibuat sedikit lebih turun agar tampak melengkung ke bawah
            float edgeDrop = dist * dist * 1.5f;
            float posY = yOffset - edgeDrop + Random.Range(-0.5f, 0.5f);

            puff.transform.localPosition = new Vector3(posX, posY, posZ);
            puff.transform.localRotation = Quaternion.Euler(
                Random.Range(-15f, 15f),
                Random.Range(0f, 360f),
                Random.Range(-15f, 15f)
            );

            // Skala makin kecil di area pinggir luar
            float edgeScale = Mathf.Lerp(1.1f, 0.55f, dist);
            float sx = Random.Range(skalaHorizontal.x, skalaHorizontal.y) * edgeScale;
            float sy = Random.Range(skalaVertikal.x, skalaVertikal.y) * edgeScale;
            float sz = Random.Range(skalaHorizontal.x, skalaHorizontal.y) * edgeScale;
            puff.transform.localScale = new Vector3(sx, sy, sz);

            MeshFilter mf = puff.AddComponent<MeshFilter>();
            mf.sharedMesh = lowPolyMesh;

            MeshRenderer mr = puff.AddComponent<MeshRenderer>();
            if (cloudMaterial != null)
            {
                mr.sharedMaterial = cloudMaterial;
            }

            cloudPuffs.Add(puff.transform);
            initialLocalPos.Add(puff.transform.localPosition);
        }
    }

    void CacheChildren()
    {
        cloudPuffs.Clear();
        initialLocalPos.Clear();
        foreach (Transform child in transform)
        {
            cloudPuffs.Add(child);
            initialLocalPos.Add(child.localPosition);
        }
    }

    void Update()
    {
        if (!Application.isPlaying || !animasiMengambang) return;

        for (int i = 0; i < cloudPuffs.Count; i++)
        {
            if (cloudPuffs[i] == null) continue;
            float wave = Mathf.Sin(Time.time * kecepatanAmbang + i * 0.7f) * tinggiAmbang;
            cloudPuffs[i].localPosition = initialLocalPos[i] + new Vector3(0f, wave, 0f);
        }
    }

    // Membuat mesh Icosphere 20 sisi beraturan untuk gaya low-poly
    Mesh CreateIcosphereMesh()
    {
        Mesh mesh = new Mesh();
        float t = (1f + Mathf.Sqrt(5f)) / 2f;

        Vector3[] verts = new Vector3[]
        {
            new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
            new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
            new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
            new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
            new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
            new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
        };

        int[] tris = new int[]
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };

        // Split vertices per segitiga agar shading setiap sisi tajam (flat shading)
        Vector3[] flatVerts = new Vector3[tris.Length];
        int[] flatTris = new int[tris.Length];
        for (int i = 0; i < tris.Length; i++)
        {
            flatVerts[i] = verts[tris[i]];
            flatTris[i] = i;
        }

        mesh.vertices = flatVerts;
        mesh.triangles = flatTris;
        mesh.RecalculateNormals();
        return mesh;
    }
}