using UnityEngine;

/// <summary>
/// Membuat RectTransform ini mengikuti pergerakan panel target.
/// Posisi awal tetap, tapi saat panel target bergeser (misal slide),
/// objek ini ikut bergeser dengan delta yang sama.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class FollowPanel : MonoBehaviour
{
    [Tooltip("Panel yang diikuti pergerakannya (misal UI Left)")]
    [SerializeField] private RectTransform targetPanel;

    private RectTransform _rect;
    private Vector2 _initialTargetPos;
    private Vector2 _initialSelfPos;

    private void Start()
    {
        _rect = GetComponent<RectTransform>();

        if (targetPanel != null)
        {
            _initialTargetPos = targetPanel.anchoredPosition;
            _initialSelfPos = _rect.anchoredPosition;
        }
    }

    private void LateUpdate()
    {
        if (targetPanel == null || _rect == null) return;

        Vector2 delta = targetPanel.anchoredPosition - _initialTargetPos;
        _rect.anchoredPosition = _initialSelfPos + delta;
    }
}
