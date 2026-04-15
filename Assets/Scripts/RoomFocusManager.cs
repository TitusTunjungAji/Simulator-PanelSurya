using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mengatur tombol navigasi ruangan dan free mode.
/// Buat tombol-tombol di bawah katalog untuk fokus ke ruangan tertentu.
/// Buat tombol Free Mode di atas untuk toggle WASD.
/// </summary>
public class RoomFocusManager : MonoBehaviour
{
    [System.Serializable]
    public class RoomData
    {
        public string roomName;          // Nama ruangan (e.g., "Kamar Mandi")
        public Transform focusPoint;     // Empty object di tengah ruangan
    }

    [Header("Rooms")]
    public List<RoomData> rooms = new();

    [Header("UI References")]
    public Transform roomButtonContainer;   // Parent untuk tombol-tombol ruangan
    public GameObject roomButtonPrefab;     // Prefab tombol ruangan
    public Button freeModeButton;           // Tombol Free Mode
    public TextMeshProUGUI freeModeText;    // Text tombol Free Mode
    public Button resetViewButton;          // Tombol Reset View (opsional)

    [Header("Settings")]
    public float transitionDuration = 1.2f;

    private OrbitCamera orbitCamera;
    private bool isFreeMode = false;
    private int currentRoomIndex = -1; // -1 = overview

    void Start()
    {
        orbitCamera = Camera.main.GetComponent<OrbitCamera>();

        // Setup Free Mode button
        if (freeModeButton != null)
            freeModeButton.onClick.AddListener(ToggleFreeMode);

        // Setup Reset View button
        if (resetViewButton != null)
            resetViewButton.onClick.AddListener(ResetView);

        // Generate tombol ruangan
        GenerateRoomButtons();

        UpdateFreeModeUI();
    }

    void GenerateRoomButtons()
    {
        if (roomButtonContainer == null || roomButtonPrefab == null) return;

        for (int i = 0; i < rooms.Count; i++)
        {
            int index = i; // Capture for closure
            GameObject btnObj = Instantiate(roomButtonPrefab, roomButtonContainer);
            
            // Set text
            var text = btnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
                text.text = rooms[i].roomName;

            // Set click listener
            var button = btnObj.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(() => FocusRoom(index));
            }
        }
    }

    public void FocusRoom(int index)
    {
        if (index < 0 || index >= rooms.Count) return;
        if (orbitCamera == null) return;
        if (rooms[index].focusPoint == null) return;

        currentRoomIndex = index;
        orbitCamera.FocusOnPosition(rooms[index].focusPoint.position, transitionDuration);

        Debug.Log($"[Room] Fokus ke: {rooms[index].roomName}");
    }

    public void ResetView()
    {
        if (orbitCamera == null) return;

        currentRoomIndex = -1;
        orbitCamera.ResetToOrigin(transitionDuration);

        Debug.Log("[Room] Reset ke tampilan overview");
    }

    public void ToggleFreeMode()
    {
        isFreeMode = !isFreeMode;

        if (orbitCamera != null)
            orbitCamera.freeMode = isFreeMode;

        UpdateFreeModeUI();
        Debug.Log($"[Room] Free Mode: {(isFreeMode ? "AKTIF" : "NONAKTIF")}");
    }

    void UpdateFreeModeUI()
    {
        if (freeModeText != null)
        {
            freeModeText.text = isFreeMode ? "🔓 Free Mode: ON" : "🔒 Free Mode: OFF";
        }

        // Ubah warna tombol
        if (freeModeButton != null)
        {
            var colors = freeModeButton.colors;
            colors.normalColor = isFreeMode ? new Color(0.2f, 0.7f, 0.3f, 1f) : new Color(0.3f, 0.3f, 0.3f, 1f);
            freeModeButton.colors = colors;
        }
    }
}
