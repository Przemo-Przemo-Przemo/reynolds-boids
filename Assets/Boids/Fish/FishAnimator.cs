using System.Collections.Generic;
using UnityEngine;

// Animacja pływania ryby: tempo machania ogonem zależy od prędkości z Rigidbody,
// a wychylenia kości z klipu są wzmacniane w LateUpdate (klip sam w sobie jest bardzo subtelny).
[RequireComponent(typeof(Rigidbody))]
public class FishAnimator : MonoBehaviour
{
    [Header("Tempo")]
    [SerializeField] private float fallbackReferenceSpeed = 3f; // używane tylko, gdy ryba nie ma BoidsManagera w rodzicach
    [SerializeField] private float animSpeedScale = 1f;         // mnożnik tempa machania ogonem
    [SerializeField] private string swimState = "Swim";

    [Header("Siła wychyleń (mnożnik kąta z klipu)")]
    [SerializeField] private float bodyAmplitude = 4f;   // kręgosłup + ogon (Bone.001 … Bone.008)
    [SerializeField] private float finAmplitude = 1.5f;  // płetwy piersiowe (Bone.001_L/R.001)

    [Header("Losowość na rybę (±)")]
    [SerializeField, Range(0f, 1f)] private float amplitudeVariation = 0.25f;
    [SerializeField, Range(0f, 1f)] private float speedVariation = 0.15f;

    private struct AnimatedBone
    {
        public Transform bone;
        public Quaternion rest;
        public bool isFin;
    }

    private Rigidbody rb;
    private Animator animator;
    private BoidsManager manager;
    private readonly List<AnimatedBone> bones = new List<AnimatedBone>();

    private float amplitudeMul; // losowe dla każdej ryby
    private float speedMul;     // losowe dla każdej ryby

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();

        amplitudeMul = Random.Range(1f - amplitudeVariation, 1f + amplitudeVariation);
        speedMul = Random.Range(1f - speedVariation, 1f + speedVariation);

        if (animator == null) return;

        // Bez tego ryba poza kamerą nie nadpisuje kości, a LateUpdate wzmacniałby wynik w nieskończoność.
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Poza prefabu = klatka 0 klipu = poza spoczynkowa
        foreach (Transform t in animator.GetComponentsInChildren<Transform>())
        {
            string n = t.name;
            if (!n.StartsWith("Bone.") || n.EndsWith("_end")) continue;

            bones.Add(new AnimatedBone
            {
                bone = t,
                rest = t.localRotation,
                isFin = n.Contains("_L.") || n.Contains("_R.")
            });
        }
    }

    private void Start()
    {
        manager = GetComponentInParent<BoidsManager>();

        // Losowa faza animacji, żeby ryby nie machały ogonami synchronicznie
        if (animator != null)
        {
            animator.Play(swimState, 0, Random.value);
        }
    }

    private void Update()
    {
        if (animator == null) return;

        // Prędkość "normalna" = średnia z min/max managera (czytana na bieżąco, więc zmiany w Inspectorze działają od razu)
        float referenceSpeed = manager != null
            ? (manager.MinSpeed + manager.MaxSpeed) * 0.5f
            : fallbackReferenceSpeed;

        animator.speed = animSpeedScale * speedMul * rb.linearVelocity.magnitude / referenceSpeed;
    }

    private void LateUpdate()
    {
        // Animator już ustawił pozę klipu; skalujemy kąt odchylenia każdej kości od pozy spoczynkowej.
        float body = bodyAmplitude * amplitudeMul;
        float fin = finAmplitude * amplitudeMul;

        for (int i = 0; i < bones.Count; i++)
        {
            AnimatedBone b = bones[i];
            Quaternion delta = Quaternion.Inverse(b.rest) * b.bone.localRotation;
            b.bone.localRotation = b.rest * Quaternion.SlerpUnclamped(Quaternion.identity, delta, b.isFin ? fin : body);
        }
    }
}
