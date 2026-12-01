using UnityEngine;

// Dane pojedynczego boida (zamiast Rigidbody). Pozycję i obrót ustawia BoidsManager.
public class Boid : MonoBehaviour
{
    public Vector3 Velocity;   // prędkość boida, ustawiana przez BoidsManager (jednostki/s)
}
