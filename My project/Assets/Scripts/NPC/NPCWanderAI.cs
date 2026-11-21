using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NPCWanderAI : MonoBehaviour
{
    public enum NPCState
    {
        Idle,
        Walk
    }

    [Header("State Info")]
    [SerializeField] private NPCState currentState = NPCState.Idle;

    [Header("Movement Settings")]
    [SerializeField] private float walkRadius = 10f;
    [SerializeField] private float walkSpeed = 2.0f;
    [SerializeField] private float rotationSpeed = 8.0f;
    [SerializeField] private float stoppingTolerance = 0.25f;

    [Header("Idle Timer Settings")]
    [SerializeField] private float minIdleTime = 2f;
    [SerializeField] private float maxIdleTime = 5f;

    [Header("Animator Setup")]
    [SerializeField] private Animator animator;
    [SerializeField] private string walkBoolParam = "IsWalking";

    private int walkBoolHash;
    private NavMeshAgent agent;
    private float idleTimer;
    private float currentIdleDuration;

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
        switch (currentState)
        {
            case NPCState.Idle:
                UpdateIdleState();
                break;

            case NPCState.Walk:
                UpdateWalkState();
                break;
        }
    }

    private void EnterIdleState()
    {
        currentState = NPCState.Idle;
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
    }
}