using UnityEngine;

/// <summary>
/// Attach to each RetailBox to enable mouse-hover tooltips.
/// Requires a Collider on the same GameObject.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TooltipTarget : MonoBehaviour
{
    [TextArea] public string titleOverride;
    [TextArea] public string bodyOverride;

    public RetailZoneHighlighter zone;  // optional; auto-filled if missing

    Camera _cam;

    void Awake()
    {
        if (!zone)
            zone = GetComponent<RetailZoneHighlighter>();

        _cam = Camera.main;
    }

    // ---------------------------------------------------------
    // Mouse events (for 3D objects with colliders)
    // ---------------------------------------------------------

    void OnMouseEnter()
    {
        if (!TooltipManager.Instance) return;

        Vector3 worldPos = transform.position;

        // If overrides are provided, use them
        if (!string.IsNullOrWhiteSpace(titleOverride) ||
            !string.IsNullOrWhiteSpace(bodyOverride))
        {
            string t = !string.IsNullOrWhiteSpace(titleOverride) ? titleOverride : "";
            string b = !string.IsNullOrWhiteSpace(bodyOverride)
                ? bodyOverride
                : (zone ? TooltipBodyFromZone(zone) : "");
            TooltipManager.Instance.ShowTooltip(t, b, worldPos);
        }
        else if (zone)
        {
            // Otherwise, use zone metadata
            TooltipManager.Instance.ShowZoneTooltip(zone);
        }
    }

    void OnMouseExit()
    {
        if (!TooltipManager.Instance) return;
        TooltipManager.Instance.HideTooltip();
    }

    void OnMouseOver()
    {
        // Keep the tooltip panel following the object in case camera moves
        if (!TooltipManager.Instance) return;
        if (!TooltipManager.Instance.panelRect) return;

        Vector3 worldPos = transform.position;
        Vector3 screenPos = (_cam ? _cam.WorldToScreenPoint(worldPos) : worldPos);
        TooltipManager.Instance.panelRect.position =
            screenPos + (Vector3)TooltipManager.Instance.screenOffset;
    }

    // ---------------------------------------------------------
    // Helper
    // ---------------------------------------------------------

    static string TooltipBodyFromZone(RetailZoneHighlighter z)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        if (!string.IsNullOrWhiteSpace(z.brand))
            sb.AppendLine(z.brand);

        if (!string.IsNullOrWhiteSpace(z.description))
            sb.AppendLine(z.description);

        if (!string.IsNullOrWhiteSpace(z.sizeRange))
            sb.AppendLine($"Size: {z.sizeRange}");

        if (!string.IsNullOrWhiteSpace(z.price))
            sb.AppendLine($"Price: {z.price}");

        return sb.ToString().TrimEnd();
    }
}