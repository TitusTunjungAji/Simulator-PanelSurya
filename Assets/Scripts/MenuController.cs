using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengontrol tombol-tombol di scene Menu dan navigasi antar tampilan.
/// Mengelola peralihan antara menu utama dan panel history.
/// </summary>
public class MenuController : MonoBehaviour
{
    [Header("Scene Target")]
    [Tooltip("Nama scene yang dibuka saat menekan Btn_Buat.")]
    [SerializeField] private string simulasiSceneName = "Simulasi";

    [Header("Menu Elements")]
    [Tooltip("Elemen-elemen yang ditampilkan saat di menu utama.")]
    [SerializeField] private GameObject[] menuElements;

    [Header("History")]
    [Tooltip("Panel history yang di-toggle saat tombol History ditekan.")]
    [SerializeField] private GameObject historyPanel;

    [Tooltip("Tombol kembali di dalam history panel.")]
    [SerializeField] private Button backFromHistoryButton;

    private void Start()
    {
        AutoWire();

        // Pastikan menu utama tampil dan history tersembunyi
        SetMenuVisible(true);
        SetHistoryVisible(false);

        if (backFromHistoryButton != null)
            backFromHistoryButton.onClick.AddListener(OnBackFromHistory);
    }

    private void AutoWire()
    {
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // Auto-find menu elements jika belum di-assign
        if (menuElements == null || menuElements.Length == 0)
        {
            Transform bg = canvas.transform.Find("RawImage");
            Transform title = canvas.transform.Find("Text (TMP)");
            Transform buttons = canvas.transform.Find("ButtonContainer");

            var list = new System.Collections.Generic.List<GameObject>();
            if (bg != null) list.Add(bg.gameObject);
            if (title != null) list.Add(title.gameObject);
            if (buttons != null) list.Add(buttons.gameObject);
            menuElements = list.ToArray();
        }

        // Auto-find history panel
        if (historyPanel == null)
        {
            Transform hp = canvas.transform.Find("HistoryPanel");
            if (hp != null) historyPanel = hp.gameObject;
        }

        // Auto-find back button di HistoryPanel
        if (backFromHistoryButton == null && historyPanel != null)
        {
            Transform backBtn = historyPanel.transform.Find("BackButton");
            if (backBtn != null) backFromHistoryButton = backBtn.GetComponent<Button>();
        }
    }

    // ── Public Button Handlers ──────────────────────────────────────────────

    /// <summary>Pindah ke scene simulasi.</summary>
    public void OnBuatClicked()
    {
        Debug.Log($"[MenuController] Memuat scene: {simulasiSceneName}");
        SceneManager.LoadScene(simulasiSceneName);
    }

    /// <summary>Tampilkan tampilan history.</summary>
    public void OnHistoryClicked()
    {
        Debug.Log("[MenuController] Menampilkan history.");
        SetMenuVisible(false);
        SetHistoryVisible(true);
    }

    /// <summary>Kembali dari history ke menu utama.</summary>
    public void OnBackFromHistory()
    {
        Debug.Log("[MenuController] Kembali ke menu utama.");
        SetHistoryVisible(false);
        SetMenuVisible(true);
    }

    /// <summary>Keluar dari aplikasi.</summary>
    public void OnKeluarClicked()
    {
        Debug.Log("[MenuController] Keluar aplikasi.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private void SetMenuVisible(bool visible)
    {
        if (menuElements == null) return;
        foreach (var el in menuElements)
        {
            if (el != null) el.SetActive(visible);
        }
    }

    private void SetHistoryVisible(bool visible)
    {
        if (historyPanel != null)
            historyPanel.SetActive(visible);
    }
}
