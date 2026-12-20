using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using JD.Retail; // for ProductImageAssigner helpers and zone.BindOwnImage()

[DisallowMultipleComponent]
public class RetailUIController : MonoBehaviour
{
    [Header("Data Sources")]
    // NOTE: We no longer depend on a runtime CSV importer component here.
    [SerializeField] private string resourcesFolderForImages = "ProductImages"; // root passed to BindOwnImage
    [SerializeField] private bool alwaysAssignImagesOnFilterPass = true;

    [Header("Dropdowns (TMP)")]
    [SerializeField] private TMP_Dropdown brandDD;
    [SerializeField] private TMP_Dropdown genderDD;
    [SerializeField] private TMP_Dropdown departmentDD;
    [SerializeField] private TMP_Dropdown sportDD;

    [Header("Filter Buttons (toggle-style)")]
    [SerializeField] private Button bestSellerBtn;
    [SerializeField] private Button onSaleBtn;
    [SerializeField] private Button globalAccessBtn;

    [Header("Action Buttons")]
    [SerializeField] private Button applyBtn;
    [SerializeField] private Button resetBtn;
    [SerializeField] private Button goBtn;

    [Header("Search (Go To SKU / ProductCode)")]
    [SerializeField] private TMP_InputField skuInput;

    [Header("Targets & Movement")]
    [SerializeField] private Transform playerOrCameraRoot;   // object with NavMeshAgent (+ optionally CharacterController)
    [Tooltip("Yaw pivot used by mouse-look. If null, uses playerOrCameraRoot.")]
    [SerializeField] private Transform cameraYaw;
    [SerializeField] private List<Transform> targets = new List<Transform>();
    [SerializeField, Range(0.01f, 1f)] private float arriveEpsilon = 0.08f;
    [SerializeField, Range(30f, 540f)] private float turnSpeedDegPerSec = 140f;
    [SerializeField, Range(0f, 2f)] private float keepAwayFromWalls = 0.45f;
    [SerializeField] private Vector3 focusOffset = new Vector3(0, 0, -1.5f);

    [Header("Rotation Preferences")]
    [Tooltip("If true, face the target when jumping to a target (unless user moved mouse recently).")]
    [SerializeField] private bool rotateTowardTargets = true;
    [Tooltip("If true, face the movement direction while traveling (unless user moved mouse recently).")]
    [SerializeField] private bool rotateTowardVelocity = true;
    [Tooltip("How long after mouse movement (or strafing) we avoid auto-rotating yaw (seconds).")]
    [SerializeField, Range(0f, 2f)] private float respectMouseLookSeconds = 0.75f;

    [Header("Arrow Nudge (free movement)")]
    [Tooltip("Meters per click for arrow buttons & keyboard (WASD/Arrows).")]
    [SerializeField] private float nudgeStep = 1.2f;
    [SerializeField] private bool  nudgeInLocalSpace = true;
    [Tooltip("If true, yaw also rotates during nudges. Leave OFF for strafing.")]
    [SerializeField] private bool rotateOnNudge = false;
    [SerializeField] private Button leftArrowBtn;
    [SerializeField] private Button rightArrowBtn;
    [SerializeField] private Button upArrowBtn;     // forward
    [SerializeField] private Button downArrowBtn;   // back
    [SerializeField] private Button nextTargetBtn;
    [SerializeField] private Button prevTargetBtn;

    [Header("Auto Target Buttons (dynamic)")]
    [SerializeField] private RectTransform targetsBar;
    [SerializeField] private Button targetButtonPrefab;
    [SerializeField] private bool labelTargetsByName = true;

    [Header("Manual Target Buttons (fallback)")]
    [Tooltip("Used only if targetsBar/prefab are NOT set. Order must match Targets list.")]
    [SerializeField] private List<Button> manualTargetButtons = new List<Button>();

    [Header("Filter Visuals")]
    [SerializeField] private Color matchColor        = new Color(0.30f, 0.85f, 1f, 1f);
    [SerializeField] private Color bestSellerColor   = new Color(1f, 0.85f, 0.30f, 1f);
    [SerializeField] private Color onSaleColor       = new Color(1f, 0.40f, 0.40f, 1f);
    [SerializeField] private Color globalAccessColor = new Color(0.55f, 0.95f, 0.55f, 1f);
    [SerializeField, Range(0f,1f)] private float nonMatchAlpha = 0.08f;
    [SerializeField] private bool onlyAffectPopulatedZones = true;

    [Tooltip("When NO filters are active: true = dim/transparent all zones, false = show neutral white.")]
    [SerializeField] private bool dimWhenNoFilters = true;

    [Header("Extras")]
    [Tooltip("Toggles all display panes on/off.")]
    [SerializeField] private Button displayPaneToggleBtn;

    // ========= Free-move settings =========
    [Header("Free Move (Continuous)")]
    [Tooltip("Base speed for continuous free movement via WASD/Arrow keys.")]
    [SerializeField] private float freeMoveSpeed = 2.5f;
    [Tooltip("Hold LeftShift to multiply speed (sprint).")]
    [SerializeField] private float freeMoveSprintMultiplier = 1.8f;
    [Tooltip("If true, free-move is relative to cameraYaw forward/right. If false, world axes.")]
    [SerializeField] private bool freeMoveUsesCameraYaw = true;
    [Tooltip("If true, free-move ignores collisions (teleport-like). If false and CharacterController exists, uses CC.Move().")]
    [SerializeField] private bool freeMoveIgnoreCollisions = true;

    [Tooltip("Smoothing when re-engaging NavMesh after free move (seconds). 0 = immediate.")]
    [SerializeField, Range(0f, 0.5f)] private float reengageAgentDelay = 0.08f;

    // runtime
    List<RetailZoneHighlighter> _zones;
    Dictionary<string, RetailZoneHighlighter> _byCode, _byJesta;
    int _targetIndex = -1;
    bool _reqBestSeller, _reqPromoted, _reqGlobalAccess;
    bool _displayOn = true;

    // movement helpers
    NavMeshAgent _agent;
    CharacterController _cc;

    // smooth yaw target (optional)
    Vector3? _wantLookAt = null;

    // mouse-look / yaw gating
    float _lastMouseLookTime = -999f;

    // suppression window to keep yaw steady after strafes
    float _suppressAutoYawUntil = -999f;

    // track manual movement to smoothly transition
    float _lastManualMoveTime = -999f;
    float _agentResumeAt = -999f;

    readonly Color _btnOn  = new Color(0.18f, 0.7f, 1f, 1f);
    readonly Color _btnOff = Color.white;

    void Awake()
    {
        _zones = Object.FindObjectsByType<RetailZoneHighlighter>(FindObjectsSortMode.None).ToList();
        RebuildLookups();

        if (!playerOrCameraRoot)
        {
            Debug.LogWarning("[RetailUI] PlayerOrCameraRoot is not assigned.");
        }
        else
        {
            _agent = playerOrCameraRoot.GetComponent<NavMeshAgent>();
            _cc    = playerOrCameraRoot.GetComponent<CharacterController>();

            if (_agent == null)
                Debug.LogWarning("[RetailUI] No NavMeshAgent on PlayerOrCameraRoot. Movement will not pathfind.");
            else
                PrepareAgentDefaults();
        }

        Hook(brandDD); Hook(genderDD); Hook(departmentDD); Hook(sportDD);

        if (bestSellerBtn)   bestSellerBtn.onClick.AddListener(() => { _reqBestSeller   = !_reqBestSeller;   UpdateToggleVisual(bestSellerBtn, _reqBestSeller);   ApplyFilters(); });
        if (onSaleBtn)       onSaleBtn.onClick.AddListener(()   => { _reqPromoted      = !_reqPromoted;      UpdateToggleVisual(onSaleBtn, _reqPromoted);         ApplyFilters(); });
        if (globalAccessBtn) globalAccessBtn.onClick.AddListener(() => { _reqGlobalAccess = !_reqGlobalAccess; UpdateToggleVisual(globalAccessBtn, _reqGlobalAccess); ApplyFilters(); });

        if (applyBtn) applyBtn.onClick.AddListener(ApplyFilters);
        if (resetBtn) resetBtn.onClick.AddListener(ResetAllFilters);
        if (goBtn)    goBtn.onClick.AddListener(GoToSkuFromUI);
        if (skuInput) skuInput.onSubmit.AddListener(_ => GoToSkuFromUI());

        if (nextTargetBtn) nextTargetBtn.onClick.AddListener(NextTarget);
        if (prevTargetBtn) prevTargetBtn.onClick.AddListener(PrevTarget);
        if (leftArrowBtn)  leftArrowBtn.onClick.AddListener(NudgeLeft);
        if (rightArrowBtn) rightArrowBtn.onClick.AddListener(NudgeRight);
        if (upArrowBtn)    upArrowBtn.onClick.AddListener(NudgeForward);
        if (downArrowBtn)  downArrowBtn.onClick.AddListener(NudgeBack);

        if (displayPaneToggleBtn) displayPaneToggleBtn.onClick.AddListener(ToggleDisplayPanes);

        BuildTargetButtons();
    }

    void OnDestroy()
    {
        Unhook(brandDD); Unhook(genderDD); Unhook(departmentDD); Unhook(sportDD);
    }

    void Start()
    {
        ApplyFilters();
        EnsureAgentOnNavMesh(warpToNearest: true);
    }

    // ===== Optional: can be called by your importer/menu after CSV load =====
    void OnImported(Dictionary<string, Dictionary<string, string>> rowsByZone)
    {
        _zones = Object.FindObjectsByType<RetailZoneHighlighter>(FindObjectsSortMode.None).ToList();
        RebuildLookups();

        var brands  = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        var genders = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        var depts   = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        var sports  = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        foreach (var row in rowsByZone.Values)
        {
            if (row.TryGetValue("brand", out var b) && !string.IsNullOrWhiteSpace(b))          brands.Add(b.Trim());
            if (row.TryGetValue("genderTarget", out var g) && !string.IsNullOrWhiteSpace(g))   genders.Add(g.Trim());
            if (row.TryGetValue("department", out var d) && !string.IsNullOrWhiteSpace(d))     depts.Add(d.Trim());
            if (row.TryGetValue("sportsCategory", out var s) && !string.IsNullOrWhiteSpace(s)) sports.Add(s.Trim());
        }

        SetOptions(brandDD, brands);
        SetOptions(genderDD, genders);
        SetOptions(departmentDD, depts);
        SetOptions(sportDD, sports);

        ApplyFilters();
        RefreshTargetButtonLabels();
    }

    // ===== Filtering =====
    bool HasActiveFilters()
    {
        bool anyDropdown =
            GetChoice(brandDD) != null ||
            GetChoice(genderDD) != null ||
            GetChoice(departmentDD) != null ||
            GetChoice(sportDD) != null;

        bool anyToggle = _reqBestSeller || _reqPromoted || _reqGlobalAccess;
        return anyDropdown || anyToggle;
    }

    public void ApplyFilters()
    {
        if (!HasActiveFilters())
        {
            int affected = 0, tex = 0;
            foreach (var z in _zones)
            {
                if (!z) continue;

                if (onlyAffectPopulatedZones &&
                    string.IsNullOrWhiteSpace(z.brand) &&
                    string.IsNullOrWhiteSpace(z.department) &&
                    string.IsNullOrWhiteSpace(z.productCode))
                    continue;

                if (dimWhenNoFilters)
                {
                    // Treat as “nothing selected” → dim everything
                    z.SetFilteredOutVisual(false, matchColor, nonMatchAlpha);
                }
                else
                {
                    // Old behavior: fully opaque white
                    z.ResetHighlight();
                }

                if (_displayOn && alwaysAssignImagesOnFilterPass)
                {
                    if (z.BindOwnImage(resourcesFolderForImages)) tex++;
                }

                affected++;
            }
            Debug.Log($"[RetailUI] No filters → {(dimWhenNoFilters ? "Dim all" : "Neutral white")}  Affected:{affected}  Images bound:{tex}");
            return;
        }

        string brandSel  = GetChoice(brandDD);
        string genderSel = GetChoice(genderDD);
        string deptSel   = GetChoice(departmentDD);
        string sportSel  = GetChoice(sportDD);

        Color matchTint = ComputeActiveFilterColor();

        int matched = 0, affected2 = 0;

        foreach (var z in _zones)
        {
            if (!z) continue;

            if (onlyAffectPopulatedZones &&
                string.IsNullOrWhiteSpace(z.brand) &&
                string.IsNullOrWhiteSpace(z.department) &&
                string.IsNullOrWhiteSpace(z.productCode))
                continue;

            bool isMatch =
                (brandSel  == null || EqualsCI(z.brand,        brandSel))  &&
                (genderSel == null || EqualsCI(z.genderTarget, genderSel)) &&
                (deptSel   == null || EqualsCI(z.department,   deptSel))   &&
                (!_reqBestSeller   || z.isBestSeller) &&
                (!_reqPromoted     || z.isPromoted) &&
                (!_reqGlobalAccess || z.isGlobalAccess);

            if (sportSel != null) isMatch = isMatch && EqualsCI(z.sportsCategory, sportSel);

            z.SetFilteredOutVisual(isMatch, matchTint, nonMatchAlpha);

            if (_displayOn && (alwaysAssignImagesOnFilterPass || isMatch))
            {
                z.BindOwnImage(resourcesFolderForImages);
            }

            matched += isMatch ? 1 : 0;
            affected2++;
        }

        Debug.Log($"[RetailUI] Applied filters → Matched:{matched} / Affected:{affected2}");
    }

    Color ComputeActiveFilterColor()
    {
        var actives = new List<Color>(3);
        if (_reqBestSeller)   actives.Add(bestSellerColor);
        if (_reqPromoted)     actives.Add(onSaleColor);
        if (_reqGlobalAccess) actives.Add(globalAccessColor);
        if (actives.Count == 0) return matchColor;

        float r=0,g=0,b=0,a=0;
        foreach (var c in actives){ r+=c.r; g+=c.g; b+=c.b; a+=c.a; }
        float n = actives.Count;
        return new Color(r/n, g/n, b/n, Mathf.Clamp01(a/n));
    }

    public void ResetAllFilters()
    {
        if (brandDD)      brandDD.value = 0;
        if (genderDD)     genderDD.value = 0;
        if (departmentDD) departmentDD.value = 0;
        if (sportDD)      sportDD.value = 0;

        _reqBestSeller = _reqPromoted = _reqGlobalAccess = false;
        UpdateToggleVisual(bestSellerBtn,   false);
        UpdateToggleVisual(onSaleBtn,       false);
        UpdateToggleVisual(globalAccessBtn, false);

        // Immediately reflect the “nothing selected” look
        int affected = 0, tex = 0;
        foreach (var z in _zones)
        {
            if (!z) continue;

            if (dimWhenNoFilters)
                z.SetFilteredOutVisual(false, matchColor, nonMatchAlpha);
            else
                z.ResetHighlight();

            if (_displayOn && alwaysAssignImagesOnFilterPass)
            {
                if (z.BindOwnImage(resourcesFolderForImages)) tex++;
            }

            affected++;
        }

        Debug.Log($"[RetailUI] Reset filters → {(dimWhenNoFilters ? "Dim all" : "Neutral white")}  Affected:{affected}  Images bound:{tex}");
    }

    // ===== Go To SKU =====
    public void GoToSkuFromUI()
    {
        var code = (skuInput && !string.IsNullOrWhiteSpace(skuInput.text)) ? skuInput.text.Trim() : null;
        if (!string.IsNullOrEmpty(code)) GoToSkuOrProductCode(code);
    }

    public void GoToSkuOrProductCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return;

        if ((_byCode != null && _byCode.TryGetValue(code, out var z)) ||
            (_byJesta!= null && _byJesta.TryGetValue(code, out z)))
        {
            z.HighlightZone(Color.yellow);
            if (_displayOn)
            {
                z.BindOwnImage(resourcesFolderForImages);
            }
            FocusZone(z);
        }
        else
        {
            Debug.LogWarning($"[RetailUI] No zone found for code '{code}'.");
        }
    }

    // ===== Movement (NavMeshAgent targets + Continuous Free-move) =====
    public void NextTarget(){ if (targets.Count>0){ _targetIndex=(++_targetIndex)%targets.Count; JumpToTarget(_targetIndex);} }
    public void PrevTarget(){ if (targets.Count>0){ _targetIndex=(--_targetIndex+targets.Count)%targets.Count; JumpToTarget(_targetIndex);} }
    public void SelectTarget(int index){ if (targets!=null && index>=0 && index<targets.Count){ _targetIndex=index; JumpToTarget(index);} }

    void JumpToTarget(int idx)
    {
        var dst = targets[idx].position;
        bool allowRotate = rotateTowardTargets && !MouseRecentlyMoved();
        SetAgentDestination(dst, rotate: allowRotate);
    }

    public void NudgeLeft()    => Nudge(Vector3.left    * nudgeStep);
    public void NudgeRight()   => Nudge(Vector3.right   * nudgeStep);
    public void NudgeForward() => Nudge(Vector3.forward * nudgeStep);
    public void NudgeBack()    => Nudge(Vector3.back    * nudgeStep);

    void Nudge(Vector3 delta)
    {
        if (!_agent || !playerOrCameraRoot) return;
        if (!EnsureAgentOnNavMesh(warpToNearest:true)) return;

        var basis = cameraYaw ? cameraYaw : playerOrCameraRoot;
        var d = nudgeInLocalSpace ? basis.TransformDirection(delta) : delta;

        Vector3 dst = playerOrCameraRoot.position + d;

        bool allowRotateForThisNudge = rotateOnNudge && !MouseRecentlyMoved();

        if (!allowRotateForThisNudge)
        {
            _wantLookAt = null;
            _suppressAutoYawUntil = Time.time;
        }

        if (TrySampleWithClearance(dst, keepAwayFromWalls, out var onMesh))
            SetAgentDestination(onMesh, rotate: allowRotateForThisNudge);
        else
            SetAgentDestination(dst, rotate: allowRotateForThisNudge);
    }

    void FocusZone(RetailZoneHighlighter z)
    {
        if (!z) return;
        var dest = z.transform.position + focusOffset;
        bool allowRotate = rotateTowardTargets && !MouseRecentlyMoved();
        SetAgentDestination(dest, rotate: allowRotate);
    }

    void PrepareAgentDefaults()
    {
        _agent.updateRotation = false;         // we rotate yaw manually
        _agent.autoBraking    = true;
        _agent.stoppingDistance = arriveEpsilon;
        _agent.isStopped = false;
    }

    bool EnsureAgentOnNavMesh(bool warpToNearest)
    {
        if (!_agent) return false;
        if (_agent.isOnNavMesh) return true;

        if (NavMesh.SamplePosition(playerOrCameraRoot.position, out var hit, 3.0f, NavMesh.AllAreas))
        {
            if (warpToNearest)
            {
                if (_cc) _cc.enabled = false;
                playerOrCameraRoot.position = hit.position;
                if (_cc) _cc.enabled = true;

                _agent.Warp(hit.position);
            }
            return true;
        }

        Debug.LogWarning("[RetailUI] Failed to place agent on NavMesh.");
        return false;
    }

    void SetAgentDestination(Vector3 worldPos, bool rotate)
    {
        if (!_agent || !playerOrCameraRoot) return;

        if (Time.time < _agentResumeAt)
            _agentResumeAt = Time.time;

        if (!EnsureAgentOnNavMesh(warpToNearest:true)) return;

        Vector3 dest = worldPos;
        if (NavMesh.SamplePosition(worldPos, out var hit, 2.5f, NavMesh.AllAreas))
            dest = hit.position;

        _agent.isStopped = false;
        _agent.ResetPath();
        _agent.SetDestination(dest);

        if (rotate) _wantLookAt = dest;
        else _wantLookAt = null;
    }

    // ===== Update: keyboard + camera yaw gating =====
    void Update()
    {
        float mx = Input.GetAxis("Mouse X");
        float my = Input.GetAxis("Mouse Y");
        if (Mathf.Abs(mx) > 0.0001f || Mathf.Abs(my) > 0.0001f)
            _lastMouseLookTime = Time.time;

        Vector3 inputDir = Vector3.zero;
        if (Input.GetKey(KeyCode.LeftArrow)  || Input.GetKey(KeyCode.A)) inputDir += Vector3.left;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) inputDir += Vector3.right;
        if (Input.GetKey(KeyCode.UpArrow)    || Input.GetKey(KeyCode.W)) inputDir += Vector3.forward;
        if (Input.GetKey(KeyCode.DownArrow)  || Input.GetKey(KeyCode.S)) inputDir += Vector3.back;

        bool anyHeld = inputDir.sqrMagnitude > 0.0001f;
        if (anyHeld)
        {
            inputDir.Normalize();
            float speed = freeMoveSpeed * (Input.GetKey(KeyCode.LeftShift) ? freeMoveSprintMultiplier : 1f);
            Vector3 basisF = Vector3.forward;
            Vector3 basisR = Vector3.right;

            if (freeMoveUsesCameraYaw && (cameraYaw || playerOrCameraRoot))
            {
                var yawTr = cameraYaw ? cameraYaw : playerOrCameraRoot;
                basisF = yawTr.forward; basisF.y = 0f; basisF.Normalize();
                basisR = yawTr.right;   basisR.y = 0f; basisR.Normalize();
            }

            Vector3 worldDelta = (basisR * inputDir.x + basisF * inputDir.z) * speed * Time.deltaTime;

            if (_agent)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }
            _wantLookAt = null;
            _lastManualMoveTime = Time.time;
            _agentResumeAt = Time.time + reengageAgentDelay;

            if (freeMoveIgnoreCollisions || _cc == null)
            {
                playerOrCameraRoot.position += worldDelta;
            }
            else
            {
                _cc.Move(worldDelta);
            }

            if (rotateTowardVelocity && !MouseRecentlyMoved())
            {
                var yawTr = cameraYaw ? cameraYaw : playerOrCameraRoot;
                Vector3 fwd = worldDelta; fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.000001f)
                {
                    var targetRot = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                    yawTr.rotation = Quaternion.RotateTowards(
                        yawTr.rotation, targetRot, turnSpeedDegPerSec * Time.deltaTime);
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow)  || Input.GetKeyDown(KeyCode.A)) NudgeLeft();
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) NudgeRight();
        if (Input.GetKeyDown(KeyCode.UpArrow)    || Input.GetKeyDown(KeyCode.W)) NudgeForward();
        if (Input.GetKeyDown(KeyCode.DownArrow)  || Input.GetKeyDown(KeyCode.S)) NudgeBack();

        if (_agent && (cameraYaw || playerOrCameraRoot))
        {
            var yawTr = cameraYaw ? cameraYaw : playerOrCameraRoot;
            bool allowAutoRotate = !MouseRecentlyMoved();

            if (allowAutoRotate && (rotateTowardTargets || rotateTowardVelocity))
            {
                Vector3 forwardHint = Vector3.zero;

                if (rotateTowardTargets && _wantLookAt.HasValue && Time.time >= _agentResumeAt)
                    forwardHint = _wantLookAt.Value - yawTr.position;
                else if (rotateTowardVelocity && _agent.hasPath && _agent.velocity.sqrMagnitude > 0.0001f && Time.time >= _agentResumeAt)
                    forwardHint = _agent.velocity;

                forwardHint.y = 0f;
                if (forwardHint.sqrMagnitude > 0.0001f)
                {
                    var targetRot = Quaternion.LookRotation(forwardHint.normalized, Vector3.up);
                    yawTr.rotation = Quaternion.RotateTowards(
                        yawTr.rotation, targetRot, turnSpeedDegPerSec * Time.deltaTime);
                }

                if (_wantLookAt.HasValue && _agent.remainingDistance <= _agent.stoppingDistance + 0.01f)
                    _wantLookAt = null;
            }
        }
    }

    bool MouseRecentlyMoved()
    {
        float lastBlock = Mathf.Max(_lastMouseLookTime, _suppressAutoYawUntil);
        return (Time.time - lastBlock) < respectMouseLookSeconds;
    }

    bool TrySampleWithClearance(Vector3 desired, float clearance, out Vector3 result)
    {
        result = desired;
        if (!NavMesh.SamplePosition(desired, out var hit, 2.0f, NavMesh.AllAreas))
            return false;

        result = hit.position;
        return true;
    }

    // ===== Target buttons =====
    public void BuildTargetButtons()
    {
        if (targetsBar && targetButtonPrefab)
        {
            for (int i = targetsBar.childCount - 1; i >= 0; i--)
                Destroy(targetsBar.GetChild(i).gameObject);

            for (int i = 0; i < targets.Count; i++)
            {
                int idx = i;
                var btn = Instantiate(targetButtonPrefab, targetsBar);
                var label = btn.GetComponentInChildren<TMP_Text>();
                if (label)
                    label.text = labelTargetsByName && targets[idx] ? targets[idx].name : (idx + 1).ToString();
                btn.onClick.AddListener(() => SelectTarget(idx));
            }
            return;
        }

        for (int i = 0; i < manualTargetButtons.Count; i++)
        {
            int idx = i;
            var btn = manualTargetButtons[i];
            if (!btn) continue;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => SelectTarget(idx));

            var label = btn.GetComponentInChildren<TMP_Text>();
            if (label)
                label.text = (idx < targets.Count && targets[idx])
                    ? (labelTargetsByName ? targets[idx].name : (idx+1).ToString())
                    : $"T{i+1}";
        }
    }

    void RefreshTargetButtonLabels()
    {
        for (int i = 0; i < manualTargetButtons.Count; i++)
        {
            var btn = manualTargetButtons[i];
            if (!btn) continue;
            var label = btn.GetComponentInChildren<TMP_Text>();
            if (!label) continue;

            if (i < targets.Count && targets[i])
                label.text = labelTargetsByName ? targets[i].name : (i + 1).ToString();
            else
                label.text = $"T{i+1}";
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying)
            RefreshTargetButtonLabels();
    }
#endif

    // ===== helpers =====
    void RebuildLookups()
    {
        _byCode  = new Dictionary<string, RetailZoneHighlighter>(System.StringComparer.OrdinalIgnoreCase);
        _byJesta = new Dictionary<string, RetailZoneHighlighter>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var z in _zones)
        {
            if (!string.IsNullOrWhiteSpace(z.productCode)) _byCode[z.productCode.Trim()] = z;
            if (!string.IsNullOrWhiteSpace(z.jestaStyle))  _byJesta[z.jestaStyle.Trim()] = z;
        }
    }

    void Hook(TMP_Dropdown dd){ if (dd) dd.onValueChanged.AddListener(_=>ApplyFilters()); }
    void Unhook(TMP_Dropdown dd){ if (dd) dd.onValueChanged.RemoveAllListeners(); }

    void SetOptions(TMP_Dropdown dd, IEnumerable<string> values)
    {
        if (!dd) return;
        var list = new List<TMP_Dropdown.OptionData> { new TMP_Dropdown.OptionData("All") };
        list.AddRange(values.OrderBy(s => s).Select(v => new TMP_Dropdown.OptionData(v)));
        dd.ClearOptions(); dd.AddOptions(list); dd.value=0; dd.RefreshShownValue();
    }

    string GetChoice(TMP_Dropdown dd)
    {
        if (!dd || dd.value<=0 || dd.options.Count==0) return null;
        return dd.options[dd.value].text;
    }

    void SetDropdownToText(TMP_Dropdown dd, string text)
    {
        if (!dd || string.IsNullOrWhiteSpace(text)) return;
        var t = text.Trim();
        for (int i=0;i<dd.options.Count;i++)
            if (string.Equals(dd.options[i].text, t, System.StringComparison.OrdinalIgnoreCase))
            { dd.value=i; dd.RefreshShownValue(); return; }
    }

    void UpdateToggleVisual(Button b, bool on)
    {
        if (!b) return;
        var colors = b.colors;
        colors.normalColor     = on? _btnOn : _btnOff;
        colors.highlightedColor= on? _btnOn : _btnOff;
        b.colors = colors;
        var txt = b.GetComponentInChildren<TMP_Text>();
        if (txt) txt.alpha = on? 1f : .9f;
    }

    static bool EqualsCI(string a, string b)
    {
        if (string.IsNullOrWhiteSpace(a) && string.IsNullOrWhiteSpace(b)) return true;
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
        return string.Equals(a.Trim(), b.Trim(), System.StringComparison.OrdinalIgnoreCase);
    }

    // ===== Display Pane Toggle =====
    void ToggleDisplayPanes()
    {
        _displayOn = !_displayOn;
        foreach (var z in _zones) if (z) z.SetDisplayVisible(_displayOn);
        if (_displayOn) ApplyFilters(); // rebind textures if needed
    }
}