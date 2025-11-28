using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyMovement : MonoBehaviour
{
    [Header("Movement Properties")]
    public float moveSpeed = 2f; 
    public float rotationSpeed = 0.8f; 

    [Header("Patrol Settings")]
    public float patrolRadius = 10f;
    public float idleDuration = 2f;

    public NavMeshAgent NavMeshAgent { get; private set; }
    private Animator animator;

    private Vector3 _currentPatrolPoint;
    private float _idleAtPatrolPointTimer;

    public bool canMove = true;
    public bool canRotate = true; 

    void Awake()
    {
        NavMeshAgent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        if (NavMeshAgent == null)
        {
            // Debug.LogError("NavMeshAgent not found!", this);
            enabled = false;
        }

        NavMeshAgent.speed = moveSpeed;
    }

    void Start()
    {
        SetNewPatrolPoint();
    }

    void LateUpdate()
    {
        if (animator != null)
        {
            float speedPercent = NavMeshAgent.velocity.magnitude / moveSpeed;
            animator.SetFloat("Speed", speedPercent, 0.1f, Time.deltaTime);
        }

    }


    public void HandlePatrolling()
    {
        if (!canMove) return;

        if (!NavMeshAgent.hasPath || NavMeshAgent.remainingDistance <= NavMeshAgent.stoppingDistance)
        {
            _idleAtPatrolPointTimer += Time.deltaTime;

            if (_idleAtPatrolPointTimer >= idleDuration)
            {
                SetNewPatrolPoint();
                _idleAtPatrolPointTimer = 0f;
            }
        }
    }


    public void HandleChasing(Vector3 targetPosition)
    {
        if (!canMove) return;

        NavMeshAgent.isStopped = false;
        NavMeshAgent.SetDestination(targetPosition);
    }

    public void StopMovement()
    {
        canMove = false;
        canRotate = false;
        NavMeshAgent.isStopped = true; 
    }

    public void ResumeMovement()
    {
        canMove = true;
        canRotate = true;
        NavMeshAgent.isStopped = false;
    }

    public void RotateTowards(Vector3 position)
    {
        if (!canRotate) return;

        Vector3 direction = (position - transform.position).normalized;
        direction.y = 0;

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }
    }

    private void SetNewPatrolPoint()
    {
        const int maxAttempts = 10;
        for (int i = 0; i < maxAttempts; i++)
        {
            Vector3 randomPoint = transform.position + Random.insideUnitSphere * patrolRadius;
            randomPoint.y = transform.position.y;

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
            {
                if (Vector3.Distance(transform.position, hit.position) < 1f) continue;

                _currentPatrolPoint = hit.position;
                NavMeshAgent.isStopped = false;
                NavMeshAgent.SetDestination(_currentPatrolPoint);
                // Debug.Log($"{name} 设置目的地: {_currentPatrolPoint}, 是否有路径: {NavMeshAgent.hasPath}");
                return;
            }
        }

        // Debug.LogWarning($"{name} 巡逻点生成失败");
    }


}