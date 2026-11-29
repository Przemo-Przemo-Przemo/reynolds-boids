using UnityEngine;

// Koloruje ryby według grupy biasu z BoidsManagera (prawo = +x, lewo = -x, reszta bez zmian).
// Start uruchamia się po BoidsManager.Start, więc ryby są już zespawnowane.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(BoidsManager))]
public class BiasColors : MonoBehaviour
{
    [SerializeField] private Color rightColor = new Color(1f, 0.45f, 0.25f); // grupa 1 (+x)
    [SerializeField] private Color leftColor = new Color(0.3f, 0.6f, 1f);    // grupa 2 (-x)
    [SerializeField] private string materialName = "Fish";                   // tylko ciało, bez oczu

    public Color RightColor => rightColor;
    public Color LeftColor => leftColor;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private BoidsManager manager;
    private MaterialPropertyBlock block;

    // Ta sama reguła co w BoidsManager.UpdateBoid: najpierw grupa 1 (+x), potem grupa 2 (-x).
    public static int SideOf(int i, BoidsManager m)
    {
        if (i < m.ScoutGroup1Count) return 1;
        if (i < m.ScoutGroup1Count + m.ScoutGroup2Count) return -1;
        return 0;
    }

    private void Start()
    {
        manager = GetComponent<BoidsManager>();
        Apply();
    }

    // Zmiana kolorów w Inspectorze w trakcie Play Mode działa od razu
    private void OnValidate()
    {
        if (Application.isPlaying && manager != null) Apply();
    }

    private void Apply()
    {
        if (manager.Boids == null) return;
        block ??= new MaterialPropertyBlock();

        for (int i = 0; i < manager.Boids.Count; i++)
        {
            int side = SideOf(i, manager);
            if (side == 0) continue; // neutralne ryby zostają z oryginalną teksturą

            var smr = manager.Boids[i].GetComponentInChildren<SkinnedMeshRenderer>();
            int index = MaterialIndex(smr);
            if (index < 0) continue;

            smr.GetPropertyBlock(block, index);
            block.SetColor(BaseColorId, side > 0 ? rightColor : leftColor);
            smr.SetPropertyBlock(block, index);
        }
    }

    private int MaterialIndex(Renderer r)
    {
        if (r == null) return -1;
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] != null && mats[i].name == materialName) return i;
        }
        return -1;
    }
}
