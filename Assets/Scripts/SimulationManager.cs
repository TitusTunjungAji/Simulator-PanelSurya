using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengontrol state simulasi secara global.
/// Durasi simulasi dinyatakan dalam jam in-game; simulasi berhenti
/// ketika SunController.TimeOfDay mencapai jam akhir yang dikonfigurasi.
/// </summary>
public class SimulationManager : MonoBehaviour
{
    public static SimulationManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] Button simulationButton;
    [SerializeField] GameObject configOverlay;
    [SerializeField] ObjectiveWarningUI objectiveWarningUI;

    [Tooltip("Panel UI Right yang muncul saat simulasi dimulai.")]
    [SerializeField] private UIPanelSlider uiRightSlider;

    [Tooltip("Panel Objectives yang disembunyikan saat simulasi berjalan.")]
    [SerializeField] private GameObject objectivesPanel;

    [Tooltip("Sun Indicator yang hanya ditampilkan saat simulasi berjalan.")]
    [SerializeField] private GameObject sunIndicatorPanel;

    [Tooltip("Tombol untuk kembali ke menu utama.")]
    [SerializeField] private Button backToMenuButton;

    /// <summary>State publik yang dibaca SolarPanel, SunController, dll.</summary>
    public bool IsSimulationRunning { get; private set; } = false;

    /// <summary>Jam mulai simulasi terakhir (0–24).</summary>
    public float SimulationStartHour { get; private set; } = 0f;

    /// <summary>Durasi simulasi yang dikonfigurasi dalam jam in-game.</summary>
    public float SimulationDurationHours { get; private set; } = 0f;

    /// <summary>Dipanggil saat simulasi berhenti (baik otomatis maupun manual).</summary>
    public UnityEvent OnSimulationEnded;

    private float _simulationEndHour = 0f;
    private SunController _sunController;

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
        _sunController = FindFirstObjectByType<SunController>();

        if (configOverlay == null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform t = canvas.transform.Find("ConfigOverlay");
                if (t != null) configOverlay = t.gameObject;
            }
        }

        if (simulationButton == null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform t = canvas.transform.Find("SimulasiButton");
                if (t != null) simulationButton = t.GetComponent<Button>();
            }
        }

        if (simulationButton != null)
            simulationButton.onClick.AddListener(OnSimulationButtonPressed);

        // Auto-find ObjectiveWarningUI jika belum di-assign via Inspector
        if (objectiveWarningUI == null)
            objectiveWarningUI = FindFirstObjectByType<ObjectiveWarningUI>(FindObjectsInactive.Include);

        // Auto-find UIPanelSlider pada UI Right
        if (uiRightSlider == null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform t = canvas.transform.Find("UI Right");
                if (t != null) uiRightSlider = t.GetComponent<UIPanelSlider>();
            }
        }

        // Auto-find Objectives panel
        if (objectivesPanel == null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform t = canvas.transform.Find("Objectives");
                if (t != null) objectivesPanel = t.gameObject;
            }
        }

        // Auto-find Sun Indicator panel
        if (sunIndicatorPanel == null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform t = canvas.transform.Find("Sun INdicator");
                if (t != null) sunIndicatorPanel = t.gameObject;
            }
        }

        // Sembunyikan Sun Indicator di awal (hanya muncul saat simulasi)
        if (sunIndicatorPanel != null)
            sunIndicatorPanel.SetActive(false);

        // Auto-find tombol kembali ke menu
        if (backToMenuButton == null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform t = canvas.transform.Find("BtnKembali");
                if (t != null) backToMenuButton = t.GetComponent<Button>();
            }
        }

        if (backToMenuButton != null)
        {
            backToMenuButton.onClick.AddListener(BackToMenu);

            // Set UISprite bawaan Unity sebagai source image
            var img = backToMenuButton.GetComponent<Image>();
            if (img != null && img.sprite == null)
            {
                var defaultSprite = UnityEngine.Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
                if (defaultSprite != null)
                    img.sprite = defaultSprite;
            }
        }

        ApplyButtonState();
    }

    void Update()
    {
        if (!IsSimulationRunning) return;
        if (_sunController == null) return;

        if (_sunController.TimeOfDay >= _simulationEndHour)
            StopSimulation();
    }

    /// <summary>
    /// Dipanggil oleh onClick tombol SimulasiButton.
    /// Jika ada objective yang belum terpenuhi, tampilkan warning terlebih dahulu.
    /// Jika semua terpenuhi (atau user pilih "Lanjutkan"), buka panel konfigurasi.
    /// </summary>
    public void OnSimulationButtonPressed()
    {
        if (IsSimulationRunning) return;

        var objManager = ObjectiveManager.Instance;
        if (objManager != null && !objManager.AreAllObjectivesComplete())
        {
            if (objectiveWarningUI != null)
            {
                objectiveWarningUI.Show(objManager.GetIncompleteObjectives(), OpenConfigOverlay);
                return;
            }
        }

        OpenConfigOverlay();
    }

    private void OpenConfigOverlay()
    {
        if (configOverlay != null)
            configOverlay.SetActive(true);
        else
            Debug.LogError("[SimulationManager] configOverlay adalah NULL!");
    }

    /// <summary>
    /// Dipanggil oleh SimulationConfigPanel saat user menekan "Mulai".
    /// </summary>
    public void StartSimulation(float startHour, float durationHours)
    {
        SimulationStartHour    = startHour;
        SimulationDurationHours = durationHours;
        _simulationEndHour     = startHour + durationHours;
        IsSimulationRunning    = true;

        if (BatteryManager.Instance != null)
            BatteryManager.Instance.ResetConsumption();

        // Mulai merekam log per jam
        if (SimulationHourlyLogger.Instance != null)
            SimulationHourlyLogger.Instance.BeginLogging(startHour);

        // Tampilkan UI Right dengan animasi slide
        if (uiRightSlider != null)
            uiRightSlider.SlideIn();

        // Sembunyikan Objectives saat simulasi berjalan
        if (objectivesPanel != null)
            objectivesPanel.SetActive(false);

        // Tampilkan Sun Indicator saat simulasi berjalan
        if (sunIndicatorPanel != null)
            sunIndicatorPanel.SetActive(true);

        ApplyButtonState();
        Debug.Log($"[SimulationManager] Simulasi dimulai pukul {startHour:00.00}, selesai pukul {_simulationEndHour:00.00}");
    }

    /// <summary>Hentikan simulasi dan reset day cycle.</summary>
    public void StopSimulation()
    {
        IsSimulationRunning = false;
        ApplyButtonState();

        if (_sunController != null) _sunController.SetDayCycleActive(false);

        // Tampilkan kembali Objectives setelah simulasi selesai
        if (objectivesPanel != null)
            objectivesPanel.SetActive(true);

        // Sembunyikan Sun Indicator setelah simulasi selesai
        if (sunIndicatorPanel != null)
            sunIndicatorPanel.SetActive(false);

        OnSimulationEnded?.Invoke();
        Debug.Log("[SimulationManager] Simulasi dihentikan.");
    }

    private void ApplyButtonState()
    {
        if (simulationButton != null)
            simulationButton.gameObject.SetActive(!IsSimulationRunning);
    }

    /// <summary>Kembali ke scene menu utama (scene index 0).</summary>
    private void BackToMenu()
    {
        SceneManager.LoadScene(0);
    }
}
