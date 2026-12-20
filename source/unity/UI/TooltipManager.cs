using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Central controller for the tooltip UI.
/// Put this on a GameObject inside your Canvas (e.g. "TooltipManager").
/// </summary>
public class TooltipManager : MonoBehaviour
{
    public static TooltipManager Instance { get; private set; }

    [Header("UI References")]
    public CanvasGroup canvasGroup;          // whole tooltip panel
    public RectTransform panelRect;         // rect of the panel
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI bodyText;

    [Header("Behaviour")]
    public Vector2 screenOffset = new Vector2(16f, -16f); // offset from cursor/world point

    Camera _cam;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _cam = Camera.main;
        HideTooltipImmediate();
    }

    // ---------------------------------------------------------
    // Public API
    // ---------------------------------------------------------

    /// <summary>
    /// Shows a tooltip at a given world position.
    /// </summary>
    public void ShowTooltip(string title, string body, Vector3 worldPos)
    {
        if (!canvasGroup || !panelRect) return;

        if (titleText) titleText.text = title ?? "";
        if (bodyText)  bodyText.text  = body ?? "";

        Vector3 screenPos = (_cam ? _cam.WorldToScreenPoint(worldPos) : worldPos);
        panelRect.position = screenPos + (Vector3)screenOffset;

        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
    }

    /// <summary>
    /// Basic hide.
    /// </summary>
    public void HideTooltip()
    {
        if (!canvasGroup) return;
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    /// <summary>
    /// Used at startup to ensure it's invisible.
    /// </summary>
    public void HideTooltipImmediate() => HideTooltip();

    // ---------------------------------------------------------
    // Convenience helpers for other scripts
    // ---------------------------------------------------------

    /// <summary>
    /// Show tooltip for a specific zone using its metadata.
    /// </summary>
    public void ShowZoneTooltip(RetailZoneHighlighter zone)
    {
        if (!zone) return;

        string title = !string.IsNullOrWhiteSpace(zone.description)
            ? zone.description
            : (!string.IsNullOrWhiteSpace(zone.productCode)
                ? zone.productCode
                : zone.zoneId);

        string body = BuildBodyText(zone);
        ShowTooltip(title, body, zone.transform.position);
    }

    public void HideZoneTooltip() => HideTooltip();

    // ---------------------------------------------------------
    // Internal helpers
    // ---------------------------------------------------------

    static string BuildBodyText(RetailZoneHighlighter z)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        if (!string.IsNullOrWhiteSpace(z.brand))
            sb.AppendLine($"Brand: {z.brand}");

        if (!string.IsNullOrWhiteSpace(z.genderTarget))
            sb.AppendLine($"Gender: {z.genderTarget}");

        if (!string.IsNullOrWhiteSpace(z.department))
            sb.AppendLine($"Dept: {z.department}");

        if (!string.IsNullOrWhiteSpace(z.sportsCategory))
            sb.AppendLine($"Sport: {z.sportsCategory}");

        if (!string.IsNullOrWhiteSpace(z.sizeRange))
            sb.AppendLine($"Size range: {z.sizeRange}");

        if (!string.IsNullOrWhiteSpace(z.price))
            sb.AppendLine($"Price: {z.price}");

        if (sb.Length == 0)
            sb.Append("Zone: ").Append(z.zoneId);

        return sb.ToString().TrimEnd();
    }
}