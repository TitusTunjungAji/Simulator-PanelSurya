using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mengatur mode instalasi panel surya.
/// Saat mode aktif: kamera pindah ke atas atap (top-down),
/// klik pada atap untuk menempatkan panel surya.
/// </summary>
public class SolarPanelInstaller : MonoBehaviour
{
    public static SolarPanelInstaller Instance { get; private set; }

    [Header("Mode Toggle")]
    public Button toggleButton;                 // Tombol "Instal Panel Surya" / "Kembali"
    public TextMeshProUGUI toggleButtonText;

    [Header("Panel Surya")]
    public GameObject solarPanelPrefab;         // Prefab panel surya (buat dari cube)
    public float panelWattOutput = 400f;        // Watt per panel
    public int maxPanels = 12;                  // Maksimal panel yang bisa dipasang

    [Header("Kamera Atap")]
    public Transform roofCameraPosition;        // Empty object di atas atap
    public float roofCameraHeight = 15f;        // Tinggi kamera di atas rumah (jika tidak pakai roofCameraPosition)
    public float cameraTransitionDuration = 1.5f; // Durasi transisi kamera (detik)

    [Header("UI References")]
    public GameObject catalogPanel;             // Panel perabotan (disembunyikan saat mode atap)
    public GameObject roomButtonContainer;      // Tombol ruangan (disembunyikan saat mode atap)
    public GameObject roofUI;                   // Panel UI khusus mode atap (info panel surya)
    public TextMeshProUGUI panelCountText;      // "Panel: 3/12"
    public TextMeshProUGUI totalWattText;       // "Daya: 1200 W"

    [Header("Visual")]
    public Material panelGhostMaterial;         // Material transparan untuk preview
    public LayerMask roofLayer;                 // Layer atap untuk raycast

    // ── State ──
    private bool isRoofMode = false;
    private bool isTransitioning = false;       // Sedang transisi kamera
    private List<GameObject> placedPanels = new();
    private GameObject ghostPanel;              // Preview panel saat hover
    private OrbitCamera orbitCamera;
    private Vector3 savedCameraPos;
    private Quaternion savedCameraRot;

    // Saved orbit camera settings
    private Transform savedOrbitTarget;
    private float savedOrbitDistance;
    private float savedOrbitPitch;
    private float savedOrbitYaw;
    private Vector3 savedOrbitOffset;

    // ── Roof Objects ──
    private List<GameObject> roofObjects = new();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        orbitCamera = Camera.main.GetComponent<OrbitCamera>();

        if (toggleButton != null)
            toggleButton.onClick.AddListener(ToggleMode);

        // Sembunyikan roof UI di awal
        if (roofUI != null)
            roofUI.SetActive(false);

        // Kumpulkan semua objek atap (layer Roof)
        CollectRoofObjects();

        // Sembunyikan atap saat di dalam rumah
        SetRoofVisible(false);

        // Buat ghost panel (preview transparan)
        CreateGhostPanel();

        UpdateUI();
    }

    /// <summary>
    /// Kumpulkan semua objek dengan layer "Roof" di scene
    /// </summary>
    void CollectRoofObjects()
    {
        roofObjects.Clear();
        int roofLayerIndex = LayerMask.NameToLayer("Roof");

        // Cari semua GameObject di scene
        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        foreach (var obj in allObjects)
        {
            // Hanya ambil objek yang layer-nya Roof dan bukan SolarPanelInstaller
            if (obj.layer == roofLayerIndex && obj != this.gameObject && obj != roofCameraPosition?.gameObject)
            {
                // Hanya root roof objects (bukan child)
                if (obj.GetComponent<Renderer>() != null)
                {
                    roofObjects.Add(obj);
                }
            }
        }

        Debug.Log($"[SolarPanel] Ditemukan {roofObjects.Count} objek atap");
    }

    /// <summary>
    /// Tampilkan atau sembunyikan semua objek atap
    /// </summary>
    void SetRoofVisible(bool visible)
    {
        foreach (var roof in roofObjects)
        {
            if (roof != null)
            {
                var renderer = roof.GetComponent<Renderer>();
                if (renderer != null)
                    renderer.enabled = visible;

                var col = roof.GetComponent<Collider>();
                if (col != null)
                    col.enabled = visible;
            }
        }

        // Sembunyikan/tampilkan panel surya yang sudah dipasang
        SetPanelsVisible(visible);
    }

    /// <summary>
    /// Tampilkan atau sembunyikan semua panel surya yang dipasang
    /// </summary>
    void SetPanelsVisible(bool visible)
    {
        foreach (var panel in placedPanels)
        {
            if (panel != null)
                panel.SetActive(visible);
        }
    }

    void Update()
    {
        if (!isRoofMode || isTransitioning) return;

        HandlePanelPlacement();
    }

    // ── Mode Toggle ───────────────────────────────────────────────────────

    public void ToggleMode()
    {
        if (isTransitioning) return; // Jangan toggle saat transisi

        if (isRoofMode)
            StartCoroutine(ExitRoofModeTransition());
        else
            StartCoroutine(EnterRoofModeTransition());
    }

    /// <summary>
    /// Transisi masuk mode atap: kamera bergerak perlahan + atap muncul
    /// </summary>
    IEnumerator EnterRoofModeTransition()
    {
        isTransitioning = true;
        isRoofMode = true;

        // Simpan posisi kamera saat ini
        savedCameraPos = Camera.main.transform.position;
        savedCameraRot = Camera.main.transform.rotation;

        // Simpan orbit camera settings
        if (orbitCamera != null)
        {
            savedOrbitTarget = orbitCamera.target;
            savedOrbitDistance = orbitCamera.distance;
            savedOrbitPitch = orbitCamera.initialPitch;
            savedOrbitYaw = orbitCamera.initialYaw;
            savedOrbitOffset = orbitCamera.targetOffset;
        }

        // Nonaktifkan orbit camera selama transisi
        if (orbitCamera != null)
            orbitCamera.enabled = false;

        // Tentukan posisi target kamera
        Vector3 targetPos;
        Quaternion targetRot;

        if (roofCameraPosition != null)
        {
            targetPos = roofCameraPosition.position;
            targetRot = roofCameraPosition.rotation;
        }
        else
        {
            Vector3 houseCenter = orbitCamera != null && orbitCamera.target != null
                ? orbitCamera.target.position
                : Vector3.zero;
            targetPos = houseCenter + Vector3.up * roofCameraHeight;
            targetRot = Quaternion.Euler(90f, 0f, 0f);
        }

        // Toggle UI
        if (catalogPanel != null) catalogPanel.SetActive(false);
        if (roomButtonContainer != null) roomButtonContainer.SetActive(false);
        if (toggleButtonText != null) toggleButtonText.text = "← Kembali ke Rumah";

        // ── Fase 1: Kamera bergerak perlahan ke atas atap ──
        float elapsed = 0f;
        while (elapsed < cameraTransitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / cameraTransitionDuration;
            // Smooth easing (ease in-out)
            t = t * t * (3f - 2f * t);

            Camera.main.transform.position = Vector3.Lerp(savedCameraPos, targetPos, t);
            Camera.main.transform.rotation = Quaternion.Slerp(savedCameraRot, targetRot, t);

            yield return null;
        }

        // Pastikan posisi final tepat
        Camera.main.transform.position = targetPos;
        Camera.main.transform.rotation = targetRot;

        // ── Fase 2: Atap muncul perlahan ──
        yield return StartCoroutine(FadeInRoof(0.8f));

        // ── Fase 3: Aktifkan orbit camera di mode atap ──
        if (orbitCamera != null && roofCameraPosition != null)
        {
            // Buat target sementara di posisi atap
            orbitCamera.target = roofCameraPosition;
            orbitCamera.targetOffset = Vector3.zero;
            orbitCamera.distance = 15f;
            orbitCamera.initialPitch = 80f;  // Dari atas
            orbitCamera.initialYaw = 0f;
            orbitCamera.minVerticalAngle = 10f;
            orbitCamera.maxVerticalAngle = 89f;
            orbitCamera.minDistance = 5f;
            orbitCamera.maxDistance = 40f;

            // Reset orbit camera state
            // Panggil Start ulang via reflection atau set field langsung
            var yawField = typeof(OrbitCamera).GetField("yaw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var pitchField = typeof(OrbitCamera).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var panField = typeof(OrbitCamera).GetField("panOffset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (yawField != null) yawField.SetValue(orbitCamera, 0f);
            if (pitchField != null) pitchField.SetValue(orbitCamera, 80f);
            if (panField != null) panField.SetValue(orbitCamera, Vector3.zero);

            orbitCamera.enabled = true;
        }

        // Tampilkan roof UI
        if (roofUI != null) roofUI.SetActive(true);

        // Tampilkan ghost panel
        if (ghostPanel != null) ghostPanel.SetActive(true);

        isTransitioning = false;
        Debug.Log("[SolarPanel] Mode Atap AKTIF");
    }

    /// <summary>
    /// Transisi keluar mode atap: atap menghilang + kamera kembali
    /// </summary>
    IEnumerator ExitRoofModeTransition()
    {
        isTransitioning = true;

        // Sembunyikan ghost
        if (ghostPanel != null) ghostPanel.SetActive(false);

        // Sembunyikan roof UI
        if (roofUI != null) roofUI.SetActive(false);

        // ── Fase 1: Atap menghilang perlahan ──
        yield return StartCoroutine(FadeOutRoof(0.8f));

        // ── Fase 2: Kamera kembali perlahan ──
        // Nonaktifkan orbit dulu untuk transisi manual
        if (orbitCamera != null)
            orbitCamera.enabled = false;

        Vector3 startPos = Camera.main.transform.position;
        Quaternion startRot = Camera.main.transform.rotation;

        float elapsed = 0f;
        while (elapsed < cameraTransitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / cameraTransitionDuration;
            t = t * t * (3f - 2f * t); // Smooth easing

            Camera.main.transform.position = Vector3.Lerp(startPos, savedCameraPos, t);
            Camera.main.transform.rotation = Quaternion.Slerp(startRot, savedCameraRot, t);

            yield return null;
        }

        Camera.main.transform.position = savedCameraPos;
        Camera.main.transform.rotation = savedCameraRot;

        // Re-enable orbit camera dengan settings asli
        if (orbitCamera != null)
        {
            orbitCamera.target = savedOrbitTarget;
            orbitCamera.distance = savedOrbitDistance;
            orbitCamera.initialPitch = savedOrbitPitch;
            orbitCamera.initialYaw = savedOrbitYaw;
            orbitCamera.targetOffset = savedOrbitOffset;

            // Restore orbit state
            var yawField = typeof(OrbitCamera).GetField("yaw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var pitchField = typeof(OrbitCamera).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var panField = typeof(OrbitCamera).GetField("panOffset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (yawField != null) yawField.SetValue(orbitCamera, savedOrbitYaw);
            if (pitchField != null) pitchField.SetValue(orbitCamera, savedOrbitPitch);
            if (panField != null) panField.SetValue(orbitCamera, Vector3.zero);

            orbitCamera.enabled = true;
        }

        // Toggle UI
        if (catalogPanel != null) catalogPanel.SetActive(true);
        if (roomButtonContainer != null) roomButtonContainer.SetActive(true);
        if (toggleButtonText != null) toggleButtonText.text = "☀ Instal Panel Surya";

        isRoofMode = false;
        isTransitioning = false;
        Debug.Log("[SolarPanel] Mode Atap NONAKTIF");
    }

    /// <summary>
    /// Fade in atap: objek muncul satu per satu dari bawah ke atas
    /// </summary>
    IEnumerator FadeInRoof(float duration)
    {
        // Aktifkan semua renderer dan collider
        SetRoofVisible(true);

        // Scale animation: mulai dari kecil, membesar
        float elapsed = 0f;
        
        // Simpan scale asli
        Dictionary<GameObject, Vector3> originalScales = new();
        foreach (var roof in roofObjects)
        {
            if (roof != null)
            {
                originalScales[roof] = roof.transform.localScale;
                roof.transform.localScale = Vector3.zero;
            }
        }

        // Animasi scale dari 0 ke original
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            t = t * t * (3f - 2f * t); // Smooth easing

            foreach (var roof in roofObjects)
            {
                if (roof != null && originalScales.ContainsKey(roof))
                {
                    roof.transform.localScale = Vector3.Lerp(Vector3.zero, originalScales[roof], t);
                }
            }

            yield return null;
        }

        // Pastikan scale final tepat
        foreach (var roof in roofObjects)
        {
            if (roof != null && originalScales.ContainsKey(roof))
            {
                roof.transform.localScale = originalScales[roof];
            }
        }
    }

    /// <summary>
    /// Fade out atap: objek mengecil lalu hilang
    /// </summary>
    IEnumerator FadeOutRoof(float duration)
    {
        float elapsed = 0f;

        // Simpan scale asli
        Dictionary<GameObject, Vector3> originalScales = new();
        foreach (var roof in roofObjects)
        {
            if (roof != null)
            {
                originalScales[roof] = roof.transform.localScale;
            }
        }

        // Animasi scale dari original ke 0
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            t = t * t * (3f - 2f * t);

            foreach (var roof in roofObjects)
            {
                if (roof != null && originalScales.ContainsKey(roof))
                {
                    roof.transform.localScale = Vector3.Lerp(originalScales[roof], Vector3.zero, t);
                }
            }

            yield return null;
        }

        // Sembunyikan sepenuhnya
        SetRoofVisible(false);

        // Kembalikan scale ke original (supaya bisa di-show lagi nanti)
        foreach (var roof in roofObjects)
        {
            if (roof != null && originalScales.ContainsKey(roof))
            {
                roof.transform.localScale = originalScales[roof];
            }
        }
    }

    // ── Panel Placement ───────────────────────────────────────────────────

    void HandlePanelPlacement()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        // Klik kanan → hapus panel yang diklik
        if (Input.GetMouseButtonDown(1))
        {
            if (Physics.Raycast(ray, out hit, 5000f))
            {
                // Cek apakah yang diklik adalah panel surya
                GameObject hitObj = hit.collider.gameObject;
                if (placedPanels.Contains(hitObj))
                {
                    placedPanels.Remove(hitObj);
                    Destroy(hitObj);
                    UpdateUI();
                    Debug.Log($"[SolarPanel] Panel dihapus. Sisa: {placedPanels.Count}");
                    return;
                }
            }
        }

        // Raycast ke layer Roof untuk pasang panel
        if (Physics.Raycast(ray, out hit, 5000f, roofLayer))
        {
            // Tampilkan ghost di posisi hit (sedikit di atas atap)
            if (ghostPanel != null)
            {
                ghostPanel.SetActive(true);
                Vector3 ghostPos = SnapToGrid(hit.point, 150f);
                ghostPos.y = hit.point.y + 3f;
                ghostPanel.transform.position = ghostPos;
                ghostPanel.transform.localScale = new Vector3(200f, 3f, 130f);
                ghostPanel.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            }

            // Klik kiri untuk pasang panel
            if (Input.GetMouseButtonDown(0) && placedPanels.Count < maxPanels)
            {
                PlacePanel(hit.point);
            }
        }
        else
        {
            if (ghostPanel != null)
                ghostPanel.SetActive(false);
        }
    }

    void PlacePanel(Vector3 position)
    {
        if (solarPanelPrefab == null)
        {
            Debug.LogWarning("[SolarPanel] Prefab panel surya belum di-assign!");
            return;
        }

        Vector3 snappedPos = SnapToGrid(position, 150f);
        snappedPos.y = position.y + 3f; // Taruh di atas atap
        GameObject panel = Instantiate(solarPanelPrefab, snappedPos, Quaternion.Euler(0f, 0f, 0f));
        panel.transform.localScale = new Vector3(200f, 3f, 130f); // Ukuran panel surya (besar)
        panel.name = $"SolarPanel_{placedPanels.Count + 1}";
        placedPanels.Add(panel);

        UpdateUI();
        Debug.Log($"[SolarPanel] Panel #{placedPanels.Count} dipasang di {snappedPos}");
    }

    void RemoveLastPanel()
    {
        if (placedPanels.Count == 0) return;

        var last = placedPanels[placedPanels.Count - 1];
        placedPanels.RemoveAt(placedPanels.Count - 1);
        Destroy(last);

        UpdateUI();
        Debug.Log("[SolarPanel] Panel terakhir dihapus");
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    Vector3 SnapToGrid(Vector3 pos, float gridSize)
    {
        float x = Mathf.Round(pos.x / gridSize) * gridSize;
        float y = pos.y;
        float z = Mathf.Round(pos.z / gridSize) * gridSize;
        return new Vector3(x, y, z);
    }

    void CreateGhostPanel()
    {
        if (solarPanelPrefab == null) return;

        ghostPanel = Instantiate(solarPanelPrefab);
        ghostPanel.name = "GhostPanel";

        // Buat transparan
        var renderers = ghostPanel.GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            if (panelGhostMaterial != null)
                r.material = panelGhostMaterial;
            else
            {
                // Fallback: buat semi-transparan
                foreach (var mat in r.materials)
                {
                    Color c = mat.color;
                    c.a = 0.4f;
                    mat.color = c;
                }
            }
        }

        // Nonaktifkan collider pada ghost
        var colliders = ghostPanel.GetComponentsInChildren<Collider>();
        foreach (var c in colliders)
            c.enabled = false;

        ghostPanel.SetActive(false);
    }

    void UpdateUI()
    {
        if (panelCountText != null)
            panelCountText.text = $"Panel: {placedPanels.Count}/{maxPanels}";

        float totalWatt = placedPanels.Count * panelWattOutput;
        if (totalWattText != null)
            totalWattText.text = $"Daya Dihasilkan: {totalWatt} W";
    }

    // ── Public API ─────────────────────────────────────────────────────────
    public float GetTotalSolarWatt()
    {
        return placedPanels.Count * panelWattOutput;
    }

    public int GetPanelCount()
    {
        return placedPanels.Count;
    }
}
