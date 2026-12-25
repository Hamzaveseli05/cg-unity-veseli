using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person camera written by hand with vectors (no Cinemachine).
/// - Hold RIGHT mouse button to orbit around the player.
/// - Mouse wheel changes the Field of View (zoom).
/// - Press V to switch between PERSPECTIVE and ORTHOGRAPHIC (top-down map view).
/// Topics: Transformations (look-at with dot/cross product, projection switch, quaternions).
/// </summary>
[RequireComponent(typeof(Camera))]
public class FollowCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);

    [Header("Third-person view (perspective)")]
    [SerializeField] private float distance = 6f;
    [SerializeField] private float height = 2.5f;
    [SerializeField] private float followSmoothness = 6f;
    [SerializeField] private float rotateSmoothness = 8f;
    [SerializeField] private float orbitSpeed = 0.2f;
    [SerializeField] private float minFov = 35f;
    [SerializeField] private float maxFov = 75f;

    [Header("Top-down view (orthographic)")]
    [SerializeField] private float orthographicSize = 25f;
    [SerializeField] private float topViewHeight = 60f;

    private Camera cam;
    private float yaw;          // orbit angle around the player (degrees)
    private bool topView;

    public bool IsTopView => topView;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (target != null) yaw = target.eulerAngles.y;
    }

    private void LateUpdate() // LateUpdate runs after the player has moved this frame
    {
        if (target == null) return;
        HandleInput();

        Vector3 focusPoint = target.position + targetOffset;
        float t = 1f - Mathf.Exp(-followSmoothness * Time.deltaTime); // frame-rate independent smoothing

        if (topView)
        {
            Vector3 topPosition = new Vector3(focusPoint.x, topViewHeight, focusPoint.z);
            transform.position = Vector3.Lerp(transform.position, topPosition, t);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f); // look straight down
            return;
        }

        // Desired camera position: behind the player, rotated by "yaw" around the up axis.
        Vector3 back = Quaternion.AngleAxis(yaw, Vector3.up) * Vector3.back;
        Vector3 desiredPosition = focusPoint + back * distance + Vector3.up * height;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, t);

        transform.rotation = ManualLookAt(focusPoint);
    }

    /// <summary>
    /// Builds the camera orientation from vectors instead of Transform.LookAt.
    /// forward = direction to target, right = up x forward, up = forward x right.
    /// </summary>
    private Quaternion ManualLookAt(Vector3 focusPoint)
    {
        Vector3 forward = (focusPoint - transform.position).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized; // cross product -> perpendicular vector
        Vector3 up = Vector3.Cross(forward, right);
        Quaternion lookRotation = Quaternion.LookRotation(forward, up);

        // Dot product = cos(angle) between where we look now and where we should look.
        // 1 means already aligned. If we are far off (e.g. after switching views) snap faster.
        float alignment = Vector3.Dot(transform.forward, forward);
        float speed = alignment < 0.5f ? rotateSmoothness * 4f : rotateSmoothness;

        return Quaternion.Slerp(transform.rotation, lookRotation, speed * Time.deltaTime);
    }

    private void HandleInput()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb != null && kb.vKey.wasPressedThisFrame)
            ToggleProjection();

        if (mouse == null || topView) return;

        if (mouse.rightButton.isPressed)
            yaw += mouse.delta.ReadValue().x * orbitSpeed;

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
            cam.fieldOfView = Mathf.Clamp(cam.fieldOfView - Mathf.Sign(scroll) * 3f, minFov, maxFov);
    }

    /// <summary>Switches the projection matrix between perspective and orthographic at runtime.</summary>
    public void ToggleProjection()
    {
        topView = !topView;
        cam.orthographic = topView;
        if (topView) cam.orthographicSize = orthographicSize;
    }
}
