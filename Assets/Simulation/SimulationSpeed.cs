using UnityEngine;
using UnityEngine.UI;

// Suwak prędkości symulacji: 1x … 100x (liniowo). Zmienia Time.timeScale, więc przyspiesza
// wszystko, co działa w czasie gry: kroki fizyki (BoidsManager.FixedUpdate), animacje i shadery wody.
public class SimulationSpeed : MonoBehaviour
{
    [SerializeField, Range(1f, 100f)] private float speed = 1f;
    [SerializeField] private Slider slider;
    [SerializeField] private Text label;
    [SerializeField] private string labelFormat = "Prędkość symulacji: {0}x";

    private const float DefaultMaxDeltaTime = 1f / 3f;

    private void OnEnable()
    {
        if (slider != null)
        {
            slider.minValue = 1f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(speed);
            slider.onValueChanged.AddListener(SetSpeed);
        }
        Apply();
    }

    private void OnDisable()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(SetSpeed);

        // Przywrócenie normalnego czasu, żeby nie został np. 100x po wyłączeniu
        if (Application.isPlaying)
        {
            Time.timeScale = 1f;
            Time.maximumDeltaTime = DefaultMaxDeltaTime;
        }
    }

    // Zmiana w Inspectorze w trakcie gry też działa
    private void OnValidate()
    {
        if (slider != null) slider.SetValueWithoutNotify(speed);
        Apply();
    }

    public void SetSpeed(float value)
    {
        speed = Mathf.Clamp(value, 1f, 100f);
        Apply();
    }

    private void Apply()
    {
        if (label != null) label.text = string.Format(labelFormat, Mathf.RoundToInt(speed));
        if (!Application.isPlaying) return;

        Time.timeScale = speed;

        // Domyślnie Unity pozwala na max 1/3 s czasu gry na klatkę - przy 100x i 60 fps
        // obcięłoby to przyspieszenie do ~20x. Zakładamy min. 30 fps.
        Time.maximumDeltaTime = Mathf.Max(DefaultMaxDeltaTime, speed / 30f);
    }
}
