using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Task 1 (NavMesh) - the simplest possible AI: every frame, tell the agent
/// to walk to the player. Use it ONLY to prove your baked NavMesh works,
/// then remove it when you add EnemyAI.
///
/// Calling SetDestination every frame is wasteful (it recalculates a path
/// each time). EnemyAI only repaths a few times per second - a good thing
/// to compare in the Profiler later.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class SimpleChase : MonoBehaviour
{
    [Tooltip("Leave empty to find the object tagged Player.")]
    [SerializeField] private Transform target;

    private NavMeshAgent agent;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (target == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");

            if (found != null)
                target = found.transform;
        }
    }

    private void Update()
    {
        if (target != null)
            agent.SetDestination(target.position);
    }
}
