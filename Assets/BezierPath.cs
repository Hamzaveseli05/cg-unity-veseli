using UnityEngine;

/// <summary>
/// A path made of cubic Bezier curves, evaluated with our own De Casteljau algorithm.
/// Control points are the CHILD objects of this GameObject, in order:
///   anchor, handle, handle, anchor, handle, handle, anchor ...
/// For a closed loop the number of children must be a multiple of 3 (e.g. 12 = 4 curves).
/// Topic: Modeling (curves / splines).
/// </summary>
public class BezierPath : MonoBehaviour
{
    [SerializeField] private bool closedLoop = true;
    [SerializeField, Range(4, 64)] private int gizmoSamplesPerSegment = 24;

    public int SegmentCount
    {
        get
        {
            int n = transform.childCount;
            if (n < 4) return 0;
            return closedLoop ? n / 3 : (n - 1) / 3;
        }
    }

    private Vector3 ControlPoint(int index)
    {
        int n = transform.childCount;
        if (closedLoop) index %= n; // the last curve wraps back to the first point
        return transform.GetChild(index).position;
    }

    /// <summary>
    /// De Casteljau: repeatedly linear-interpolate between the points until one point is left.
    /// 4 points -> 3 -> 2 -> 1 point on the curve.
    /// </summary>
    public static Vector3 DeCasteljau(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        Vector3 a = Vector3.LerpUnclamped(p0, p1, t);
        Vector3 b = Vector3.LerpUnclamped(p1, p2, t);
        Vector3 c = Vector3.LerpUnclamped(p2, p3, t);

        Vector3 d = Vector3.LerpUnclamped(a, b, t);
        Vector3 e = Vector3.LerpUnclamped(b, c, t);

        return Vector3.LerpUnclamped(d, e, t);
    }

    /// <summary>Point on the whole path. t goes from 0 (start) to 1 (end).</summary>
    public Vector3 GetPoint(float t)
    {
        int segments = SegmentCount;
        if (segments == 0) return transform.position;

        t = closedLoop ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t);
        float scaled = t * segments;
        int segment = Mathf.Min(Mathf.FloorToInt(scaled), segments - 1);
        float localT = scaled - segment;

        int i = segment * 3;
        return DeCasteljau(ControlPoint(i), ControlPoint(i + 1), ControlPoint(i + 2), ControlPoint(i + 3), localT);
    }

    /// <summary>Direction of travel (tangent) at t, from two nearby points.</summary>
    public Vector3 GetDirection(float t)
    {
        const float epsilon = 0.001f;
        float a = closedLoop ? t - epsilon : Mathf.Clamp01(t - epsilon);
        float b = closedLoop ? t + epsilon : Mathf.Clamp01(t + epsilon);
        return (GetPoint(b) - GetPoint(a)).normalized;
    }

    /// <summary>Approximate length by adding up many short straight lines.</summary>
    public float ApproximateLength(int samples = 200)
    {
        float length = 0f;
        Vector3 previous = GetPoint(0f);
        for (int s = 1; s <= samples; s++)
        {
            Vector3 point = GetPoint((float)s / samples);
            length += Vector3.Distance(previous, point);
            previous = point;
        }
        return length;
    }

    private void OnDrawGizmos()
    {
        int segments = SegmentCount;
        if (segments == 0) return;

        // Curve in yellow
        Gizmos.color = Color.yellow;
        int samples = segments * gizmoSamplesPerSegment;
        Vector3 previous = GetPoint(0f);
        for (int s = 1; s <= samples; s++)
        {
            Vector3 point = GetPoint((float)s / samples);
            Gizmos.DrawLine(previous, point);
            previous = point;
        }

        // Handles (control polygon) in grey
        Gizmos.color = Color.gray;
        for (int seg = 0; seg < segments; seg++)
        {
            int i = seg * 3;
            Gizmos.DrawLine(ControlPoint(i), ControlPoint(i + 1));
            Gizmos.DrawLine(ControlPoint(i + 2), ControlPoint(i + 3));
        }
    }
}
