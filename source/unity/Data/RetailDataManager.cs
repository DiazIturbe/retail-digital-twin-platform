// Assets/Scripts/RetailDataManager.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using JD.Retail; // for ProductImageAssigner.NormalizeKey

/// <summary>
/// Owns product metadata in-scene, builds filter dropdowns, and exposes
/// navigation helpers the UI can call. For movement it talks to PlayerMovement.
/// Also supports CSV import via ImportFromCsv(string path).
/// </summary>
public class RetailDataManager : MonoBehaviour
{
    // -------------------- UI: Filters & Search --------------------
    [Header("UI: Filters & Search")]
    public TMP_Dropdown brandDropdown;
    public TMP_Dropdown genderDropdown;
    public TMP_Dropdown departmentDropdown;
    public TMP_Dropdown sportsDropdown;     // optional
    public TMP_Dropdown sizeRangeDropdown;  // optional

    public TMP_InputField searchInput;
    public UnityEngine.UI.Button goToCodeButton;
    public UnityEngine.UI.Button applyFiltersButton;
    public UnityEngine.UI.Button resetFiltersButton;

    // --------------------------- Navigation -----------------------
    [Header("Navigation")]
    public Transform player;                       // root object that has PlayerMovement
    public float moveOffsetBack = 2f;              // how far behind a zone to target
    public float moveOffsetUp   = 1.7f;            // camera height offset
    public float moveSnapSeconds = 0f;             // kept for compatibility (unused)

    // Optional named store targets (hook these in the Inspector if you want the quick buttons)
    [Header("Optional: named store targets for UI shortcuts")]
    public Transform Target_Men_1_Apparel;
    public Transform Target_Men_2_Apparel;
    public Transform Target_Juniors_Apparel;
    public Transform Target_Womens_Apparel;
    public Transform Target_Men_1_Footwear;
    public Transform Target_Men_2_Footwear;
    public Transform Target_Juniors_Footwear;
    public Transform Target_Womens_Footwear;
    public Transform Target_Kids_Footwear;
    public Transform Target_Accessories;

    // ---------------------------- Runtime -------------------------
    private RetailZoneHighlighter[] _zones;

    private readonly HashSet<string> _brands      = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _genders     = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _departments = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _sports      = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _sizes       = new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, RetailZoneHighlighter> _byProductCode = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, RetailZoneHighlighter> _byJestaStyle  = new(StringComparer.OrdinalIgnoreCase);

    // Target change event for UI (optional)
    public event Action<string> OnTargetChanged;
    private string _currentTargetName;

    // ==============================================================
    // Lifecycle
    // ==============================================================

    void Awake()
    {
        _zones = FindObjectsByType<RetailZoneHighlighter>(FindObjectsSortMode.None);
        BuildIndexes();
        BuildDropdowns();
        HookUI();
    }

    // ==============================================================
    // Build / Index / UI
    // ==============================================================

    public void RefreshFromScene()
    {
        _zones = FindObjectsByType<RetailZoneHighlighter>(FindObjectsSortMode.None);
        BuildIndexes();
        BuildDropdowns();
        Debug.Log("[RetailDataManager] Refreshed from scene/import.");
    }

    private void BuildIndexes()
    {
        _brands.Clear(); _genders.Clear(); _departments.Clear(); _sports.Clear(); _sizes.Clear();
        _byProductCode.Clear(); _byJestaStyle.Clear();

        foreach (var z in _zones)
        {
            if (!string.IsNullOrWhiteSpace(z.brand))          _brands.Add(z.brand.Trim());
            if (!string.IsNullOrWhiteSpace(z.genderTarget))   _genders.Add(z.genderTarget.Trim());
            if (!string.IsNullOrWhiteSpace(z.department))     _departments.Add(z.department.Trim());
            if (!string.IsNullOrWhiteSpace(z.sportsCategory)) _sports.Add(z.sportsCategory.Trim());
            if (!string.IsNullOrWhiteSpace(z.sizeRange))      _sizes.Add(z.sizeRange.Trim());

            var pc = Safe(z.productCode);
            var js = Safe(z.jestaStyle);
            if (!string.IsNullOrEmpty(pc)) _byProductCode[pc] = z;
            if (!string.IsNullOrEmpty(js)) _byJestaStyle[js]  = z;
        }
    }

    private static string Safe(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private void BuildDropdowns()
    {
        SetOptions(brandDropdown,      _brands,      "All Brands");
        SetOptions(genderDropdown,     _genders,     "All Genders");
        SetOptions(departmentDropdown, _departments, "All Departments");
        if (sportsDropdown)    SetOptions(sportsDropdown,    _sports, "All Sports");
        if (sizeRangeDropdown) SetOptions(sizeRangeDropdown, _sizes,  "All Sizes");
    }

    private static void SetOptions(TMP_Dropdown dd, IEnumerable<string> values, string firstLabel)
    {
        if (!dd) return;
        var opts = new List<string> { firstLabel };
        opts.AddRange(values.OrderBy(v => v, StringComparer.OrdinalIgnoreCase));
        dd.ClearOptions();
        dd.AddOptions(opts);
        dd.value = 0;
    }

    private void HookUI()
    {
        if (goToCodeButton)     goToCodeButton.onClick.AddListener(GoToCode);
        if (applyFiltersButton) applyFiltersButton.onClick.AddListener(ApplyFilters);
        if (resetFiltersButton) resetFiltersButton.onClick.AddListener(ResetFilters);
    }

    // ==============================================================
    // CSV Import (robust; supports wall/meter/column/row if present)
    // ==============================================================

    /// <summary>
    /// Import layout metadata from a CSV file on disk and apply to in-scene zones.
    /// Expected columns (case-insensitive; spaces/underscores/dashes ignored):
    /// - Required: zoneId
    /// - Product: productCode, jestaStyle, description, brand, genderTarget, department, sportsCategory, sizeRange, price
    /// - Flags:   isBestSeller, isPromoted, isGlobalAccess
    /// - Image:   imageFile (preferred) or imageFileName
    /// - Optional structure: wall, meter, column, row (written if fields exist on RetailZoneHighlighter)
    /// </summary>
    public void ImportFromCsv(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            Debug.LogError($"[RetailDataManager] CSV not found: {path}");
            return;
        }

        var zonesInScene = FindObjectsByType<RetailZoneHighlighter>(FindObjectsSortMode.None);
        var byZoneId = new Dictionary<string, RetailZoneHighlighter>(StringComparer.OrdinalIgnoreCase);
        foreach (var z in zonesInScene)
        {
            var id = z?.zoneId;
            if (!string.IsNullOrWhiteSpace(id))
            {
                var key = id.Trim();
                if (!byZoneId.ContainsKey(key)) byZoneId[key] = z;
                else Debug.LogWarning($"[Import] Duplicate zoneId in scene ignored: '{key}' (object {z.name})");
            }
        }

        var allLines = File.ReadAllLines(path);
        if (allLines.Length < 2)
        {
            Debug.LogWarning($"[RetailDataManager] CSV '{path}' is empty or has no data rows.");
            return;
        }

        // Header map
        var header = SplitCsvLine(allLines[0]);
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < header.Length; i++)
        {
            var norm = NormalizeHeader(header[i]);
            if (!map.ContainsKey(norm)) map[norm] = i;
        }

        int applied = 0, missingZone = 0, dupRows = 0, imageApplied = 0, imageMissing = 0;
        var seenZoneRow = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int li = 1; li < allLines.Length; li++)
        {
            var row = SplitCsvLine(allLines[li]);
            if (row.Length == 0) continue;

            string zoneId = GetField(header, map, row, "zoneId","zone","id")?.Trim();
            if (string.IsNullOrEmpty(zoneId)) { missingZone++; continue; }

            if (!byZoneId.TryGetValue(zoneId, out var z))
            {
                Debug.LogWarning($"[Import] No scene zone matches zoneId '{zoneId}' (line {li+1}).");
                missingZone++;
                continue;
            }

            if (!seenZoneRow.Add(zoneId))
            {
                Debug.LogWarning($"[Import] Duplicate CSV row for zoneId '{zoneId}' (line {li+1}). Using the latest.");
                dupRows++;
            }

#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(z, "Import Retail Zone");
#endif
            // Product/meta
            z.productCode    = TrimOrNull(GetField(header, map, row, "productCode","product","code"));
            z.jestaStyle     = TrimOrNull(GetField(header, map, row, "jestaStyle","jestastyle","jesta"));
            z.description    = TrimOrNull(GetField(header, map, row, "description","desc"));
            z.brand          = TrimOrNull(GetField(header, map, row, "brand"));
            z.genderTarget   = TrimOrNull(GetField(header, map, row, "genderTarget","gender"));
            z.department     = TrimOrNull(GetField(header, map, row, "department","dept"));
            z.sportsCategory = TrimOrNull(GetField(header, map, row, "sportsCategory","sport","sports"));
            z.sizeRange      = TrimOrNull(GetField(header, map, row, "sizeRange","sizerange","size"));
            z.price          = TrimOrNull(GetField(header, map, row, "price"));

            // Flags
            z.isBestSeller   = ParseBool(GetField(header, map, row, "isBestSeller","bestseller","best"));
            z.isPromoted     = ParseBool(GetField(header, map, row, "isPromoted","onsale","promoted","promo"));
            z.isGlobalAccess = ParseBool(GetField(header, map, row, "isGlobalAccess","globalaccess","jdglobalaccess"));

            // Optional structural fields — only applied if RZH exposes these members
            SetIfExists(z, "wall",   TrimOrNull(GetField(header, map, row, "wall")));
            SetIfExists(z, "meter",  TrimOrNull(GetField(header, map, row, "meter")));
            SetIfExists(z, "column", TrimOrNull(GetField(header, map, row, "column")));
            SetIfExists(z, "row",    TrimOrNull(GetField(header, map, row, "row")));

            // -------- Image binding (UPDATED) --------
            var rawImage = GetField(header, map, row,
                                    "imageFile", "image", "imagefilename", "imagefile");

            if (!string.IsNullOrWhiteSpace(rawImage))
            {
                // store the exact CSV value (usually includes extension)
                z.imageFileName = TrimOrNull(rawImage);

                // normalized key = just trimmed + extension removed
                z.imageFile = ProductImageAssigner.NormalizeKey(rawImage);

                if (z.TryAssignTextureFromFileName(z.imageFile))
                    imageApplied++;
                else
                    imageMissing++;
            }
            else
            {
                z.imageFileName = null;
                z.imageFile     = null;
            }
            // -----------------------------------------

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(z);
#endif
            applied++;
        }

#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
#endif

        RefreshFromScene();
        Debug.Log($"[RetailDataManager] Import '{Path.GetFileName(path)}' → rows:{allLines.Length - 1}, applied:{applied}, missing zone:{missingZone}, duplicate rows:{dupRows}, images ok:{imageApplied}, images missing:{imageMissing}");
    }

    // ==============================================================
    // Filters
    // ==============================================================

    public void ApplyFilters()
    {
        string selBrand  = GetSel(brandDropdown, "All Brands");
        string selGender = GetSel(genderDropdown, "All Genders");
        string selDept   = GetSel(departmentDropdown, "All Departments");
        string selSport  = sportsDropdown ? GetSel(sportsDropdown, "All Sports") : null;
        string selSize   = sizeRangeDropdown ? GetSel(sizeRangeDropdown, "All Sizes") : null;

        foreach (var z in _zones)
        {
            bool keep = true;
            if (!IsAll(selBrand)  && !Eq(z.brand,          selBrand))  keep = false;
            if (!IsAll(selGender) && !Eq(z.genderTarget,   selGender)) keep = false;
            if (!IsAll(selDept)   && !Eq(z.department,     selDept))   keep = false;
            if (sportsDropdown    && !IsAll(selSport) && !Eq(z.sportsCategory, selSport)) keep = false;
            if (sizeRangeDropdown && !IsAll(selSize)  && !Eq(z.sizeRange,      selSize))  keep = false;

            z.HighlightZone(keep ? Color.yellow : new Color(1,1,1,0.15f));
        }
    }

    public void ResetFilters()
    {
        if (brandDropdown)      brandDropdown.value = 0;
        if (genderDropdown)     genderDropdown.value = 0;
        if (departmentDropdown) departmentDropdown.value = 0;
        if (sportsDropdown)     sportsDropdown.value = 0;
        if (sizeRangeDropdown)  sizeRangeDropdown.value = 0;

        foreach (var z in _zones)
            z.HighlightZone(new Color(1,1,1,0.15f));
    }

    private static string GetSel(TMP_Dropdown dd, string defaultLabel)
    {
        if (!dd || dd.options == null || dd.options.Count == 0) return defaultLabel;
        var val = dd.options[Mathf.Clamp(dd.value, 0, dd.options.Count - 1)].text;
        return string.IsNullOrWhiteSpace(val) ? defaultLabel : val;
    }

    private static bool IsAll(string s) =>
        string.IsNullOrEmpty(s) || s.Trim().StartsWith("all ", StringComparison.OrdinalIgnoreCase);

    private static bool Eq(string a, string b) =>
        !(string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) &&
        string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    // ==============================================================
    // Search / Navigation
    // ==============================================================

    public void GoToCode()
    {
        var q = searchInput ? searchInput.text : null;
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if (string.IsNullOrEmpty(q)) return;

        if (_byProductCode.TryGetValue(q, out var zByProduct)) { MoveTo(zByProduct); return; }
        if (_byJestaStyle.TryGetValue(q, out var zByJesta))   { MoveTo(zByJesta);   return; }

        var ql = q.ToLowerInvariant();
        var found = _zones.FirstOrDefault(z => !string.IsNullOrWhiteSpace(z.description) &&
                                               z.description.Trim().ToLowerInvariant().Contains(ql));
        if (found) MoveTo(found);
    }

    public void SetTarget(string friendlyName)
    {
        Transform t = friendlyName switch
        {
            "Men 1 Apparel"       => Target_Men_1_Apparel,
            "Men 2 Apparel"       => Target_Men_2_Apparel,
            "Juniors Apparel"     => Target_Juniors_Apparel,
            "Women Apparel"       => Target_Womens_Apparel,
            "Men 1 Footwear"      => Target_Men_1_Footwear,
            "Men 2 Footwear"      => Target_Men_2_Footwear,
            "Juniors Footwear"    => Target_Juniors_Footwear,
            "Women Footwear"      => Target_Womens_Footwear,
            "Kids Footwear"       => Target_Kids_Footwear,
            "Accessories"         => Target_Accessories,
            _ => null
        };
        if (t) MoveToWorld(t.position, t.forward, friendlyName);
    }

    public void ClearTarget()
    {
        _currentTargetName = null;
        OnTargetChanged?.Invoke(null);
    }

    private void MoveTo(RetailZoneHighlighter z)
    {
        if (!z) return;
        var t = z.transform;
        var dest = t.position + (-t.forward * moveOffsetBack) + (Vector3.up * moveOffsetUp);
        MoveToWorld(dest, t.forward, z.zoneId);
    }

    private void MoveToWorld(Vector3 worldPoint, Vector3 faceDir, string label)
    {
        if (!player) return;

        var mover = player.GetComponent<PlayerMovement>();
        if (mover) mover.MoveTo(worldPoint);
        else
        {
            player.position = worldPoint;
            player.LookAt(player.position + Vector3.Scale(faceDir, new Vector3(1, 0, 1)));
        }

        _currentTargetName = label;
        OnTargetChanged?.Invoke(label);
    }

    // ==============================================================
    // CSV helpers
    // ==============================================================

    private static bool ParseBool(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return false;
        s = s.Trim().ToLowerInvariant();
        return s == "1" || s == "true" || s == "yes" || s == "y";
    }

    private static string TrimOrNull(string v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static string NormalizeHeader(string h)
    {
        if (string.IsNullOrWhiteSpace(h)) return "";
        var s = h.Trim().ToLowerInvariant();
        s = s.Replace(" ", "").Replace("_", "").Replace("-", "");
        return s;
    }

    private static string GetField(string[] header, Dictionary<string,int> map, string[] row, params string[] aliases)
    {
        foreach (var a in aliases)
        {
            var k = NormalizeHeader(a);
            if (map.TryGetValue(k, out var idx))
                return (idx >= 0 && idx < row.Length) ? row[idx] : null;
        }
        return null;
    }

    /// <summary>
    /// Minimal CSV splitter supporting quoted fields, commas in quotes, and "" escaping.
    /// </summary>
    private static string[] SplitCsvLine(string line)
    {
        if (line == null) return Array.Empty<string>();
        var matches = Regex.Matches(line, "(?<=^|,)(\"(?:[^\"]|\"\")*\"|[^,]*)");
        var list = new List<string>(matches.Count);
        foreach (Match m in matches)
        {
            var v = m.Value;
            if (v.StartsWith("\"") && v.EndsWith("\""))
                v = v.Substring(1, v.Length - 2).Replace("\"\"", "\"");
            list.Add(v);
        }
        return list.ToArray();
    }

    /// <summary>
    /// Sets a string field/property on target if a public member named <paramref name="memberName"/>
    /// exists (case-insensitive). Safe no-op otherwise.
    /// </summary>
    private static void SetIfExists(object target, string memberName, string value)
    {
        if (target == null || string.IsNullOrEmpty(memberName)) return;

        var type = target.GetType();
        // Property?
        var prop = type.GetProperty(memberName,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.IgnoreCase);
        if (prop != null && prop.CanWrite && prop.PropertyType == typeof(string))
        {
            prop.SetValue(target, value, null);
            return;
        }
        // Field?
        var field = type.GetField(memberName,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.IgnoreCase);
        if (field != null && field.FieldType == typeof(string))
        {
            field.SetValue(target, value);
        }
    }
}