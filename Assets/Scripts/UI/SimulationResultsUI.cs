using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Menampilkan panel hasil simulasi saat simulasi berakhir.
/// Subscribe ke SimulationManager.OnSimulationEnded dan mengisi semua label stat.
/// Attach ke sembarang GameObject. Assign semua referensi UI via Inspector.
/// </summary>
public class SimulationResultsUI : MonoBehaviour
{
    private const int MainMenuSceneIndex = 0;
    private const float ResultsDelaySeconds = 1f;

    [Header("Panel")]
    [Tooltip("Root panel hasil simulasi — di-hide saat awal, muncul saat simulasi selesai.")]
    [SerializeField] private GameObject resultsPanel;

    [Header("Stat Values")]
    [SerializeField] private TextMeshProUGUI batteryCountValue;
    [SerializeField] private TextMeshProUGUI panelCountValue;
    [SerializeField] private TextMeshProUGUI furniturePowerValue;
    [SerializeField] private TextMeshProUGUI solarEnergyValue;
    [SerializeField] private TextMeshProUGUI energyConsumedValue;
    [SerializeField] private TextMeshProUGUI durationValue;
    [SerializeField] private TextMeshProUGUI powerStatusValue;

    [Header("Button")]
    [SerializeField] private Button exitButton;

    [Tooltip("Tombol untuk melanjutkan simulasi tanpa kembali ke menu.")]
    [SerializeField] private Button continueButton;

    [Tooltip("Tombol untuk membuka log per jam.")]
    [SerializeField] private Button viewLogButton;

    [Tooltip("Referensi HourlyHistoryUI untuk membuka panel log per jam.")]
    [SerializeField] private HourlyHistoryUI hourlyHistoryUI;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Start()
    {
        if (resultsPanel != null)
            resultsPanel.SetActive(false);

        if (SimulationManager.Instance != null)
            SimulationManager.Instance.OnSimulationEnded.AddListener(OnSimulationEnded);

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitToMenu);

        if (continueButton != null)
            continueButton.onClick.AddListener(OnContinueClicked);

        if (viewLogButton != null)
            viewLogButton.onClick.AddListener(OnViewLogClicked);
    }

    private void OnDestroy()
    {
        if (SimulationManager.Instance != null)
            SimulationManager.Instance.OnSimulationEnded.RemoveListener(OnSimulationEnded);
    }

    // ── Handlers ──────────────────────────────────────────────────────────

    private void OnSimulationEnded()
    {
        PopulateStats();
        SaveToHistory();
        StartCoroutine(ShowResultsAfterDelay());
    }

    /// <summary>Tunggu beberapa detik sebelum menampilkan panel hasil.</summary>
    private IEnumerator ShowResultsAfterDelay()
    {
        yield return new WaitForSeconds(ResultsDelaySeconds);

        if (resultsPanel != null)
            resultsPanel.SetActive(true);
    }

    // ── Stats ──────────────────────────────────────────────────────────────

    private void PopulateStats()
    {
        var bm = BatteryManager.Instance;
        var fm = FurnitureManager.Instance;
        var sm = SimulationManager.Instance;

        // Total baterai
        if (batteryCountValue != null)
            batteryCountValue.text = bm != null ? $"{bm.InstalledBatteryCount} unit" : "-";

        // Total panel surya
        if (panelCountValue != null)
            panelCountValue.text = bm != null ? $"{bm.PanelCount} panel" : "-";

        // Daya furnitur terpasang (instantaneous, bukan kumulatif)
        if (furniturePowerValue != null)
            furniturePowerValue.text = fm != null ? $"{fm.TotalWattConsumed:F0} W" : "-";

        // Total energi dihasilkan panel surya
        if (solarEnergyValue != null)
            solarEnergyValue.text = bm != null ? $"{bm.TotalSolarEnergyGenerated:F4} kWh" : "-";

        // Total energi yang keluar ke furnitur/perangkat
        if (energyConsumedValue != null)
            energyConsumedValue.text = bm != null ? $"{bm.TotalEnergyConsumed:F4} kWh" : "-";

        // Durasi simulasi in-game
        if (durationValue != null && sm != null)
        {
            float totalHours = sm.SimulationDurationHours;
            int h = Mathf.FloorToInt(totalHours);
            int m = Mathf.FloorToInt((totalHours - h) * 60f);
            durationValue.text = h > 0 ? $"{h} jam {m:00} menit" : $"{m} menit";
        }

        // Status kecukupan listrik
        if (powerStatusValue != null && bm != null)
        {
            bool sufficient = bm.WasPowerAlwaysSufficient;
            powerStatusValue.text  = sufficient ? "✓  Tercukupi" : "✗  Tidak tercukupi";
            powerStatusValue.color = sufficient
                ? new Color(0.18f, 0.8f, 0.44f)
                : new Color(0.9f, 0.25f, 0.25f);
        }
    }

    // ── History ──────────────────────────────────────────────────────────────

    /// <summary>Simpan hasil simulasi ke riwayat (PlayerPrefs), termasuk data log per jam.</summary>
    private void SaveToHistory()
    {
        var bm = BatteryManager.Instance;
        var fm = FurnitureManager.Instance;
        var sm = SimulationManager.Instance;
        var hl = SimulationHourlyLogger.Instance;

        var entry = new SimulationHistoryEntry
        {
            dateTime          = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            durationHours     = sm != null ? sm.SimulationDurationHours : 0f,
            solarPanelCount   = bm != null ? bm.PanelCount : 0,
            batteryCount      = bm != null ? bm.InstalledBatteryCount : 0,
            furnitureWatt     = fm != null ? fm.TotalWattConsumed : 0f,
            solarEnergyKwh    = bm != null ? bm.TotalSolarEnergyGenerated : 0f,
            energyConsumedKwh = bm != null ? bm.TotalEnergyConsumed : 0f,
            powerSufficient   = bm != null && bm.WasPowerAlwaysSufficient,
            startHour         = hl != null ? hl.StartHour : 0,
            initialBatteryWh  = hl != null ? hl.InitialBatteryWh : 0f,
            maxBatteryWh      = hl != null ? hl.MaxBatteryWh : 0f,
            hourlySnapshots   = hl != null ? new System.Collections.Generic.List<HourlySnapshot>(hl.Snapshots) : new(),
        };

        SimulationHistoryManager.Save(entry);
    }

    // ── Log Per Jam ───────────────────────────────────────────────────────

    /// <summary>Buka panel hourly log.</summary>
    private void OnViewLogClicked()
    {
        if (hourlyHistoryUI != null)
            hourlyHistoryUI.Show();
        else
            Debug.LogWarning("[SimulationResultsUI] hourlyHistoryUI belum di-assign!");
    }

    /// <summary>Tutup panel hasil dan lanjutkan di scene simulasi. Data sudah tersimpan.</summary>
    private void OnContinueClicked()
    {
        if (resultsPanel != null)
            resultsPanel.SetActive(false);
    }

    // ── Navigation ─────────────────────────────────────────────────────────

    /// <summary>Muat scene menu utama (scene index 0).</summary>
    public void ExitToMenu()
    {
        SceneManager.LoadScene(MainMenuSceneIndex);
    }
}
