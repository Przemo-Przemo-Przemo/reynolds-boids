using UnityEngine;
using UnityEngine.Rendering;

// Otoczenie akwarium: piaskowa płyta pod zbiornikiem, bryła wody z falującą powierzchnią i promienie światła.
// Rozmiar bierze z BoidsManager.BoundsSize (obiekt musi być dzieckiem BoidsManagera).
// Działa też w trybie edycji, więc zmiana rozmiaru akwarium od razu przebudowuje otoczenie.
[ExecuteAlways]
public class AquariumEnvironment : MonoBehaviour
{
    [Header("Materiały")]
    [SerializeField] private Material sandMaterial;
    [SerializeField] private Material waterMaterial;
    [SerializeField] private Material raysMaterial;

    [Header("Piasek")]
    [SerializeField] private float sandHeight = 2f;

    [Header("Woda")]
    [SerializeField, Range(4, 128)] private int waveSegments = 64; // gęstość siatki powierzchni (fale)

    [Header("Promienie światła")]
    [SerializeField, Range(0, 16)] private int rayCount = 6;
    [SerializeField] private float rayWidth = 2.5f;
    [SerializeField] private float rayTilt = 12f;  // nachylenie promieni w stopniach
    [SerializeField] private int raySeed = 7;

    private static readonly int TankBottomId = Shader.PropertyToID("_TankBottomY");
    private static readonly int TankTopId = Shader.PropertyToID("_TankTopY");

    private BoidsManager manager;
    private Mesh waterMesh;
    private Vector3 builtSize;
    private int builtHash;
    private MaterialPropertyBlock block;

    private void OnEnable()
    {
        manager = GetComponentInParent<BoidsManager>();
        Refresh(force: true);
    }

    // Ręczna przebudowa z menu kontekstowego komponentu
    [ContextMenu("Przebuduj akwarium")]
    private void ForceRebuild() => Refresh(force: true);

    private void OnDisable()
    {
        if (waterMesh != null)
        {
            if (Application.isPlaying) Destroy(waterMesh);
            else DestroyImmediate(waterMesh);
            waterMesh = null;
        }
    }

    private void OnValidate()
    {
        builtSize = Vector3.zero; // przebudowa w najbliższym Update (w OnValidate nie wolno tworzyć obiektów)
    }

    private void Update() => Refresh(force: false);

    private void Refresh(bool force)
    {
        if (manager == null) manager = GetComponentInParent<BoidsManager>();
        if (manager == null) return;

        int hash = Hash();
        if (force || manager.BoundsSize != builtSize || hash != builtHash || waterMesh == null)
        {
            Rebuild();
            builtSize = manager.BoundsSize;
            builtHash = hash;
        }

        UpdateWaterUniforms();
        FaceRaysToCamera();
    }

    private int Hash()
    {
        return waveSegments * 31 + rayCount * 997 + raySeed * 7919
             + rayWidth.GetHashCode() + sandHeight.GetHashCode() * 3 + rayTilt.GetHashCode() * 5
             + (sandMaterial ? sandMaterial.GetHashCode() : 0) + (waterMaterial ? waterMaterial.GetHashCode() : 0)
             + (raysMaterial ? raysMaterial.GetHashCode() : 0);
    }

    private void Rebuild()
    {
        Vector3 size = manager.BoundsSize;
        Vector3 half = size * 0.5f;
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        // Piasek: prostopadłościan pod dnem zbiornika
        Transform sand = GetOrCreate("Sand", PrimitiveType.Cube);
        sand.localPosition = new Vector3(0f, -half.y - sandHeight * 0.5f, 0f);
        sand.localRotation = Quaternion.identity;
        sand.localScale = new Vector3(size.x, sandHeight, size.z);
        sand.GetComponent<MeshRenderer>().sharedMaterial = sandMaterial;

        // Woda: pudełko bez dna z gęstą siatką na górze
        Transform water = GetOrCreate("Water", null);
        water.localPosition = Vector3.zero;
        water.localRotation = Quaternion.identity;
        water.localScale = Vector3.one;
        var filter = water.GetComponent<MeshFilter>();
        if (filter == null) filter = water.gameObject.AddComponent<MeshFilter>();
        var renderer = water.GetComponent<MeshRenderer>();
        if (renderer == null) renderer = water.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = waterMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        if (waterMesh == null)
        {
            waterMesh = new Mesh { name = "AquariumWater", hideFlags = HideFlags.HideAndDontSave };
        }
        BuildWaterMesh(waterMesh, half, waveSegments, waterMaterial);
        filter.sharedMesh = waterMesh;

        // Promienie światła: pionowe paski w środku zbiornika
        Transform rays = GetOrCreate("LightRays", null);
        rays.localPosition = Vector3.zero;
        for (int i = rays.childCount - 1; i >= rayCount; i--)
        {
            DestroyObj(rays.GetChild(i).gameObject);
        }

        var rng = new System.Random(raySeed);
        for (int i = 0; i < rayCount; i++)
        {
            Transform ray = i < rays.childCount ? rays.GetChild(i) : CreatePrimitiveChild(rays, "Ray " + i, PrimitiveType.Quad);
            float x = Mathf.Lerp(-half.x + rayWidth, half.x - rayWidth, (float)rng.NextDouble());
            float z = Mathf.Lerp(-half.z + rayWidth, half.z - rayWidth, (float)rng.NextDouble());
            ray.localPosition = new Vector3(x, 0f, z);
            ray.localScale = new Vector3(rayWidth, size.y, 1f);
            var r = ray.GetComponent<MeshRenderer>();
            r.sharedMaterial = raysMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    // Wysokość dna i powierzchni dla gradientu głębokości w shaderze wody
    private void UpdateWaterUniforms()
    {
        Transform water = transform.Find("Water");
        if (water == null) return;
        var renderer = water.GetComponent<MeshRenderer>();
        block ??= new MaterialPropertyBlock();

        float halfY = manager.BoundsSize.y * 0.5f;
        renderer.GetPropertyBlock(block);
        block.SetFloat(TankBottomId, transform.position.y - halfY);
        block.SetFloat(TankTopId, transform.position.y + halfY);
        renderer.SetPropertyBlock(block);
    }

    // Promienie obracają się wokół osi Y w stronę kamery, żeby nie było widać, że to płaskie paski
    private void FaceRaysToCamera()
    {
        Camera cam = Camera.main;
        Transform rays = transform.Find("LightRays");
        if (cam == null || rays == null) return;

        foreach (Transform ray in rays)
        {
            Vector3 toCam = cam.transform.position - ray.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude < 1e-4f) continue;
            ray.rotation = Quaternion.LookRotation(toCam) * Quaternion.Euler(0f, 0f, rayTilt);
        }
    }

    // Kolor wierzchołka: r = powierzchnia wody, g = wierzchołek przesuwany przez fale
    private static void BuildWaterMesh(Mesh mesh, Vector3 half, int n, Material material)
    {
        var verts = new System.Collections.Generic.List<Vector3>();
        var normals = new System.Collections.Generic.List<Vector3>();
        var colors = new System.Collections.Generic.List<Color>();
        var tris = new System.Collections.Generic.List<int>();

        // Góra: siatka (n+1)x(n+1)
        int start = verts.Count;
        for (int j = 0; j <= n; j++)
        {
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(-half.x, half.x, i / (float)n);
                float z = Mathf.Lerp(-half.z, half.z, j / (float)n);
                verts.Add(new Vector3(x, half.y, z));
                normals.Add(Vector3.up);
                colors.Add(new Color(1f, 1f, 0f, 0f));
            }
        }
        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++)
            {
                int v0 = start + j * (n + 1) + i;
                int v1 = v0 + (n + 1);
                int v2 = v1 + 1;
                int v3 = v0 + 1;
                tris.Add(v0); tris.Add(v1); tris.Add(v2);
                tris.Add(v0); tris.Add(v2); tris.Add(v3);
            }
        }

        // Ściany boczne (widziane z zewnątrz): środek ściany, kierunek "w prawo" i normalna
        AddWall(new Vector3(0, 0, -half.z), Vector3.right, half.x, Vector3.back);
        AddWall(new Vector3(0, 0, half.z), Vector3.left, half.x, Vector3.forward);
        AddWall(new Vector3(-half.x, 0, 0), Vector3.back, half.z, Vector3.left);
        AddWall(new Vector3(half.x, 0, 0), Vector3.forward, half.z, Vector3.right);

        void AddWall(Vector3 center, Vector3 right, float halfWidth, Vector3 normal)
        {
            int s = verts.Count;
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = center + right * Mathf.Lerp(-halfWidth, halfWidth, i / (float)n);
                verts.Add(new Vector3(p.x, -half.y, p.z)); normals.Add(normal); colors.Add(new Color(0f, 0f, 0f, 0f));
                verts.Add(new Vector3(p.x, half.y, p.z)); normals.Add(normal); colors.Add(new Color(0f, 1f, 0f, 0f));
            }
            for (int i = 0; i < n; i++)
            {
                int b0 = s + i * 2;      // dół, lewo
                int t0 = b0 + 1;         // góra, lewo
                int b1 = b0 + 2;         // dół, prawo
                int t1 = b0 + 3;         // góra, prawo
                tris.Add(b0); tris.Add(t0); tris.Add(t1);
                tris.Add(b0); tris.Add(t1); tris.Add(b1);
            }
        }

        mesh.Clear();
        mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetTriangles(tris, 0);

        // Fale wychodzą ponad siatkę, więc powiększamy bounds (inaczej culling ucinałby powierzchnię)
        float amp = material != null && material.HasProperty("_WaveAmp") ? Mathf.Abs(material.GetFloat("_WaveAmp")) : 1f;
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(half.x * 2f, half.y * 2f + amp * 4f, half.z * 2f));
    }

    private Transform GetOrCreate(string childName, PrimitiveType? primitive)
    {
        Transform t = transform.Find(childName);
        if (t != null) return t;
        if (primitive.HasValue) return CreatePrimitiveChild(transform, childName, primitive.Value);

        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        return go.transform;
    }

    private static Transform CreatePrimitiveChild(Transform parent, string childName, PrimitiveType primitive)
    {
        var go = GameObject.CreatePrimitive(primitive);
        go.name = childName;
        var col = go.GetComponent<Collider>();
        if (col != null) DestroyObj(col);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static void DestroyObj(Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}
