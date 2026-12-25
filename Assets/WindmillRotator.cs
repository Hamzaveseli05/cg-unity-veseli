using UnityEngine;

/// <summary>
/// Animates the windmill hierarchy:  Tower (parent) -> Head (child) -> Blades (grandchild).
/// The head turns left/right in the tower's local space, the blades spin in the head's local space.
/// Because the blades are a grandchild, their WORLD motion is the combination of both rotations.
/// Topic: Transformations (hierarchy, local vs world space, quaternions).
/// </summary>
public class WindmillRotator : MonoBehaviour
{
    [SerializeField] private Transform head;   // child of the tower
    [SerializeField] private Transform blades; // child of the head

    [Header("Blades")]
    [SerializeField] private float bladeSpeed = 90f; // degrees per second
    [Tooltip("Local axis the blades spin around. If they spin wrong after import, try (0,1,0) or (1,0,0).")]
    [SerializeField] private Vector3 bladeAxis = Vector3.forward;

    [Header("Head (turns into the wind)")]
    [SerializeField] private float headSwingAngle = 35f;
    [SerializeField] private float headSwingSpeed = 0.25f;

    [Header("Debug")]
    [SerializeField] private bool drawAxes = true;

    private Quaternion headStartRotation;

    private void Start()
    {
        if (head != null) headStartRotation = head.localRotation;
    }

    private void Update()
    {
        if (head != null)
        {
            // Slerp between two quaternions -> smooth back-and-forth turn of the head.
            float t = (Mathf.Sin(Time.time * headSwingSpeed) + 1f) * 0.5f; // 0..1
            Quaternion left = headStartRotation * Quaternion.Euler(0f, -headSwingAngle, 0f);
            Quaternion right = headStartRotation * Quaternion.Euler(0f, headSwingAngle, 0f);
            head.localRotation = Quaternion.Slerp(left, right, t);
        }

        if (blades != null)
        {
            // Multiplying quaternions adds a rotation. Order matters: rotation * step = rotate in LOCAL space.
            Quaternion step = Quaternion.AngleAxis(bladeSpeed * Time.deltaTime, bladeAxis);
            blades.localRotation = blades.localRotation * step;
        }
    }

    // Draws local axes in the Scene view so you can SHOW local vs world space in the presentation.
    private void OnDrawGizmos()
    {
        if (!drawAxes) return;
        DrawAxes(transform, 3f);
        if (head != null) DrawAxes(head, 2f);
        if (blades != null) DrawAxes(blades, 1.5f);
    }

    private static void DrawAxes(Transform t, float length)
    {
        Gizmos.color = Color.red;   Gizmos.DrawLine(t.position, t.position + t.right * length);
        Gizmos.color = Color.green; Gizmos.DrawLine(t.position, t.position + t.up * length);
        Gizmos.color = Color.blue;  Gizmos.DrawLine(t.position, t.position + t.forward * length);
    }
}
