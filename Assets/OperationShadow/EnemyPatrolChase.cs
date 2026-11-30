using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class EnemyPatrolChase : MonoBehaviour
{
    public enum BehaviourState { Patrol, Detection, Chase, ReturnToPatrol }
    public const float DetectionRadius = 6f;
    public const float LoseRadius = 9f;
    public const float PatrolSpeed = 2f;
    public const float ChaseSpeed = 3.5f;

    public Transform target;
    public Transform[] waypoints;
    public Animator animator;
    public LayerMask obstructionMask = 1 << 8;
    public BehaviourState State { get; private set; }
    public bool CanCapture { get; private set; }

    private NavMeshAgent agent;
    private int waypoint;
    private float detectedAt, nextRepath;

    private void Awake() => agent = GetComponent<NavMeshAgent>();
    private void OnEnable() => SetPatrolDestination();

    private void OnDisable()
    {
        CanCapture = false;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        if (animator != null) animator.SetFloat("Speed", 0);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (!agent.isOnNavMesh || target == null || waypoints == null || waypoints.Length == 0) return;
        Vector3 offset = target.position - transform.position;
        float distance = offset.magnitude;
        bool visible = !Physics.Linecast(transform.position + Vector3.up, target.position + Vector3.up,
            obstructionMask, QueryTriggerInteraction.Ignore);
        bool acquired = visible && distance <= DetectionRadius;
        CanCapture = State == BehaviourState.Chase && visible && distance <= .9f;

        switch (State)
        {
            case BehaviourState.Patrol:
            case BehaviourState.ReturnToPatrol:
                if (acquired)
                {
                    ChangeState(BehaviourState.Detection);
                    detectedAt = Time.time;
                    agent.isStopped = true;
                }
                else if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + .15f)
                {
                    ChangeState(BehaviourState.Patrol);
                    waypoint = (waypoint + 1) % waypoints.Length;
                    SetPatrolDestination();
                }
                break;

            case BehaviourState.Detection:
                if (!acquired) ReturnToPatrol();
                else if (Time.time - detectedAt >= .35f)
                {
                    ChangeState(BehaviourState.Chase);
                    agent.speed = ChaseSpeed;
                    agent.isStopped = false;
                    nextRepath = 0;
                    ChaseTarget();
                }
                break;

            case BehaviourState.Chase:
                // Keep routing around cover after acquisition until the player leaves the lose radius.
                if (distance > LoseRadius) ReturnToPatrol();
                else ChaseTarget();
                break;
        }

        if (animator != null)
            animator.SetFloat("Speed", Mathf.Clamp(agent.velocity.magnitude / PatrolSpeed, 0f, 2f), .12f, Time.deltaTime);
    }

    private void ChaseTarget()
    {
        if (Time.time < nextRepath) return;
        nextRepath = Time.time + .15f;
        if (NavMesh.SamplePosition(target.position, out var hit, 1.25f, agent.areaMask))
            agent.SetDestination(hit.position);
    }

    private void ReturnToPatrol()
    {
        ChangeState(BehaviourState.ReturnToPatrol);
        SetPatrolDestination();
    }

    private void SetPatrolDestination()
    {
        if (agent == null || !agent.isOnNavMesh || waypoints == null || waypoints.Length == 0) return;
        agent.isStopped = false;
        agent.speed = PatrolSpeed;
        agent.SetDestination(waypoints[waypoint].position);
    }

    private void ChangeState(BehaviourState next)
    {
        if (State == next) return;
        Debug.Log($"Sentinel AI: {State} -> {next}", this);
        State = next;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, DetectionRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, LoseRadius);
    }
}
