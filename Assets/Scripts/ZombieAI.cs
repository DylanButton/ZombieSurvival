using UnityEngine;
using UnityEngine.AI;

public class SimpleZombieAI : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed = 4f;
    [SerializeField] private float stoppingDistance = 1.5f;
    
    [Header("Detection")]
    [SerializeField] private float sightRange = 10f;
    [SerializeField] private float attackRange = 2f;
    
    [Header("References")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private Animator animator;
    [SerializeField] private Entity entity;
    
    private NavMeshAgent agent;
    private bool isDead = false;
    private bool isChasing = false;
    
    void Start()
    {
        // Get components
        agent = GetComponent<NavMeshAgent>();
        if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
        
        if (animator == null) animator = GetComponent<Animator>();
        if (entity == null) entity = GetComponent<Entity>();
        
        // Setup agent
        agent.speed = walkSpeed;
        agent.stoppingDistance = stoppingDistance;
        agent.radius = 0.5f;
        agent.height = 2f;
        agent.acceleration = 8f;
        agent.angularSpeed = 120f;
        agent.autoBraking = true;
        
        // Find player if not assigned
        if (playerTarget == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTarget = playerObj.transform;
        }
        
        // Wait one frame to ensure NavMesh is ready
        Invoke(nameof(InitializeAgent), 0.1f);
    }
    
    void InitializeAgent()
    {
        // Ensure agent is on NavMesh
        if (!agent.isOnNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 5f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
                Debug.Log($"Zombie warped to NavMesh at {hit.position}");
            }
        }
        
        // Start idle state (just stands there)
        isChasing = false;
        agent.isStopped = false;
        agent.speed = walkSpeed;
        
        Debug.Log($"Zombie initialized. On NavMesh: {agent.isOnNavMesh}");
    }
    
    void Update()
    {
        if (isDead) return;
        
        // Check for player
        if (playerTarget != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, playerTarget.position);
            
            // If player is in sight range, start chasing
            if (distanceToPlayer <= sightRange && !isChasing)
            {
                StartChasing();
            }
            
            // If player leaves sight range, stop chasing
            if (distanceToPlayer > sightRange && isChasing)
            {
                StopChasing();
            }
            
            // Update chase destination
            if (isChasing && agent.isOnNavMesh)
            {
                agent.SetDestination(playerTarget.position);
                
                // Check if close enough to attack
                if (distanceToPlayer <= attackRange)
                {
                    // Stop moving when in attack range
                    agent.isStopped = true;
                    
                    // Face the player
                    Vector3 direction = (playerTarget.position - transform.position).normalized;
                    direction.y = 0;
                    if (direction != Vector3.zero)
                    {
                        Quaternion targetRotation = Quaternion.LookRotation(direction);
                        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
                    }
                }
                else
                {
                    agent.isStopped = false;
                }
            }
        }
        
        // Update animations
        UpdateAnimations();
    }
    
    void StartChasing()
    {
        if (!isChasing)
        {
            isChasing = true;
            agent.speed = runSpeed;
            Debug.Log($"Zombie started chasing player");
        }
    }
    
    void StopChasing()
    {
        if (isChasing)
        {
            isChasing = false;
            agent.isStopped = true;
            agent.speed = walkSpeed;
            Debug.Log($"Zombie stopped chasing");
        }
    }
    
    void UpdateAnimations()
    {
        if (animator == null) return;
        
        // Simple speed-based animation
        float speed = agent.velocity.magnitude;
        animator.SetFloat("Speed", speed);
        
        // Set chasing bool for animations
        animator.SetBool("IsChasing", isChasing);
    }
    
    // Call this when zombie dies (connect to Entity's OnDeath event)
    public void OnZombieDeath()
    {
        isDead = true;
        isChasing = false;
        
        if (agent != null)
        {
            agent.isStopped = true;
            agent.enabled = false;
        }
        
        if (animator != null)
            animator.SetTrigger("Die");
            
        Debug.Log("Zombie died");
        
        // Disable this script
        this.enabled = false;
    }
    
    // Call this when zombie takes damage (connect to Entity's OnDamageTaken event)
    public void OnZombieHurt()
    {
        if (isDead) return;
        
        // When hurt, always chase the player if not already
        StartChasing();
        
        if (animator != null)
            animator.SetTrigger("Hurt");
    }
    
    // Visual debugging in Scene view
    void OnDrawGizmosSelected()
    {
        // Sight range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        
        // Attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        // Draw line to player if chasing
        if (isChasing && playerTarget != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, playerTarget.position);
        }
    }
}