using UnityEngine;
using UnityEngine.InputSystem;

// Kamera w trybie gry: orbita wokół punktu (domyślnie środek akwarium / BoidsManager).
//   PPM (prawy przycisk) + ruch myszy  - obrót wokół punktu
//   ŚPM (kółko wciśnięte) + ruch myszy - przesuwanie punktu (pan)
//   Kółko myszy                        - przybliżanie / oddalanie
//   WASD                               - przesuwanie punktu w poziomie, Q/E - w dół / w górę
//   Shift                              - szybciej
//   F                                  - powrót do pozycji startowej
// Używa czasu niezależnego od Time.timeScale, więc suwak prędkości symulacji nie wpływa na kamerę.
public class OrbitCamera : MonoBehaviour
{
    [Header("Punkt obrotu")]
    [SerializeField] private Transform target;        // puste = BoidsManager w scenie
    [SerializeField] private Vector3 targetOffset;    // przesunięcie punktu względem targetu

    [Header("Czułość")]
    [SerializeField] private float rotateSpeed = 0.25f;  // stopnie na piksel
    [SerializeField] private float panSpeed = 0.002f;    // * odległość, na piksel
    [SerializeField] private float zoomSpeed = 0.1f;     // ułamek odległości na "ząbek" kółka
    [SerializeField] private float moveSpeed = 15f;      // jednostki/s dla WASD/QE
    [SerializeField] private float fastMultiplier = 3f;  // z Shiftem

    [Header("Limity")]
    [SerializeField] private float minDistance = 3f;
    [SerializeField] private float maxDistance = 150f;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;

    [Header("Płynność")]
    [SerializeField] private float smoothing = 12f;      // 0 = bez wygładzania

    private Vector3 pivot;
    private float yaw, pitch, distance;
    private Vector3 smoothPivot;
    private float smoothYaw, smoothPitch, smoothDistance;

    private Vector3 startPivot;
    private float startYaw, startPitch, startDistance;

    private void Start()
    {
        if (target == null)
        {
            var manager = FindAnyObjectByType<BoidsManager>();
            if (manager != null) target = manager.transform;
        }

        // Start z obecnej pozycji kamery, żeby ujęcie z edytora się nie zmieniło
        pivot = (target != null ? target.position : Vector3.zero) + targetOffset;
        Vector3 offset = transform.position - pivot;
        distance = Mathf.Clamp(offset.magnitude, minDistance, maxDistance);
        Vector3 dir = offset.normalized;
        pitch = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
        yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;

        startPivot = pivot; startYaw = yaw; startPitch = pitch; startDistance = distance;
        SnapSmoothing();
        ApplyTransform();
    }

    private void LateUpdate()
    {
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        float dt = Time.unscaledDeltaTime;

        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue();

            if (mouse.rightButton.isPressed)
            {
                yaw += delta.x * rotateSpeed;
                pitch -= delta.y * rotateSpeed;
            }

            if (mouse.middleButton.isPressed)
            {
                Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
                pivot -= (rot * Vector3.right * delta.x + rot * Vector3.up * delta.y) * panSpeed * distance;
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                distance *= 1f - Mathf.Sign(scroll) * zoomSpeed;
            }
        }

        if (keyboard != null)
        {
            Vector3 move = Vector3.zero;
            if (keyboard.wKey.isPressed) move.z += 1f;
            if (keyboard.sKey.isPressed) move.z -= 1f;
            if (keyboard.dKey.isPressed) move.x += 1f;
            if (keyboard.aKey.isPressed) move.x -= 1f;
            if (keyboard.eKey.isPressed) move.y += 1f;
            if (keyboard.qKey.isPressed) move.y -= 1f;

            if (move != Vector3.zero)
            {
                float speed = moveSpeed * (keyboard.shiftKey.isPressed ? fastMultiplier : 1f);
                // W/S/A/D w płaszczyźnie poziomej względem kierunku patrzenia, Q/E pionowo
                Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
                Vector3 worldMove = flat * new Vector3(move.x, 0f, move.z) + Vector3.up * move.y;
                pivot += worldMove.normalized * speed * dt;
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                pivot = startPivot; yaw = startYaw; pitch = startPitch; distance = startDistance;
            }
        }

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        float t = smoothing > 0f ? 1f - Mathf.Exp(-smoothing * dt) : 1f;
        smoothPivot = Vector3.Lerp(smoothPivot, pivot, t);
        smoothYaw = Mathf.LerpAngle(smoothYaw, yaw, t);
        smoothPitch = Mathf.Lerp(smoothPitch, pitch, t);
        smoothDistance = Mathf.Lerp(smoothDistance, distance, t);

        ApplyTransform();
    }

    private void SnapSmoothing()
    {
        smoothPivot = pivot; smoothYaw = yaw; smoothPitch = pitch; smoothDistance = distance;
    }

    private void ApplyTransform()
    {
        Quaternion rot = Quaternion.Euler(smoothPitch, smoothYaw, 0f);
        transform.SetPositionAndRotation(smoothPivot - rot * Vector3.forward * smoothDistance, rot);
    }
}
