using System.Collections.Generic;
using DataStructures.ViliWonka.KDTree;
using UnityEngine;

public class BoidsManager : MonoBehaviour
{
    [Header("Spawn")]
    [SerializeField] private GameObject boidPrefab;         // prefab ryby (musi mieć komponent Boid)
    [SerializeField] private int boidCount = 100;           // liczba boidów (sąsiedzi szukani przez KD-tree)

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
    [SerializeField] private Vector3 boundsSize = new Vector3(24f, 16f, 24f); // rozmiar zbiornika wyśrodkowanego na tym obiekcie
    [SerializeField] private float margin = 4f;             // [margin] odległość od ściany, od której działa turnFactor

    [Header("Bias (0 boidów = wyłączony)")]
    [SerializeField] private int scoutGroup1Count = 10;     // [scout group 1] liczba boidów ciągniętych w prawo (+x)
    [SerializeField] private int scoutGroup2Count = 10;     // [scout group 2] liczba boidów ciągniętych w lewo (-x)
    [SerializeField] private float biasVal = 0.01f;         // [biasval] siła biasu, 1/s

    public float MinSpeed => minSpeed;
    public float MaxSpeed => maxSpeed;
    public int ScoutGroup1Count => scoutGroup1Count;
    public int ScoutGroup2Count => scoutGroup2Count;
    public Vector3 BoundsSize => boundsSize;
    public IReadOnlyList<Transform> Boids => transforms; // w kolejności spawnu (= kolejność grup biasu)

    private Boid[] boids;                                   // prędkości boidów
    private Transform[] transforms;                         // pozycje boidów (cache transformów)

    private KDTree tree;                                    // KD-tree pozycji z początku kroku (tree.Points = snapshot pozycji)
    private KDQuery query;                                  // obiekt zapytań KD-tree (wielokrotnego użytku)
    private readonly List<int> found = new List<int>();     // indeksy boidów znalezionych w promieniu
    private Vector3[] velSnapshot;                          // prędkości z początku kroku

    private float visualRangeSqr;                           // kwadrat visualRange (bez pierwiastkowania)
    private float protectedRangeSqr;                        // kwadrat protectedRange

    // 1 dla osi o rozmiarze > 0, 0 dla osi "płaskich" (boundsSize = 0) - ruch tylko w pozostałych osiach
    private Vector3 AxisMask => new Vector3(boundsSize.x > 0f ? 1f : 0f, boundsSize.y > 0f ? 1f : 0f, boundsSize.z > 0f ? 1f : 0f);

    private void Start()
    {
        visualRangeSqr = visualRange * visualRange;
        protectedRangeSqr = protectedRange * protectedRange;

        SpawnBoids();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        // Snapshot stanu i przebudowa KD-tree - wszystkie boidy liczą krok z tych samych danych
        for (int i = 0; i < boidCount; i++)
        {
            tree.Points[i] = transforms[i].position;
            velSnapshot[i] = boids[i].Velocity;
        }
        tree.Rebuild();

        for (int i = 0; i < boidCount; i++)
        {
            UpdateBoid(i, dt);
        }
    }

    private void SpawnBoids()
    {
        boids = new Boid[boidCount];
        transforms = new Transform[boidCount];
        velSnapshot = new Vector3[boidCount];
        Vector3[] points = new Vector3[boidCount];

        Vector3 half = Vector3.Scale(boundsSize * 0.5f - Vector3.one * margin, AxisMask);

        for (int i = 0; i < boidCount; i++)
        {
            Vector3 offset = new Vector3(
                Random.Range(-half.x, half.x),
                Random.Range(-half.y, half.y),
                Random.Range(-half.z, half.z));

            Vector3 vel = Vector3.Scale(Random.onUnitSphere, AxisMask).normalized * Random.Range(minSpeed, maxSpeed);

            GameObject boid = Instantiate(boidPrefab, transform.position + offset, Quaternion.LookRotation(vel), transform);
            boids[i] = boid.GetComponent<Boid>();
            boids[i].Velocity = vel;
            transforms[i] = boid.transform;
            points[i] = boid.transform.position;
        }

        tree = new KDTree(points, 16);
        query = new KDQuery();
    }

    private void UpdateBoid(int i, float dt)
    {
        Vector3[] points = tree.Points;
        Vector3 pos = points[i];
        Vector3 vel = velSnapshot[i];

        Vector3 close = Vector3.zero;   // suma (r_i - r_j) dla boidów w zasięgu ochronnym
        Vector3 posAvg = Vector3.zero;  // suma pozycji widocznych sąsiadów
        Vector3 velAvg = Vector3.zero;  // suma prędkości widocznych sąsiadów
        int neighbors = 0;

        // Tylko boidy w promieniu (KD-tree) zamiast wszystkich n
        found.Clear();
        query.Radius(tree, pos, Mathf.Max(visualRange, protectedRange), found);

        for (int k = 0; k < found.Count; k++)
        {
            int j = found[k];
            if (i == j) continue;

            Vector3 diff = pos - points[j];
            float sqrDist = diff.sqrMagnitude;

            if (sqrDist < protectedRangeSqr)
            {
                close += diff;
            }
            else if (sqrDist < visualRangeSqr)
            {
                posAvg += points[j];
                velAvg += velSnapshot[j];
                neighbors++;
            }
        }

        Vector3 accel = Vector3.zero;

        // Spójność + dopasowanie prędkości
        if (neighbors > 0)
        {
            posAvg /= neighbors;
            velAvg /= neighbors;

            accel += (posAvg - pos) * centeringFactor + (velAvg - vel) * matchingFactor;
        }

        // Separacja
        accel += close * avoidFactor;

        // Krawędzie
        accel += BoundaryTurn(pos);

        vel += accel * dt;

        // Bias: v.x = (1 - b) * v.x + b * s, gdzie b = biasVal * Δt, s = ±1
        if (i < scoutGroup1Count)
        {
            vel.x += (1f - vel.x) * biasVal * dt;
        }
        else if (i < scoutGroup1Count + scoutGroup2Count)
        {
            vel.x += (-1f - vel.x) * biasVal * dt;
        }

        // Brak ruchu w osiach płaskich (boundsSize = 0)
        vel = Vector3.Scale(vel, AxisMask);

        // Limity prędkości
        vel = LimitSpeed(vel);

        // Pozycja: x = x + v * dt, przycięta do zbiornika (clamp)
        boids[i].Velocity = vel;
        transforms[i].SetPositionAndRotation(ClampToBounds(pos + vel * dt), Quaternion.LookRotation(vel));
    }

    // Clamping: pozycja przycięta do boundsSize - boid nie może wyjść z akwarium.
    private Vector3 ClampToBounds(Vector3 p)
    {
        Vector3 min = transform.position - boundsSize * 0.5f;
        Vector3 max = transform.position + boundsSize * 0.5f;
        return new Vector3(
            Mathf.Clamp(p.x, min.x, max.x),
            Mathf.Clamp(p.y, min.y, max.y),
            Mathf.Clamp(p.z, min.z, max.z));
    }

    // Stałe skręcanie, gdy boid wejdzie w margines przy krawędzi.
    private Vector3 BoundaryTurn(Vector3 pos)
    {
        Vector3 local = pos - transform.position;
        Vector3 limit = Vector3.Scale(boundsSize * 0.5f - Vector3.one * margin, AxisMask);
        Vector3 turn = Vector3.zero;

        if (local.x < -limit.x) turn.x = turnFactor;
        else if (local.x > limit.x) turn.x = -turnFactor;

        if (local.y < -limit.y) turn.y = turnFactor;
        else if (local.y > limit.y) turn.y = -turnFactor;

        if (local.z < -limit.z) turn.z = turnFactor;
        else if (local.z > limit.z) turn.z = -turnFactor;

        return turn;
    }

    private Vector3 LimitSpeed(Vector3 vel)
    {
        float speed = vel.magnitude;

        if (speed <= 0f)
        {
            return transform.forward * minSpeed;
        }

        float clamped = Mathf.Clamp(speed, minSpeed, maxSpeed);
        return vel * (clamped / speed);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, boundsSize);

        // Wewnątrz tego sześcianu boidy nie są skręcane; na zewnątrz działa turnFactor.
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, Vector3.Scale(boundsSize - Vector3.one * (2f * margin), AxisMask));
    }
}
