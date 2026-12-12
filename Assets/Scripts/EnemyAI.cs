using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// Task 2 (AI architecture) - an enum-based finite state machine.
///
///   Patrol      walk between waypoints, pausing at each one
///   Alert       spotted the player: stop and stare (the player's chance to react)
///   Investigate go to where the player was last seen and look around
///   Chase       run at the player, repathing a few times per second
///   Attack      stand in range and hit on a cooldown
///   Defeated    stopped for good
///
/// Each state has one Update method and one entry in SetState, so the
/// rules for each behaviour live in one place. Other scripts (indicator,
/// sounds) listen to StateChanged and never touch this logic.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(VisionSensor))]
public class EnemyAI : MonoBehaviour
{
    public enum State { Patrol, Alert, Investigate, Chase, Attack, Defeated }

    [Header("References")]
    [Tooltip("Leave empty to find the object tagged Player.")]
    [SerializeField] private Transform player;
    [Tooltip("Empty GameObjects the enemy walks between, in order, then loops.")]
    [SerializeField] private Transform[] waypoints;

    [Header("Speeds")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float investigateSpeed = 3f;
    [SerializeField] private float chaseSpeed = 4.5f;
    [SerializeField] private float turnSpeed = 240f;

    [Header("Patrol")]
    [SerializeField] private float waypointWaitTime = 1.5f;

    [Header("Alert")]
    [Tooltip("Seconds spent staring at the player before the chase starts.")]
    [SerializeField] private float alertDuration = 1f;

    [Header("Investigate")]
    [SerializeField] private float investigateDuration = 4f;
    [SerializeField] private float lookAroundSpeed = 90f;

    [Header("Chase")]
    [Tooltip("Seconds without seeing the player before giving up and investigating.")]
    [SerializeField] private float loseSightTime = 3f;
    [Tooltip("How often the path is recalculated. Lower = smarter but more expensive.")]
    [SerializeField] private float repathInterval = 0.2f;

    [Header("Attack")]
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackDamage = 40f;
    [SerializeField] private float attackCooldown = 1f;

    [Header("Player Health (the same assets the HUD uses)")]
    [SerializeField] private FloatVariableSO playerHealth;
    [SerializeField] private GameEventSO onPlayerHealthChanged;

    [Header("Off-Mesh Links (jumping gaps)")]
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField] private float jumpSpeed = 4f;

    [Header("Inspector Reactions")]
    public UnityEvent onAttack;

    /// <summary>Raised every time the state changes.</summary>
    public event Action<State> StateChanged;

    public State CurrentState => state;

    private NavMeshAgent agent;
    private VisionSensor sensor;

    private State state;
    private Vector3 lastKnownPosition;
    private float timer;              // shared by Patrol wait, Alert, Investigate and Attack
    private float lostSightTimer;
    private float repathTimer;
    private int waypointIndex;
    private bool hasArrived;
    private bool traversingLink;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        sensor = GetComponent<VisionSensor>();

        // We animate the jump across gaps ourselves (see TraverseLink).
        agent.autoTraverseOffMeshLink = false;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");

            if (found != null)
                player = found.transform;
        }

        if (player == null)
        {
            Debug.LogError("EnemyAI could not find the player. Tag the Player object 'Player'.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        SetState(State.Patrol);
    }

    private void Update()
    {
        if (state == State.Defeated || traversingLink)
            return;

        if (agent.isOnOffMeshLink)
        {
            StartCoroutine(TraverseLink());
            return;
        }

        bool seesPlayer = sensor.CanSee(player);

        switch (state)
        {
            case State.Patrol:      UpdatePatrol(seesPlayer);      break;
            case State.Alert:       UpdateAlert(seesPlayer);       break;
            case State.Investigate: UpdateInvestigate(seesPlayer); break;
            case State.Chase:       UpdateChase(seesPlayer);       break;
            case State.Attack:      UpdateAttack(seesPlayer);      break;
        }
    }

    // ---------------------------------------------------------------
    // State entry: everything that happens ONCE when a state begins.
    // ---------------------------------------------------------------
    private void SetState(State newState)
    {
        state = newState;
        timer = 0f;
        agent.isStopped = false;

        switch (newState)
        {
            case State.Patrol:
                agent.speed = patrolSpeed;
                GoToWaypoint();
                break;

            case State.Alert:
                agent.isStopped = true;
                break;

            case State.Investigate:
                agent.speed = investigateSpeed;
                hasArrived = false;
                agent.SetDestination(lastKnownPosition);
                break;

            case State.Chase:
                agent.speed = chaseSpeed;
                lostSightTimer = 0f;
                repathTimer = 0f;
                break;

            case State.Attack:
                agent.isStopped = true;
                timer = attackCooldown * 0.5f;   // short wind-up before the first hit
                break;

            case State.Defeated:
                agent.isStopped = true;
                agent.enabled = false;
                break;
        }

        StateChanged?.Invoke(newState);
    }

    // ---------------------------------------------------------------
    // State updates: what happens EVERY FRAME while in that state.
    // ---------------------------------------------------------------
    private void UpdatePatrol(bool seesPlayer)
    {
        if (seesPlayer)
        {
            lastKnownPosition = player.position;
            SetState(State.Alert);
            return;
        }

        if (waypoints == null || waypoints.Length == 0 || !ReachedDestination())
            return;

        timer += Time.deltaTime;

        if (timer >= waypointWaitTime)
        {
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
            GoToWaypoint();
        }
    }

    private void UpdateAlert(bool seesPlayer)
    {
        FaceTarget(player.position);

        if (!seesPlayer)
        {
            SetState(State.Investigate);
            return;
        }

        lastKnownPosition = player.position;
        timer += Time.deltaTime;

        if (timer >= alertDuration)
            SetState(State.Chase);
    }

    private void UpdateInvestigate(bool seesPlayer)
    {
        if (seesPlayer)
        {
            lastKnownPosition = player.position;
            SetState(State.Alert);
            return;
        }

        if (!hasArrived)
        {
            hasArrived = ReachedDestination();
            return;
        }

        // Look around at the spot, then give up.
        transform.Rotate(0f, lookAroundSpeed * Time.deltaTime, 0f);
        timer += Time.deltaTime;

        if (timer >= investigateDuration)
            SetState(State.Patrol);
    }

    private void UpdateChase(bool seesPlayer)
    {
        if (seesPlayer)
        {
            lastKnownPosition = player.position;
            lostSightTimer = 0f;

            if (FlatDistanceTo(player.position) <= attackRange)
            {
                SetState(State.Attack);
                return;
            }
        }
        else
        {
            lostSightTimer += Time.deltaTime;

            if (lostSightTimer >= loseSightTime)
            {
                SetState(State.Investigate);
                return;
            }
        }

        // Repath a few times per second instead of every frame.
        repathTimer -= Time.deltaTime;

        if (repathTimer <= 0f)
        {
            agent.SetDestination(lastKnownPosition);
            repathTimer = repathInterval;
        }
    }

    private void UpdateAttack(bool seesPlayer)
    {
        FaceTarget(player.position);

        if (!seesPlayer || FlatDistanceTo(player.position) > attackRange + 0.5f)
        {
            SetState(State.Chase);
            return;
        }

        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            DealDamage();
            timer = attackCooldown;
        }
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------
    private void GoToWaypoint()
    {
        timer = 0f;

        if (waypoints != null && waypoints.Length > 0 && waypoints[waypointIndex] != null)
            agent.SetDestination(waypoints[waypointIndex].position);
    }

    private bool ReachedDestination()
    {
        return !agent.pathPending
               && agent.remainingDistance <= agent.stoppingDistance + 0.2f;
    }

    private float FlatDistanceTo(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    private void FaceTarget(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.LookRotation(direction),
            turnSpeed * Time.deltaTime
        );
    }

    private void DealDamage()
    {
        if (playerHealth != null)
            playerHealth.value = Mathf.Max(0f, playerHealth.value - attackDamage);

        onPlayerHealthChanged?.Raise();
        onAttack?.Invoke();
    }

    // Jumps across a NavMesh Link in an arc instead of sliding along it.
    private IEnumerator TraverseLink()
    {
        traversingLink = true;

        OffMeshLinkData link = agent.currentOffMeshLinkData;
        Vector3 start = transform.position;
        Vector3 end = link.endPos + Vector3.up * agent.baseOffset;
        float duration = Mathf.Max(0.1f, Vector3.Distance(start, end) / jumpSpeed);

        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            Vector3 position = Vector3.Lerp(start, end, t);
            position.y += Mathf.Sin(t * Mathf.PI) * jumpHeight;
            transform.position = position;
            yield return null;
        }

        transform.position = end;

        if (agent.enabled)
            agent.CompleteOffMeshLink();

        traversingLink = false;
    }

    // ---------------------------------------------------------------
    // Hooks for other scripts (wire these in the Inspector)
    // ---------------------------------------------------------------

    /// <summary>Wire to TargetDummy's On Hit: being punched makes the enemy aware of the player.</summary>
    public void NotifyHit()
    {
        if (state == State.Defeated || state == State.Chase || state == State.Attack)
            return;

        lastKnownPosition = player.position;
        SetState(State.Chase);
    }

    /// <summary>Wire to TargetDummy's On Defeated.</summary>
    public void Defeat()
    {
        if (state != State.Defeated)
            SetState(State.Defeated);
    }

    // Shows the patrol route when the enemy is selected.
    private void OnDrawGizmosSelected()
    {
        if (waypoints == null)
            return;

        Gizmos.color = Color.cyan;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
                continue;

            Gizmos.DrawSphere(waypoints[i].position, 0.25f);

            Transform next = waypoints[(i + 1) % waypoints.Length];

            if (next != null)
                Gizmos.DrawLine(waypoints[i].position, next.position);
        }
    }
}
