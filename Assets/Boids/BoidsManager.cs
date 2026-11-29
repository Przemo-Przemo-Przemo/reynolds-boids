using UnityEngine;

public class BoidsManager : MonoBehaviour
{
    [Header("Spawn")]
    [SerializeField] private GameObject boidPrefab;
    [SerializeField] private int boidCount = 100;

    [Header("Zasięgi (r_v, r_p)")]
    [SerializeField] private float visualRange = 3f;
    [SerializeField] private float protectedRange = 0.6f;

    [Header("Współczynniki (k_avoid, k_match, k_center, k_turn)")]
    [SerializeField] private float avoidFactor = 4f;        // 1/s^2
    [SerializeField] private float matchingFactor = 0.45f;  // 1/s
    [SerializeField] private float centeringFactor = 0.04f; // 1/s^2
    [SerializeField] private float turnFactor = 6f;         // jednostki/s^2

    [Header("Prędkość (jednostki/s)")]
    [SerializeField] private float minSpeed = 2f;
    [SerializeField] private float maxSpeed = 4f;

    [Header("Granice")]
    [SerializeField] private Vector3 boundsSize = new Vector3(24f, 16f, 24f);
    [SerializeField] private float margin = 4f;

    [Header("Bias (0 boidów = wyłączony)")]
    [SerializeField] private int scoutGroup1Count = 10; // w prawo (+x)
    [SerializeField] private int scoutGroup2Count = 10; // w lewo (-x)
    [SerializeField] private float biasVal = 0.01f;     // 1/s

    private Transform[] boids;
    private Vector3[] velocities;

    private float visualRangeSqr;
    private float protectedRangeSqr;

    private void Start()
    {
        visualRangeSqr = visualRange * visualRange;
        protectedRangeSqr = protectedRange * protectedRange;

        SpawnBoids();
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.1f); // fix w razie zaciecia

        for (int i = 0; i < boidCount; i++)
        {
            UpdateBoid(i, dt);
        }
    }

    private void SpawnBoids()
    {
        boids = new Transform[boidCount];
        velocities = new Vector3[boidCount];

        Vector3 half = boundsSize * 0.5f - Vector3.one * margin;

        for (int i = 0; i < boidCount; i++)
        {
            Vector3 offset = new Vector3(
                Random.Range(-half.x, half.x),
                Random.Range(-half.y, half.y),
                Random.Range(-half.z, half.z));

            boids[i] = Instantiate(boidPrefab, transform.position + offset, Quaternion.identity, transform).transform;
            velocities[i] = Random.onUnitSphere * Random.Range(minSpeed, maxSpeed);
        }
    }

    private void UpdateBoid(int i, float dt)
    {
        Vector3 pos = boids[i].position;
        Vector3 vel = velocities[i];

        Vector3 close = Vector3.zero;   // suma (r_i - r_j) dla boidów w zasięgu ochronnym
        Vector3 posAvg = Vector3.zero;  // suma pozycji widocznych sąsiadów
        Vector3 velAvg = Vector3.zero;  // suma prędkości widocznych sąsiadów
        int neighbors = 0;

        for (int j = 0; j < boidCount; j++)
        {
            if (i == j) continue;

            Vector3 diff = pos - boids[j].position;
            float sqrDist = diff.sqrMagnitude;

            if (sqrDist < protectedRangeSqr)
            {
                close += diff;
            }
            else if (sqrDist < visualRangeSqr)
            {
                posAvg += boids[j].position;
                velAvg += velocities[j];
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

        // Limity prędkości
        vel = LimitSpeed(vel);

        // Pozycja
        velocities[i] = vel;
        boids[i].position = pos + vel * dt;
        boids[i].forward = vel;
    }

    // Stałe skręcanie, gdy boid wejdzie w margines przy krawędzi.
    private Vector3 BoundaryTurn(Vector3 pos)
    {
        Vector3 local = pos - transform.position;
        Vector3 limit = boundsSize * 0.5f - Vector3.one * margin;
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
        Gizmos.DrawWireCube(transform.position, boundsSize - Vector3.one * (2f * margin));
    }
}