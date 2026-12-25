using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Left-click shoots a ray from the camera through the mouse position (Physics.Raycast).
/// - Crystal   -> collect it
/// - Rigidbody -> push it (crates, barrels)
/// Topic: Rendering (ray casting for picking).
/// </summary>
public class RaycastPicker : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private Transform player;
    [SerializeField] private float maxPickDistance = 7f; // must be close to the object
    [SerializeField] private float pushForce = 6f;
    [SerializeField] private LayerMask pickMask = ~0;    // everything by default

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        // Ray from the camera through the pixel under the mouse.
        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());

        // QueryTriggerInteraction.Collide -> also hit trigger colliders (the crystals use triggers).
        if (!Physics.Raycast(ray, out RaycastHit hit, 200f, pickMask, QueryTriggerInteraction.Collide))
            return;

        if (player != null && Vector3.Distance(player.position, hit.point) > maxPickDistance)
        {
            if (GameManager.Instance != null) GameManager.Instance.ShowMessage("Too far away - walk closer!", 1.5f);
            return;
        }

        if (hit.collider.TryGetComponent(out Crystal crystal))
        {
            crystal.Collect();
            return;
        }

        if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
            hit.rigidbody.AddForceAtPosition(ray.direction * pushForce, hit.point, ForceMode.Impulse);
    }
}
