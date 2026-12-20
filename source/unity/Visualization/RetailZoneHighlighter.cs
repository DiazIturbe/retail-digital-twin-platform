using System.Linq;
using UnityEngine;
using JD.Retail;

[DisallowMultipleComponent]
public class RetailZoneHighlighter : MonoBehaviour
{
    // ───────────────── Identity ─────────────────
    [Header("Identity")]
    public string zoneId;

    // ───────────────── Product Data ────────────
    [Header("Product Data")]
    public string productCode;
    public string jestaStyle;
    public string description;
    public string brand;
    public string genderTarget;
    public string department;
    public string sportsCategory;
    public string sizeRange;
    public string price;

    

    // ───────────────── Inventory ───────────────
    [Header("Inventory")]
    [Tooltip("CSV column: sizes_in_stock")] public string sizes_in_stock;
    [Tooltip("CSV column: qty_oh")] public int qty_oh;
// ───────────────── Flags ────────────────────
    [Header("Flags")]
    public bool isBestSeller;
    public bool isPromoted;
    public bool isGlobalAccess;

    // ───────────────── Renderers ────────────────
    [Header("Renderers")]
    [Tooltip("Backplate / zone mesh to tint (NOT the display image plane).")]
    public MeshRenderer tintRenderer;

    [Tooltip("Front plane where the product image is shown.")]
    public MeshRenderer displayRenderer;

    [Min(0)]
    public int displayMaterialIndex = 0;

    // ───────────────── Image Keys ───────────────
    [Header("Image Keys")]
    public string imageFile;
    public string imageFileName;

    // ───────────────── Visual Tuning ────────────
    [Header("Visual Tuning")]
    [Range(0f, 1f)] public float filteredDim = 0.08f; // nearly transparent when filtered-out
    public Color filteredTint = Color.white;

    // runtime MPBs
    MaterialPropertyBlock _mpbTint;
    MaterialPropertyBlock _mpbDisp;

    // ───────────────── Lifecycle ────────────────
    void Awake()
    {
        AutoDetectRenderersIfNeeded();     // your original backplate detection
        AutoPickDisplayRendererIfNeeded(); // NEW: prefer "DisplayPlane" / best fallback
        ClearTexture();                    // NEW: start with a clean plane (no stale images)
    }

    // ───────────────── Highlighting API ────────
    public void ResetHighlightTransparentAll() => SetTint(filteredTint, filteredDim);
    public void ResetHighlight()               => SetTint(Color.white, 1f);
    public void HighlightZone(Color c)         => SetTint(c, 1f);

    public void SetFilteredOutVisual(bool isMatch, Color matchTint, float nonMatchAlpha)
    {
        if (isMatch) SetTint(matchTint, 1f);
        else         SetTint(filteredTint, Mathf.Clamp01(nonMatchAlpha));
    }

    public void SetDisplayVisible(bool on)
    {
        if (displayRenderer) displayRenderer.enabled = on;
    }

    // ───────────────── Image binding ────────────
    public bool BindOwnImage(string rootFolder = "ProductImages")
    {
    // Prefer the normalized imageFile; fall back to legacy imageFileName
    string key = !string.IsNullOrWhiteSpace(imageFile) ? imageFile : imageFileName;
    key = ProductImageAssigner.NormalizeKey(key);

    // If nothing specified, clear any existing texture and hide the display
    if (string.IsNullOrWhiteSpace(key))
    {
        ClearTexture();
        SetDisplayVisible(false);
        return false;
    }

    bool ok = TryAssignTextureFromFileName(key, rootFolder);

    // Show the display only if we successfully loaded a texture
    SetDisplayVisible(ok);

    if (!ok)
    {
        // Ensure we don't leave an old image "ghosted" on failure
        ClearTexture();
    }

    return ok;
}

public bool TryAssignTextureFromFileName(string normalizedKeyOrNull, string rootFolder = "ProductImages")
{
    // Treat null/empty as "no image" for this slot
    if (string.IsNullOrWhiteSpace(normalizedKeyOrNull))
    {
        ClearTexture();
        SetDisplayVisible(false);
        return false;
    }

    var tex = ProductImageAssigner.TryLoadTextureFromResources(normalizedKeyOrNull);
    SetTexture(tex);

    // Show only if a texture was actually found
    SetDisplayVisible(tex != null);

    if (!tex)
    {
        // Clear any previous texture overrides if load failed
        ClearTexture();
    }

    return tex != null;
}

    public void SetTexture(Texture2D tex)
    {
        if (!displayRenderer) return;

        int slot = Mathf.Clamp(displayMaterialIndex, 0, Mathf.Max(0, displayRenderer.sharedMaterials.Length - 1));
        var mpb = _mpbDisp ?? (_mpbDisp = new MaterialPropertyBlock());
        displayRenderer.GetPropertyBlock(mpb, slot);

        int baseMapId  = Shader.PropertyToID("_BaseMap");
        int mainTexId  = Shader.PropertyToID("_MainTex");
        int baseColId  = Shader.PropertyToID("_BaseColor");
        int colorId    = Shader.PropertyToID("_Color");

        // bind texture (if available)
        if (tex)
        {
            var mats = displayRenderer.sharedMaterials;
            var mat  = (slot >= 0 && slot < mats.Length) ? mats[slot] : null;

            if (mat && mat.HasProperty(baseMapId)) mpb.SetTexture(baseMapId, tex);
            else                                   mpb.SetTexture(mainTexId, tex);
        }
        else
        {
            // if null, ensure we clear any MPB texture slot
            if (mpb.GetTexture(baseMapId)) mpb.SetTexture(baseMapId, null);
            if (mpb.GetTexture(mainTexId)) mpb.SetTexture(mainTexId, null);
        }

        // normalize display color to fully opaque white (prevents ghosting)
        {
            var mats = displayRenderer.sharedMaterials;
            var mat  = (slot >= 0 && slot < mats.Length) ? mats[slot] : null;

            if (mat && mat.HasProperty(baseColId)) mpb.SetColor(baseColId, Color.white);
            else if (mat && mat.HasProperty(colorId)) mpb.SetColor(colorId, Color.white);
        }

        displayRenderer.SetPropertyBlock(mpb, slot);
    }

    /// <summary>
    /// Safely clears the current texture from the display plane's MPB (does not touch tint).
    /// </summary>
    public void ClearTexture()
    {
        if (!displayRenderer) return;

        int slot = Mathf.Clamp(displayMaterialIndex, 0, Mathf.Max(0, displayRenderer.sharedMaterials.Length - 1));

        // IMPORTANT:
        // MaterialPropertyBlock.SetTexture(...) does NOT accept null and will throw ArgumentNullException.
        // To "clear" an overridden texture, we clear the property block and re-apply it.
        var mpb = _mpbDisp ?? (_mpbDisp = new MaterialPropertyBlock());
        mpb.Clear();
        displayRenderer.SetPropertyBlock(mpb, slot);
    }

    // ───────────────── Internals ────────────────
    void SetTint(Color c, float a)
    {
        if (!tintRenderer) return; // nothing to tint

        int baseColorId = Shader.PropertyToID("_BaseColor");
        int colorId     = Shader.PropertyToID("_Color");

        var mpb = _mpbTint ?? (_mpbTint = new MaterialPropertyBlock());
        tintRenderer.GetPropertyBlock(mpb);

        var col = new Color(c.r, c.g, c.b, a);

        var mat = tintRenderer.sharedMaterial;
        if (mat && mat.HasProperty(baseColorId)) mpb.SetColor(baseColorId, col);
        else                                     mpb.SetColor(colorId,     col);

        tintRenderer.SetPropertyBlock(mpb);
    }

    /// <summary>
    /// Your original backplate (tint) detection; keeps display plane out.
    /// </summary>
    void AutoDetectRenderersIfNeeded()
    {
        if (!tintRenderer || (displayRenderer && tintRenderer == displayRenderer))
        {
            var all = GetComponentsInChildren<MeshRenderer>(true);

            MeshRenderer best = null;
            float bestArea = 0f;

            foreach (var r in all)
            {
                if (!r || (displayRenderer && r == displayRenderer)) continue;

                var n = r.gameObject.name;
                if (n.Contains("Display", System.StringComparison.OrdinalIgnoreCase) ||
                    n.Contains("Image",   System.StringComparison.OrdinalIgnoreCase) ||
                    n.Contains("Plane",   System.StringComparison.OrdinalIgnoreCase))
                    continue;

                var b = r.bounds;
                float area = Mathf.Max(0.0001f, (b.size.x * b.size.y) + (b.size.x * b.size.z) + (b.size.y * b.size.z));
                if (area > bestArea) { bestArea = area; best = r; }
            }

            if (best) tintRenderer = best;
        }
    }

    /// <summary>
    /// NEW: picks the display plane. Prefer child named "DisplayPlane",
    /// else choose the front-most & largest renderer.
    /// </summary>
    void AutoPickDisplayRendererIfNeeded()
    {
        if (displayRenderer) return;

        var all = GetComponentsInChildren<MeshRenderer>(true);
        var byName = all.FirstOrDefault(r => r && r.name.Equals("DisplayPlane", System.StringComparison.OrdinalIgnoreCase));

        if (byName) { displayRenderer = byName; return; }

        if (all.Length > 0)
        {
            displayRenderer = all
                .OrderByDescending(r => r.bounds.size.magnitude)
                .ThenByDescending(r => r.transform.position.z)
                .FirstOrDefault();
        }
    }

    // ───────────────── Editor helpers ───────────
#if UNITY_EDITOR
    [ContextMenu("Renderers/Auto-Detect (pick backplate & keep display)")]
    void CtxAutoDetect() => AutoDetectRenderersIfNeeded();

    [ContextMenu("Renderers/Normalize Display Alpha (white, opaque)")]
    void CtxNormalizeDisplay() => SetTexture(null); // also normalizes color

    [ContextMenu("Renderers/Clear Display Texture (MPB)")]
    void CtxClearTexture() => ClearTexture();
#endif
}