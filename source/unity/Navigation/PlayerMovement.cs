using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Camera & Look")]
    public Transform cameraTransform;
    public Transform yawPivot;
    public float cameraHeight = 1.65f;
    public bool holdRightMouseForLook = true;
    public float lookSensitivity = 120f;
    public float minPitch = -80f;
    public float maxPitch = 80f;

    [Header("Movement")]
    public float manualSpeed = 2f;

    [Header("NavMesh Tuning")]
    public float navSampleRadius = 18f;
    public float raycastDownFrom = 50f;
    public float raycastDownDist = 200f;

    [Header("Debug")]
    public bool debugNav = true;

    private NavMeshAgent agent;
    private bool isNavigating = false;
    private float pitch = 0f;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (yawPivot == null) yawPivot = transform;

        agent.enabled = true;
        if (NavMesh.SamplePosition(transform.position, out var hit, navSampleRadius, NavMesh.AllAreas))
            agent.Warp(hit.position);
    }

    void Start()
    {
        if (cameraTransform != null)
        {
            var lp = cameraTransform.localPosition; lp.y = cameraHeight; cameraTransform.localPosition = lp;
            var e = cameraTransform.localEulerAngles; pitch = (e.x > 180f) ? e.x - 360f : e.x;
        }
    }

    void Update()
    {
        if (isNavigating && agent.enabled && agent.isOnNavMesh && !agent.pathPending)
        {
            if (agent.remainingDistance <= agent.stoppingDistance)
            {
                agent.isStopped = true;
                agent.ResetPath();
                agent.enabled = false;
                isNavigating = false;
            }
        }

        if (!isNavigating && !agent.enabled)
        {
            float h = Input.GetAxis("Horizontal");
            float v = Input.GetAxis("Vertical");
            Vector3 input = new(h, 0f, v);
            if (input.sqrMagnitude > 0.0001f)
            {
                Vector3 fwd = cameraTransform ? Vector3.Scale(cameraTransform.forward, new Vector3(1, 0, 1)).normalized : transform.forward;
                Vector3 right = cameraTransform ? Vector3.Scale(cameraTransform.right, new Vector3(1, 0, 1)).normalized : transform.right;
                Vector3 move = (fwd * input.z + right * input.x).normalized;
                transform.position += move * manualSpeed * Time.deltaTime;
            }
        }

        HandleMouseLook();

        if (cameraTransform)
        {
            var lp = cameraTransform.localPosition; lp.y = cameraHeight; cameraTransform.localPosition = lp;
        }
    }

    void LateUpdate()
    {
        if (holdRightMouseForLook && !Input.GetMouseButton(1))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void HandleMouseLook()
    {
        bool allowLook = !holdRightMouseForLook || Input.GetMouseButton(1);
        if (!allowLook || !cameraTransform) return;

        float mx = Input.GetAxis("Mouse X");
        float my = Input.GetAxis("Mouse Y");

        (yawPivot ?? transform).Rotate(0f, mx * lookSensitivity * Time.deltaTime, 0f, Space.Self);
        pitch -= my * lookSensitivity * Time.deltaTime;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        cameraTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);

        if (holdRightMouseForLook)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    // Public API called by RetailDataManager / UI
    public void MoveTo(Vector3 destination)
    {
        if (!agent) return;
        if (!agent.enabled) agent.enabled = true;

        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out var startHit, navSampleRadius, NavMesh.AllAreas))
                agent.Warp(startHit.position);
            else
                return;
        }

        Vector3 projected = destination;
        if (Physics.Raycast(destination + Vector3.up * raycastDownFrom, Vector3.down, out var hit, raycastDownDist))
            projected = hit.point;

        if (NavMesh.SamplePosition(projected, out var navHit, navSampleRadius, NavMesh.AllAreas))
        {
            agent.isStopped = false;
            agent.SetDestination(navHit.position);
            isNavigating = true;
            return;
        }

        var path = new NavMeshPath();
        if (agent.CalculatePath(destination, path) && path.corners.Length > 0)
        {
            agent.isStopped = false;
            agent.SetDestination(path.corners[^1]);
            isNavigating = true;
        }
    }

    // Nudge in local space (used by arrow buttons)
    public void MoveRelative(Vector3 direction)
    {
        if (!isNavigating && agent && !agent.enabled)
            transform.Translate(direction, Space.Self);
    }
}