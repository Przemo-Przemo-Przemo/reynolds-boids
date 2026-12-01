using UnityEngine;

#pragma warning disable 0414 // pola czyta edytor przez SerializedObject (BoidsPresetUtility), nie kod

// Zestaw współczynników BoidsManagera. Nazwy pól MUSZĄ być takie same jak w BoidsManager -
// kopiowanie (BoidsPresetUtility) dopasowuje pola po nazwie.
[CreateAssetMenu(menuName = "Boids/Preset", fileName = "BoidsPreset")]
public class BoidsPreset : ScriptableObject
{
    [TextArea] public string description;                   // notatka, np. "ciasne stado"

    [Header("Spawn")]
    [SerializeField] private int boidCount = 100;           // liczba boidów (koszt rośnie kwadratowo)

    [Header("Zasięgi (r_v, r_p)")]
    [SerializeField] private float visualRange = 3f;        // [visual_range] zasięg widzenia sąsiadów (alignment + cohesion)
    [SerializeField] private float protectedRange = 0.6f;   // [protected_range] przestrzeń osobista - bliżej działa separacja

    [Header("Współczynniki (k_avoid, k_match, k_center, k_turn)")]
    [SerializeField] private float avoidFactor = 4f;        // [avoidfactor] siła separacji, 1/s^2
    [SerializeField] private float matchingFactor = 0.45f;  // [matchingfactor] siła dopasowania prędkości (alignment), 1/s
    [SerializeField] private float centeringFactor = 0.04f; // [centeringfactor] siła dążenia do środka stada (cohesion), 1/s^2
    [SerializeField] private float turnFactor = 6f;         // [turnfactor] przyspieszenie zawracające przy ścianie, jednostki/s^2

    [Header("Prędkość (jednostki/s)")]
    [SerializeField] private float minSpeed = 2f;           // [minspeed] minimalna prędkość boida
    [SerializeField] private float maxSpeed = 4f;           // [maxspeed] maksymalna prędkość boida

    [Header("Granice")]
    [SerializeField] private Vector3 boundsSize = new Vector3(24f, 16f, 24f); // rozmiar zbiornika wyśrodkowanego na BoidsManagerze
    [SerializeField] private float margin = 4f;             // [margin] odległość od ściany, od której działa turnFactor

    [Header("Bias (0 boidów = wyłączony)")]
    [SerializeField] private int scoutGroup1Count = 10;     // [scout group 1] liczba boidów ciągniętych w prawo (+x)
    [SerializeField] private int scoutGroup2Count = 10;     // [scout group 2] liczba boidów ciągniętych w lewo (-x)
    [SerializeField] private float biasVal = 0.01f;         // [biasval] siła biasu, 1/s
}
