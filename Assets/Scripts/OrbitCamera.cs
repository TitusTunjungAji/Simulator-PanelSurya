using UnityEngine;

/// <summary>
/// Kamera orbit 360° — klik kanan + drag untuk putar, scroll untuk zoom.
/// Attach ke Main Camera.  Set 'target' ke titik tengah rumah.
/// </summary>
public class OrbitCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;                 // Titik pusat orbit (buat Empty di tengah rumah)
    public Vector3 targetOffset = Vector3.up; // Offset supaya kamera ngarah sedikit ke atas

    [Header("Orbit Settings")]
    public float initialYaw    = 180f;        // Sudut awal horizontal (180 = menghadap rumah)
    public float initialPitch  = 35f;         // Sudut awal vertikal (35 = dari atas serong)
    public float rotationSpeed = 5f;
    public float distance      = 12f;        // Jarak awal kamera ke target
    public float minDistance    = 3f;
    public float maxDistance    = 30f;
    public float zoomSpeed     = 3f;

    [Header("Vertical Limits (derajat)")]
    public float minVerticalAngle = 10f;      // Batas bawah (jangan sampai di bawah lantai)
    public float maxVerticalAngle = 80f;      // Batas atas

    [Header("Pan (Geser)")]
    public float panSpeed = 0.3f;
    public float wasdSpeed = 500f;              // Kecepatan gerak WASD

    // ── Free Mode ──
    [HideInInspector]
    public bool freeMode = false;             // WASD hanya aktif saat free mode

    // ── Internal ──
    private float yaw;       // rotasi horizontal
    private float pitch;     // rotasi vertikal
    private Vector3 panOffset;

    // ── Smooth Transition ──
    private bool isTransitioning = false;
    private Vector3 transitionTargetPos;
    private float transitionDuration;
    private float transitionElapsed;
    private Vector3 transitionStartOffset;

    void Start()
    {
        // Pakai sudut awal yang sudah diset di Inspector
        yaw   = initialYaw;
        pitch = initialPitch;
        panOffset = Vector3.zero;

        // Kalau belum ada target, buat otomatis di (0,0,0)
        if (target == null)
        {
            GameObject pivot = new GameObject("CameraTarget");
            pivot.transform.position = Vector3.zero;
            target = pivot.transform;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Handle smooth transition ke ruangan
        if (isTransitioning)
        {
            HandleTransition();
            return;
        }

        HandleRotation();
        HandleZoom();
        HandlePan();

        // WASD hanya aktif saat free mode
        if (freeMode)
            HandleWASD();

        ApplyTransform();
    }

    void HandleRotation()
    {
        // Klik kanan + drag untuk orbit
        if (Input.GetMouseButton(1))
        {
            yaw   += Input.GetAxis("Mouse X") * rotationSpeed;
            pitch -= Input.GetAxis("Mouse Y") * rotationSpeed;
            pitch  = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);
        }
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            distance -= scroll * zoomSpeed;
            distance  = Mathf.Clamp(distance, minDistance, maxDistance);
        }
    }

    void HandlePan()
    {
        // Klik tengah (scroll click) + drag untuk geser
        if (Input.GetMouseButton(2))
        {
            float h = -Input.GetAxis("Mouse X") * panSpeed;
            float v = -Input.GetAxis("Mouse Y") * panSpeed;
            panOffset += transform.right * h + transform.up * v;
        }
    }

    void HandleWASD()
    {
        // Gerak kamera pakai WASD
        float h = 0f, v = 0f;

        if (Input.GetKey(KeyCode.W)) v =  1f;
        if (Input.GetKey(KeyCode.S)) v = -1f;
        if (Input.GetKey(KeyCode.A)) h = -1f;
        if (Input.GetKey(KeyCode.D)) h =  1f;

        if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
        {
            // Gerak berdasarkan arah kamera (horizontal plane)
            Vector3 forward = transform.forward;
            forward.y = 0;
            forward.Normalize();

            Vector3 right = transform.right;
            right.y = 0;
            right.Normalize();

            float speed = wasdSpeed * Time.deltaTime;

            // Shift untuk gerak lebih cepat
            if (Input.GetKey(KeyCode.LeftShift))
                speed *= 2.5f;

            panOffset += (right * h + forward * v) * speed;
        }
    }

    void ApplyTransform()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 focusPoint  = target.position + targetOffset + panOffset;
        Vector3 position    = focusPoint - rotation * Vector3.forward * distance;

        transform.rotation = rotation;
        transform.position = position;
    }

    // ── Public: Smooth transition ke posisi baru ──

    /// <summary>
    /// Pindahkan kamera fokus ke posisi tertentu dengan smooth
    /// </summary>
    public void FocusOnPosition(Vector3 worldPosition, float duration = 1.2f)
    {
        // Hitung offset yang dibutuhkan
        transitionStartOffset = panOffset;
        transitionTargetPos = worldPosition - target.position - targetOffset;
        transitionDuration = duration;
        transitionElapsed = 0f;
        isTransitioning = true;
    }

    /// <summary>
    /// Reset kamera ke posisi awal (tengah rumah)
    /// </summary>
    public void ResetToOrigin(float duration = 1.2f)
    {
        FocusOnPosition(target.position + targetOffset, duration);
    }

    void HandleTransition()
    {
        transitionElapsed += Time.deltaTime;
        float t = transitionElapsed / transitionDuration;

        // Smooth easing
        t = Mathf.Clamp01(t);
        t = t * t * (3f - 2f * t);

        panOffset = Vector3.Lerp(transitionStartOffset, transitionTargetPos, t);

        ApplyTransform();

        if (transitionElapsed >= transitionDuration)
        {
            panOffset = transitionTargetPos;
            isTransitioning = false;
        }
    }
}
