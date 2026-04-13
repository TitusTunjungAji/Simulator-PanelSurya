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

    // ── Internal ──
    private float yaw;       // rotasi horizontal
    private float pitch;     // rotasi vertikal
    private Vector3 panOffset;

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

        HandleRotation();
        HandleZoom();
        HandlePan();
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

    void ApplyTransform()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 focusPoint  = target.position + targetOffset + panOffset;
        Vector3 position    = focusPoint - rotation * Vector3.forward * distance;

        transform.rotation = rotation;
        transform.position = position;
    }
}
