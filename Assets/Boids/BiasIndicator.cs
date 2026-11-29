using UnityEngine;

// Strzałki pokazujące kierunki biasu: prawo (+x) i lewo (-x), poza akwarium, w kolorach grup z BiasColors.
// Działa też w trybie edycji, więc zmiana rozmiaru akwarium / kolorów od razu przesuwa i przemalowuje strzałki.
[ExecuteAlways]
public class BiasIndicator : MonoBehaviour
{
    [SerializeField] private float arrowGap = 1.5f; // odstęp strzałki od ściany akwarium

    [Header("Prawo (+x)")]
    [SerializeField] private Transform rightArrow;
    [SerializeField] private Renderer[] rightRenderers;
    [SerializeField] private TextMesh rightLabel;
    [SerializeField] private string rightText = "PRAWO +X";

    [Header("Lewo (-x)")]
    [SerializeField] private Transform leftArrow;
    [SerializeField] private Renderer[] leftRenderers;
    [SerializeField] private TextMesh leftLabel;
    [SerializeField] private string leftText = "LEWO -X";

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private BoidsManager manager;
    private BiasColors colors;
    private MaterialPropertyBlock block;

    private void OnEnable()
    {
        manager = GetComponentInParent<BoidsManager>();
        colors = GetComponentInParent<BiasColors>();
        Refresh();
    }

    // W trybie edycji Update działa tylko po zmianie w scenie, więc odświeżamy też po edycji w Inspectorze
    private void OnValidate() => Refresh();

    private void Update() => Refresh();

    private void Refresh()
    {
        if (manager == null) manager = GetComponentInParent<BoidsManager>();
        if (colors == null) colors = GetComponentInParent<BiasColors>();
        if (manager == null) return;

        float x = manager.BoundsSize.x * 0.5f + arrowGap;

        // Pozycje w osiach świata (bias działa na świat-x), środek = BoidsManager
        Place(rightArrow, manager.transform.position + Vector3.right * x, Vector3.right);
        Place(leftArrow, manager.transform.position + Vector3.left * x, Vector3.left);

        if (colors != null)
        {
            Paint(rightRenderers, rightLabel, colors.RightColor);
            Paint(leftRenderers, leftLabel, colors.LeftColor);
        }

        if (rightLabel != null) rightLabel.text = rightText;
        if (leftLabel != null) leftLabel.text = leftText;

        // Napisy zawsze zwrócone do głównej kamery (inaczej lewy napis byłby lustrzany przez obrót strzałki)
        Billboard(rightLabel);
        Billboard(leftLabel);
    }

    private static void Place(Transform arrow, Vector3 position, Vector3 direction)
    {
        if (arrow == null) return;
        arrow.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
    }

    private void Paint(Renderer[] renderers, TextMesh label, Color color)
    {
        block ??= new MaterialPropertyBlock();
        if (renderers != null)
        {
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                r.SetPropertyBlock(block);
            }
        }
        if (label != null) label.color = color;
    }

    private static void Billboard(TextMesh label)
    {
        if (label == null) return;
        Camera cam = Camera.main;
        label.transform.rotation = cam != null
            ? Quaternion.LookRotation(label.transform.position - cam.transform.position, Vector3.up)
            : Quaternion.identity;
    }
}
