using UnityEngine;

/// <summary>
/// Moves an object (the boat) along a BezierPath and turns it to face the direction of travel.
/// Topics: Modeling (curve usage), Transformations (Quaternion.LookRotation + Slerp).
/// </summary>
public class PathFollower : MonoBehaviour
{
    [SerializeField] private BezierPath path;
    [SerializeField] private float speed = 3f;        // approx. units per second
    [SerializeField] private float turnSmoothness = 4f;
    [SerializeField] private float bobAmount = 0.08f; // small up/down motion on the waves

    private float t;
    private float pathLength = 1f;

    private void Start()
    {
        if (path == null) { enabled = false; return; }
        pathLength = Mathf.Max(path.ApproximateLength(), 0.01f);
        transform.position = path.GetPoint(0f);
    }

    private void Update()
    {
        // Advance t so that the boat moves roughly "speed" units per second.
        t += speed * Time.deltaTime / pathLength;

        Vector3 position = path.GetPoint(t);
        position.y += Mathf.Sin(Time.time * 2f) * bobAmount;
        transform.position = position;

        Vector3 direction = path.GetDirection(t);
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSmoothness * Time.deltaTime);
        }
    }
}
