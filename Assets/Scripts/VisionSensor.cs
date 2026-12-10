using UnityEngine;

/// <summary>
/// Task 2 (Detection) - answers one question: can this enemy see the target
/// right now?
///
/// Two checks, in order:
///   1. Is the target inside the vision cone? (distance + Vector3.Angle)
///   2. Is anything blocking the view? (Physics.Raycast to the target)
///
/// The ray aims at the middle of the target's collider, so a crouching
/// player (smaller collider) can hide behind waist-high cover that a
/// standing player cannot. The cone is drawn with gizmos so you can see
/// exactly what the enemy sees.
/// </summary>
public class VisionSensor : MonoBehaviour
{
    [Header("Vision Cone")]
    [SerializeField, Min(0.5f)] private float viewDistance = 12f;
    [SerializeField, Range(10f, 180f)] private float viewAngle = 90f;

    [Tooltip("Where the rays start. Leave empty to use this object's position raised by Eye Height.")]
    [SerializeField] private Transform eye;
    [SerializeField] private float eyeHeight = 1.6f;

    [Header("Line of Sight")]
    [Tooltip("Layers that can block the view or count as the target. Tick Default (walls) and Player. " +
             "Do NOT tick the enemy's own layer.")]
    [SerializeField] private LayerMask sightMask = ~0;

    public float ViewDistance => viewDistance;
    public float ViewAngle => viewAngle;

    /// <summary>Result of the most recent CanSee call.</summary>
    public bool CanCurrentlySee { get; private set; }

    /// <summary>Colour of the debug cone. EnemyStateIndicator changes it per state.</summary>
    public Color GizmoColor { get; set; } = new Color(0.3f, 1f, 0.3f, 1f);

    private Transform cachedTarget;
    private Collider targetCollider;
    private Vector3 lastTargetPoint;

    private Vector3 EyePosition =>
        eye != null ? eye.position : transform.position + Vector3.up * eyeHeight;

    public bool CanSee(Transform target)
    {
        CanCurrentlySee = Check(target);
        return CanCurrentlySee;
    }

    private bool Check(Transform target)
    {
        if (target == null)
            return false;

        if (target != cachedTarget)
        {
            cachedTarget = target;
            targetCollider = target.GetComponentInChildren<Collider>();
        }

        Vector3 origin = EyePosition;

        Vector3 point = targetCollider != null
            ? targetCollider.bounds.center
            : target.position + Vector3.up;

        lastTargetPoint = point;

        Vector3 toTarget = point - origin;
        float distance = toTarget.magnitude;

        // 1. Distance and angle (flattened so height differences don't matter).
        if (distance > viewDistance || distance < 0.01f)
            return false;

        Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);

        if (Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f)
            return false;

        // 2. Line of sight: the first thing the ray hits must be the target.
        if (Physics.Raycast(origin, toTarget / distance, out RaycastHit hit,
                            viewDistance, sightMask, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.transform.IsChildOf(target);
        }

        return false;
    }

    // Draws the cone in the Scene view (and the Game view with Gizmos on).
    private void OnDrawGizmos()
    {
        Vector3 origin = EyePosition;
        Gizmos.color = GizmoColor;

        float half = viewAngle * 0.5f;
        const int segments = 24;

        Vector3 previous = origin + Quaternion.AngleAxis(-half, Vector3.up)
                                    * transform.forward * viewDistance;

        Gizmos.DrawLine(origin, previous);

        for (int i = 1; i <= segments; i++)
        {
            float angle = -half + viewAngle * i / segments;

            Vector3 next = origin + Quaternion.AngleAxis(angle, Vector3.up)
                                    * transform.forward * viewDistance;

            Gizmos.DrawLine(previous, next);
            previous = next;
        }

        Gizmos.DrawLine(origin, previous);

        // A bright line to the target while it is seen.
        if (Application.isPlaying && CanCurrentlySee)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawLine(origin, lastTargetPoint);
        }
    }
}
