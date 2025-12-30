using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public enum ZombieState
{
    Idle,
    Patrolling,
    Chasing,
    Attacking,
    Dead
}

public class ZombieAI : MonoBehaviour
{
    [Header("AI State")]
    [SerializeField] private ZombieState currentState = ZombieState.Patrolling;
    
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 1.5f;
    [SerializeField] private float runSpeed = 3.5f;
    [SerializeField] private float rotationSpeed = 5f;
    
    [Header("Detection")]
    [SerializeField] private float sightRange = 10f;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float fieldOfView = 90f;
    [SerializeField] private LayerMask detectionLayers = ~0;
    [SerializeField] private LayerMask obstacleLayers;
    
    [Header("Patrol Settings")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float waitTimeAtPoints = 2f;
    [SerializeField] private float patrolPointRadius = 0.5f;
    
    [Header("Attack Settings")]
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackWindup = 0.5f;
    
    [Header("Components")]
    [SerializeField] private NavMeshAgent navMeshAgent;
    [SerializeField] private Animator animator;
    [SerializeField] private Entity entity;
    
    private Transform playerTransform;
    private int currentPatrolIndex = 0;
    private bool isWaiting = false;
    private float lastAttackTime = 0f;
    private Vector3 lastKnownPlayerPosition;
    private bool playerInSight = false;
    
    void Start()
    {
        // Get components if not assigned
        if (navMeshAgent == null)
            navMeshAgent = GetComponent<NavMeshAgent>();
        if (animator == null)
            animator = GetComponent<Animator>();
        if (entity == null)
            entity = GetComponent<Entity>();
        
        // Find player
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            playerTransform = player.transform;
        
        // Setup NavMeshAgent
        if (navMeshAgent != null)
        {
            navMeshAgent.speed = walkSpeed;
            navMeshAgent.angularSpeed = rotationSpeed * 50f; // Convert to NavMeshAgent units
        }
        
        // Start patrolling if we have points
        if (patrolPoints.Length > 0 && currentState == ZombieState.Patrolling)
        {
            MoveToNextPatrolPoint();
        }
        
        // Subscribe to entity events if available
        if (entity != null)
        {
            // Note: You'll need to add these events to your Entity script
            // entity.OnDeath += OnEntityDeath;
            // entity.OnDamageTaken += OnDamageTaken;
        }
    }
    
    void Update()
    {
        // Don't update if dead
        if (currentState == ZombieState.Dead)
            return;
        
        // Check for player
        CheckForPlayer();
        
        // State machine
        switch (currentState)
        {
            case ZombieState.Idle:
                UpdateIdle();
                break;
            case ZombieState.Patrolling:
                UpdatePatrolling();
                break;
            case ZombieState.Chasing:
                UpdateChasing();
                break;
            case ZombieState.Attacking:
                UpdateAttacking();
                break;
        }
        
        // Update animations
        UpdateAnimations();
    }
    
    void CheckForPlayer()
    {
        if (playerTransform == null)
            return;
        
        Vector3 toPlayer = playerTransform.position - transform.position;
        float distanceToPlayer = toPlayer.magnitude;
        
        // Check if player is within sight range
        if (distanceToPlayer <= sightRange)
        {
            // Check if player is within field of view
            float angleToPlayer = Vector3.Angle(transform.forward, toPlayer.normalized);
            
            if (angleToPlayer <= fieldOfView / 2f)
            {
                // Check line of sight (no obstacles)
                RaycastHit hit;
                if (Physics.Raycast(transform.position + Vector3.up * 1f, toPlayer.normalized, out hit, sightRange, detectionLayers))
                {
                    if (hit.transform == playerTransform || hit.transform.IsChildOf(playerTransform))
                    {
                        playerInSight = true;
                        lastKnownPlayerPosition = playerTransform.position;
                        
                        // If we see the player and we're not already attacking, chase or attack
                        if (currentState != ZombieState.Attacking)
                        {
                            if (distanceToPlayer <= attackRange)
                            {
                                ChangeState(ZombieState.Attacking);
                            }
                            else
                            {
                                ChangeState(ZombieState.Chasing);
                            }
                        }
                        return;
                    }
                }
            }
        }
        
        playerInSight = false;
        
        // If we lost sight of player but were chasing, go to last known position
        if (currentState == ZombieState.Chasing && !playerInSight)
        {
            // If we reached last known position, go back to patrolling
            if (navMeshAgent.remainingDistance <= navMeshAgent.stoppingDistance)
            {
                ChangeState(ZombieState.Patrolling);
            }
        }
    }
    
    void UpdateIdle()
    {
        // Do nothing, just wait
        // Could add idle animations or random looks here
    }
    
    void UpdatePatrolling()
    {
        if (patrolPoints.Length == 0)
        {
            ChangeState(ZombieState.Idle);
            return;
        }
        
        if (isWaiting)
            return;
        
        // Check if we reached the patrol point
        if (navMeshAgent.remainingDistance <= patrolPointRadius)
        {
            StartCoroutine(WaitAtPatrolPoint());
        }
    }
    
    void UpdateChasing()
    {
        if (playerTransform == null)
        {
            ChangeState(ZombieState.Patrolling);
            return;
        }
        
        // Update destination to player
        navMeshAgent.SetDestination(playerTransform.position);
        navMeshAgent.speed = runSpeed;
        
        // Check if we should attack
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer <= attackRange)
        {
            ChangeState(ZombieState.Attacking);
        }
        
        // Check if we lost the player
        if (!playerInSight && navMeshAgent.remainingDistance <= navMeshAgent.stoppingDistance)
        {
            ChangeState(ZombieState.Patrolling);
        }
    }
    
    void UpdateAttacking()
    {
        if (playerTransform == null)
        {
            ChangeState(ZombieState.Patrolling);
            return;
        }
        
        // Stop moving
        navMeshAgent.ResetPath();
        
        // Rotate to face player
        Vector3 directionToPlayer = (playerTransform.position - transform.position).normalized;
        directionToPlayer.y = 0; // Keep rotation horizontal
        if (directionToPlayer != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToPlayer);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
        
        // Check attack cooldown
        if (Time.time - lastAttackTime >= attackCooldown)
        {
            // Start attack windup
            StartCoroutine(PerformAttack());
        }
        
        // Check if player moved out of range
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer > attackRange)
        {
            ChangeState(ZombieState.Chasing);
        }
    }
    
    IEnumerator PerformAttack()
    {
        lastAttackTime = Time.time;
        
        // Trigger attack windup animation
        if (animator != null)
            animator.SetTrigger("AttackWindup");
        
        // Wait for windup
        yield return new WaitForSeconds(attackWindup);
        
        // Check if player is still in range
        if (playerTransform != null && Vector3.Distance(transform.position, playerTransform.position) <= attackRange)
        {
            // Trigger actual attack animation
            if (animator != null)
                animator.SetTrigger("Attack");
            
            // Damage player
            Entity playerEntity = playerTransform.GetComponent<Entity>();
            if (playerEntity != null)
            {
                playerEntity.Health -= attackDamage;
                Debug.Log($"Zombie attacked player for {attackDamage} damage!");
            }
        }
    }
    
    IEnumerator WaitAtPatrolPoint()
    {
        isWaiting = true;
        
        // Stop moving
        navMeshAgent.ResetPath();
        
        // Wait for the specified time
        yield return new WaitForSeconds(waitTimeAtPoints);
        
        // Move to next point
        MoveToNextPatrolPoint();
        isWaiting = false;
    }
    
    void MoveToNextPatrolPoint()
    {
        if (patrolPoints.Length == 0)
            return;
        
        currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
        navMeshAgent.SetDestination(patrolPoints[currentPatrolIndex].position);
        navMeshAgent.speed = walkSpeed;
    }
    
    void UpdateAnimations()
    {
        if (animator == null)
            return;
        
        // Set movement speed for blend tree
        float speed = navMeshAgent.velocity.magnitude / runSpeed;
        animator.SetFloat("Speed", speed);
        
        // Set state parameters
        animator.SetBool("IsChasing", currentState == ZombieState.Chasing);
        animator.SetBool("IsAttacking", currentState == ZombieState.Attacking);
        animator.SetBool("IsDead", currentState == ZombieState.Dead);
    }
    
    void ChangeState(ZombieState newState)
    {
        // Exit current state
        switch (currentState)
        {
            case ZombieState.Attacking:
                // Cancel any attack coroutines
                StopAllCoroutines();
                break;
        }
        
        // Enter new state
        switch (newState)
        {
            case ZombieState.Patrolling:
                if (patrolPoints.Length > 0)
                    MoveToNextPatrolPoint();
                break;
                
            case ZombieState.Chasing:
                navMeshAgent.speed = runSpeed;
                break;
                
            case ZombieState.Attacking:
                navMeshAgent.ResetPath();
                break;
                
            case ZombieState.Dead:
                navMeshAgent.isStopped = true;
                navMeshAgent.enabled = false;
                if (animator != null)
                    animator.SetTrigger("Die");
                // Disable this script after death
                StartCoroutine(DisableAfterDeath());
                break;
        }
        
        currentState = newState;
        Debug.Log($"Zombie state changed to: {currentState}");
    }
    
    IEnumerator DisableAfterDeath()
    {
        // Wait for death animation to play
        yield return new WaitForSeconds(3f);
        this.enabled = false;
    }
    
    // Called when entity takes damage (if you add events to Entity script)
    void OnDamageTaken(float currentHealth)
    {
        // If we take damage and player is known, chase them
        if (playerTransform != null)
        {
            lastKnownPlayerPosition = playerTransform.position;
            ChangeState(ZombieState.Chasing);
        }
        
        // Play hurt animation
        if (animator != null)
            animator.SetTrigger("Hurt");
    }
    
    // Called when entity dies (if you add events to Entity script)
    void OnEntityDeath()
    {
        ChangeState(ZombieState.Dead);
    }
    
    // Public method to manually trigger state changes
    public void SetState(ZombieState newState)
    {
        ChangeState(newState);
    }
    
    // Gizmos for visualization in Scene view
    void OnDrawGizmosSelected()
    {
        // Sight range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        
        // Attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        // Field of view
        Gizmos.color = Color.cyan;
        Vector3 leftBoundary = Quaternion.Euler(0, -fieldOfView / 2, 0) * transform.forward * sightRange;
        Vector3 rightBoundary = Quaternion.Euler(0, fieldOfView / 2, 0) * transform.forward * sightRange;
        Gizmos.DrawRay(transform.position, leftBoundary);
        Gizmos.DrawRay(transform.position, rightBoundary);
        
        // Draw line to player if chasing
        if (currentState == ZombieState.Chasing && playerTransform != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, playerTransform.position);
        }
    }
}