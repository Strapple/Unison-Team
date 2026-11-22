using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NPCWanderAI : MonoBehaviour
{
    public enum NPCState
    {
        Idle,
        Walk,
        Flee
    }

    [Header("State Info")]
    [SerializeField] private NPCState currentState = NPCState.Idle;

    [Header("Movement Settings")]
    [SerializeField] private float walkRadius;
    [SerializeField] private float walkSpeed;
    [SerializeField] private float rotationSpeed;
    [SerializeField] private float stoppingTolerance;

    [Header("Truck Avoidance (Tanpa Collider)")]
    [SerializeField] private string truckTag = "Truck";
    [SerializeField] private float avoidRadius;
    [SerializeField] private float fleeDistance;
    [SerializeField] private float fleeSpeed;

    [Header("Idle Timer Settings")]
    [SerializeField] private float minIdleTime;
    [SerializeField] private float maxIdleTime;

    [Header("Animator Setup")]
    [SerializeField] private Animator animator;
    [SerializeField] private string walkBoolParam = "IsWalking";

    private int walkBoolHash;
    private NavMeshAgent agent;
    private float idleTimer;
    private float currentIdleDuration;

    private float checkTruckTimer;
    private const float CHECK_INTERVAL = 0.15f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = walkSpeed;
        agent.angularSpeed = rotationSpeed * 60f;

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        walkBoolHash = Animator.StringToHash(walkBoolParam);
    }

    private void Start()
    {
        EnterIdleState();
    }

    private void Update()
    {
        // Cek keberadaan truk secara berkala
        checkTruckTimer += Time.deltaTime;
        if (checkTruckTimer >= CHECK_INTERVAL)
        {
            checkTruckTimer = 0f;
            CheckForNearbyTruck();
        }

        switch (currentState)
        {
            case NPCState.Idle:
                UpdateIdleState();
                break;

            case NPCState.Walk:
                UpdateWalkState();
                break;

            case NPCState.Flee:
                UpdateFleeState();
                break;
        }
    }

    private void CheckForNearbyTruck()
    {
        GameObject[] trucks = GameObject.FindGameObjectsWithTag(truckTag);
        Transform closestTruck = null;
        float closestSqrDist = avoidRadius * avoidRadius;

        foreach (GameObject truck in trucks)
        {
            if (!truck.activeInHierarchy) continue;

            float sqrDist = (truck.transform.position - transform.position).sqrMagnitude;
            if (sqrDist < closestSqrDist)
            {
                closestSqrDist = sqrDist;
                closestTruck = truck.transform;
            }
        }

        if (closestTruck != null)
        {
            EnterFleeState(closestTruck.position);
        }
    }

    private void EnterFleeState(Vector3 threatPosition)
    {
        Vector3 fleeDir = (transform.position - threatPosition);
        fleeDir.y = 0f;

        if (fleeDir.sqrMagnitude < 0.001f)
        {
            fleeDir = Random.insideUnitSphere;
            fleeDir.y = 0f;
        }
        fleeDir.Normalize();

        float randomAngle = Random.Range(-35f, 35f);
        fleeDir = Quaternion.Euler(0f, randomAngle, 0f) * fleeDir;

        Vector3 targetFleePos = transform.position + fleeDir * fleeDistance;

        if (NavMesh.SamplePosition(targetFleePos, out NavMeshHit hit, fleeDistance, NavMesh.AllAreas))
        {
            currentState = NPCState.Flee;
            agent.speed = fleeSpeed;
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            SetWalkAnimation(true);
        }
    }

    private void UpdateFleeState()
    {
        bool isActuallyMoving = agent.velocity.sqrMagnitude > 0.05f;
        SetWalkAnimation(isActuallyMoving);

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + stoppingTolerance)
        {
            if (!agent.hasPath || agent.velocity.sqrMagnitude < 0.01f)
            {
                agent.speed = walkSpeed;
                EnterIdleState();
            }
        }
    }

    private void EnterIdleState()
    {
        currentState = NPCState.Idle;
        agent.speed = walkSpeed;
        agent.isStopped = true;
        agent.ResetPath();

        SetWalkAnimation(false);

        idleTimer = 0f;
        currentIdleDuration = Random.Range(minIdleTime, maxIdleTime);
    }

    private void UpdateIdleState()
    {
        idleTimer += Time.deltaTime;
        if (idleTimer >= currentIdleDuration)
        {
            EnterWalkState();
        }
    }

    private void EnterWalkState()
    {
        if (TryGetRandomNavMeshPoint(transform.position, walkRadius, out Vector3 targetPos))
        {
            currentState = NPCState.Walk;
            agent.speed = walkSpeed;
            agent.isStopped = false;
            agent.SetDestination(targetPos);

            SetWalkAnimation(true);
        }
        else
        {
            EnterIdleState();
        }
    }

    private void UpdateWalkState()
    {
        bool isActuallyMoving = agent.velocity.sqrMagnitude > 0.05f;
        SetWalkAnimation(isActuallyMoving);

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + stoppingTolerance)
        {
            if (!agent.hasPath || agent.velocity.sqrMagnitude < 0.01f)
            {
                EnterIdleState();
            }
        }
    }

    private void SetWalkAnimation(bool isWalking)
    {
        if (animator != null)
        {
            animator.SetBool(walkBoolHash, isWalking);
        }
    }

    private bool TryGetRandomNavMeshPoint(Vector3 origin, float radius, out Vector3 result)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 randomDirection = Random.insideUnitSphere * radius + origin;

            if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, radius, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
        }

        result = origin;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.9f, 0.6f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, walkRadius);

        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, avoidRadius);
    }
}