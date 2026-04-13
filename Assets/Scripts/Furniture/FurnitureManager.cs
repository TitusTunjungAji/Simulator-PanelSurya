using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manager singleton yang mengurus semua furnitur yang sudah di-install di rumah.
/// Attach ke GameObject kosong bernama "FurnitureManager" di scene.
/// </summary>
public class FurnitureManager : MonoBehaviour
{
    public static FurnitureManager Instance { get; private set; }

    // ── Events ─────────────────────────────────────────────────────────────
    public UnityEvent<float> OnPowerChanged;   // dipanggil setiap total watt berubah

    // ── State ──────────────────────────────────────────────────────────────
    // Key: FurnitureData, Value: GameObject instance yang sudah di-spawn
    private Dictionary<FurnitureData, GameObject> placedFurniture = new();

    public float TotalWattConsumed { get; private set; } = 0f;

    // ── Lifecycle ──────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // ── Public API ─────────────────────────────────────────────────────────

    /// <summary>Cek apakah furnitur ini sudah ada di rumah</summary>
    public bool IsPlaced(FurnitureData data) => placedFurniture.ContainsKey(data);

    /// <summary>
    /// Tambahkan furnitur ke rumah.
    /// Spawn prefab di fixedPosition dan catat ke dictionary.
    /// </summary>
    public void AddFurniture(FurnitureData data)
    {
        if (IsPlaced(data))
        {
            Debug.Log($"[FurnitureManager] {data.furnitureName} sudah ada di rumah.");
            return;
        }

        if (data.prefab3D == null)
        {
            Debug.LogWarning($"[FurnitureManager] {data.furnitureName} tidak punya prefab3D!");
            return;
        }

        // Spawn di posisi dan rotasi yang sudah ditentukan
        Quaternion rot = Quaternion.Euler(data.fixedRotation);
        GameObject instance = Instantiate(data.prefab3D, data.fixedPosition, rot);
        instance.transform.localScale = data.fixedScale;
        instance.name = $"[Placed] {data.furnitureName}";

        placedFurniture[data] = instance;

        // Hitung ulang total daya
        TotalWattConsumed += data.wattConsumption;
        OnPowerChanged?.Invoke(TotalWattConsumed);

        // Animasi kemunculan
        PlayPlaceAnimation(instance);

        Debug.Log($"[FurnitureManager] {data.furnitureName} ({data.wattConsumption}W) ditambahkan. Total: {TotalWattConsumed}W");
    }

    /// <summary>
    /// Hapus furnitur dari rumah.
    /// Destroy instance dan kurangi watt-nya.
    /// </summary>
    public void RemoveFurniture(FurnitureData data)
    {
        if (!IsPlaced(data))
        {
            Debug.Log($"[FurnitureManager] {data.furnitureName} tidak ada di rumah.");
            return;
        }

        Destroy(placedFurniture[data]);
        placedFurniture.Remove(data);

        TotalWattConsumed -= data.wattConsumption;
        if (TotalWattConsumed < 0) TotalWattConsumed = 0;

        OnPowerChanged?.Invoke(TotalWattConsumed);

        Debug.Log($"[FurnitureManager] {data.furnitureName} dihapus. Total: {TotalWattConsumed}W");
    }

    // ── Private Helpers ────────────────────────────────────────────────────

    /// Animasi scale bounce saat furnitur muncul
    void PlayPlaceAnimation(GameObject obj)
    {
        StartCoroutine(BounceScale(obj));
    }

    System.Collections.IEnumerator BounceScale(GameObject obj)
    {
        if (obj == null) yield break;

        Vector3 originalScale = obj.transform.localScale;
        obj.transform.localScale = Vector3.zero;

        float t = 0f;
        float duration = 0.35f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float progress = t / duration;

            // Kurva overshoot (elastic kecil)
            float scale = Mathf.Sin(progress * Mathf.PI * 0.5f);
            if (progress > 0.7f)
                scale = 1f + Mathf.Sin((progress - 0.7f) / 0.3f * Mathf.PI) * 0.15f;

            obj.transform.localScale = originalScale * scale;
            yield return null;
        }

        obj.transform.localScale = originalScale;
    }
}
