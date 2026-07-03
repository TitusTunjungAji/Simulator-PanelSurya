using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PDFViewerManager : MonoBehaviour
{
    public static PDFViewerManager Instance;

    [Header("Referensi UI")]
    public GameObject pdfPanel;
    public Image pageDisplay;
    public Button nextButton;
    public Button prevButton;
    public Button closeButton;
    public TextMeshProUGUI pageText;

    // --- FITUR BARU: Sistem Dokumen ---
    [System.Serializable]
    public class PDFDocument
    {
        public string documentID;       // Contoh: "Materi" atau "Petunjuk"
        public List<Sprite> pages;      // Gambar halaman khusus untuk dokumen ini
    }

    [Header("Daftar Buku PDF")]
    public List<PDFDocument> documents = new List<PDFDocument>();

    private List<Sprite> currentActivePages; // Menyimpan daftar halaman yang sedang dibaca
    private int currentPageIndex = 0;

    private void Awake()
    {
        // 1. Bersihkan "hantu" dari scene lama jika ada
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // 2. Daftarkan diri sebagai manager yang aktif di scene ini
        Instance = this;
    }

    // --- TAMBAHKAN BLOK INI ---
    private void OnDestroy()
    {
        // 3. Saat pindah scene (objek ini dihancurkan), kosongkan memori static-nya
        // supaya tidak error saat kembali lagi ke menu utama.
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        if (nextButton != null) nextButton.onClick.AddListener(NextPage);
        if (prevButton != null) prevButton.onClick.AddListener(PrevPage);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePDF);

        if (pdfPanel != null) pdfPanel.SetActive(false);
    }

    /// <summary>
    /// Buka PDF berdasarkan ID. Contoh pemanggilan: OpenPDF("Materi")
    /// </summary>
    public void OpenPDF(string docID)
    {
        // Cari dokumen yang ID-nya cocok
        PDFDocument doc = documents.Find(d => d.documentID == docID);

        if (doc != null && doc.pages.Count > 0)
        {
            currentActivePages = doc.pages; // Pindahkan daftar halamannya
            currentPageIndex = 0;           // Mulai dari halaman 1

            pdfPanel.SetActive(true);
            UpdatePageDisplay();
        }
        else
        {
            Debug.LogWarning($"[PDFViewer] Dokumen '{docID}' tidak ditemukan atau halamannya kosong!");
        }
    }

    public void ClosePDF()
    {
        pdfPanel.SetActive(false);
    }

    public void NextPage()
    {
        if (currentActivePages != null && currentPageIndex < currentActivePages.Count - 1)
        {
            currentPageIndex++;
            UpdatePageDisplay();
        }
    }

    public void PrevPage()
    {
        if (currentActivePages != null && currentPageIndex > 0)
        {
            currentPageIndex--;
            UpdatePageDisplay();
        }
    }

    private void UpdatePageDisplay()
    {
        if (currentActivePages == null) return;

        if (pageDisplay != null)
        {
            pageDisplay.sprite = currentActivePages[currentPageIndex];
        }

        if (pageText != null)
        {
            pageText.text = $"{currentPageIndex + 1} / {currentActivePages.Count}";
        }

        if (prevButton != null)
        {
            prevButton.interactable = (currentPageIndex > 0);
        }

        if (nextButton != null)
        {
            nextButton.interactable = (currentPageIndex < currentActivePages.Count - 1);
        }
    }
}