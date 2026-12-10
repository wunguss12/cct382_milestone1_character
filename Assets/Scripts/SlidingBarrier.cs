using UnityEngine;

/// <summary>
/// Task 3 (dynamic obstacle avoidance) - a barrier that slides open and
/// closed on a timer. Add a NavMeshObstacle with Carve ticked to the same
/// object: while the barrier is stationary it carves a hole in the NavMesh,
/// so enemies must find another route; when it moves away the hole closes.
///
/// Put it in a doorway that has an alternative route, otherwise enemies
/// have no path at all while it is closed.
/// </summary>
public class SlidingBarrier : MonoBehaviour
{
    [Tooltip("How far the barrier slides from its starting position (world space).")]
    [SerializeField] private Vector3 slideOffset = new Vector3(3f, 0f, 0f);
    [SerializeField] private float speed = 2f;
    [Tooltip("Seconds it stays still at each end. Carving only happens while it is still.")]
    [SerializeField] private float holdTime = 4f;

    private Vector3 closedPosition;
    private Vector3 openPosition;
    private bool goingToOpen;
    private float holdTimer;

    private void Start()
    {
        closedPosition = transform.position;
        openPosition = closedPosition + slideOffset;
    }

    private void Update()
    {
        Vector3 target = goingToOpen ? openPosition : closedPosition;

        transform.position = Vector3.MoveTowards(
            transform.position, target, speed * Time.deltaTime
        );

        if ((transform.position - target).sqrMagnitude > 0.0001f)
            return;

        holdTimer += Time.deltaTime;

        if (holdTimer >= holdTime)
        {
            holdTimer = 0f;
            goingToOpen = !goingToOpen;
        }
    }
}
