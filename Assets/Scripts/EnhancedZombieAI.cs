using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class EnhancedZombieAI : MonoBehaviour
{
    [Header("AI States")]
    [SerializeField] private AIState currentState = AIState.Patrol;
    
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed = 4f;
    [SerializeField] private float stoppingDistance = 1.5f;
    [SerializeField] private float rotationSpeed = 5f;
    
    [Header("Detection")]
    [SerializeField] private float sightRange = 10f;
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float fieldOfView = 100f;
    [SerializeField] private LayerMask detectionLayers = ~0;
    
    [Header("Patrol")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float waitTimeAtPoints = 2f;
    [SerializeField] private float patrolPointRadius = 1f;
    [SerializeField] private bool useRandomPatrol = true;
    [SerializeField] private float randomPatrolRadius = 10f;
    
    [Header("Attack")]
    [SerializeField] private float attackDamage = 20f;
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private float attackWindup = 0.5f;
    [SerializeField] private GameObject bloodEffect;
    
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] groanSounds;
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private float minGroanTime = 5f;
    [SerializeField] private float maxGroanTime = 15f;
    
    [Header("References")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private Animator animator;
    [SerializeField] private Entity entity;
    
    private NavMeshAgent agent;
    private bool isDead = false;
    private int currentPatrolIndex = 0;
    private bool isWaiting = false;
    private float lastAttackTime = 0f;
    private float nextGroanTime = 0f;
    private Vector3 spawnPosition;
    
    private enum AIState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Dead
    }
    
    void Start()
    {
        spawnPosition = transform.position;
        
        // Get components
        agent = GetComponent<NavMeshAgent>();
        if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
        
        if (animator == null) animator = GetComponent<Animator>();
        if (entity == null) entity = GetComponent<Entity>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        
        // Setup agent
        ConfigureNavMeshAgent();
        
        // Find player if not assigned
        if (playerTarget == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTarget = playerObj.transform;
        }
        
        // Initialize
        Invoke(nameof(InitializeAgent), 0.1f);
        SetNextGroanTime();
    }
    
    void ConfigureNavMeshAgent()
    {
        agent.speed = walkSpeed;
        agent.stoppingDistance = stoppingDistance;
        agent.radius = 0.5f;
        agent.height = 2f;
        agent.acceleration = 8f;
        agent.angularSpeed = 120f;
        agent.autoBraking = true;
        agent.autoRepath = true;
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
            }
        }
        
        // Start in appropriate state
        if (patrolPoints.Length > 0)
        {
            ChangeState(AIState.Patrol);
        }
        else
        {
            ChangeState(AIState.Idle);
        }
        
        agent.isStopped = false;
    }
    
    void Update()
    {
        if (isDead || currentState == AIState.Dead) return;
        
        // Random groans
        UpdateGroans();
        
        // Check for player
        bool playerDetected = CheckForPlayer();
        
        // State machine
        switch (currentState)
        {
            case AIState.Idle:
                UpdateIdle(playerDetected);
                break;
            case AIState.Patrol:
                UpdatePatrol(playerDetected);
                break;
            case AIState.Chase:
                UpdateChase(playerDetected);
                break;
            case AIState.Attack:
                UpdateAttack(playerDetected);
                break;
        }
        
        // Update animations
        UpdateAnimations();
    }
    
    bool CheckForPlayer()
    {
        if (playerTarget == null) return false;
        
        Vector3 directionToPlayer = playerTarget.position - transform.position;
        float distanceToPlayer = directionToPlayer.magnitude;
        
        // Check if player is in sight range
        if (distanceToPlayer <= sightRange)
        {
            // Check if within field of view
            float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer.normalized);
            
            if (angleToPlayer <= fieldOfView / 2f)
            {
                // Check line of sight
                RaycastHit hit;
                Vector3 eyePosition = transform.position + Vector3.up * 1.5f;
                
                if (Physics.Raycast(eyePosition, directionToPlayer.normalized, out hit, sightRange, detectionLayers))
                {
                    if (hit.transform == playerTarget || hit.transform.IsChildOf(playerTarget))
                    {
                        // Player detected!
                        return true;
                    }
                }
            }
        }
        
        return false;
    }
    
    void UpdateIdle(bool playerDetected)
    {
        if (playerDetected)
        {
            ChangeState(AIState.Chase);
        }
    }
    
    void UpdatePatrol(bool playerDetected)
    {
        if (playerDetected)
        {
            ChangeState(AIState.Chase);
            return;
        }
        
        if (isWaiting || !agent.isOnNavMesh) return;
        
        // Check if we reached the patrol point
        if (agent.remainingDistance <= patrolPointRadius)
        {
            StartCoroutine(WaitAtPatrolPoint());
        }
        
        // If agent stopped moving but still has path, try to resume
        if (agent.velocity.magnitude < 0.1f && agent.hasPath && !agent.pathPending)
        {
            ResumePatrol();
        }
    }
    
    void UpdateChase(bool playerDetected)
    {
        if (!playerDetected)
        {
            // Lost sight of player, return to patrol
            ChangeState(patrolPoints.Length > 0 ? AIState.Patrol : AIState.Idle);
            return;
        }
        
        if (!agent.isOnNavMesh || playerTarget == null) return;
        
        float distanceToPlayer = Vector3.Distance(transform.position, playerTarget.position);
        
        // Update destination to player
        agent.SetDestination(playerTarget.position);
        agent.speed = runSpeed;
        agent.isStopped = false;
        
        // Check if close enough to attack
        if (distanceToPlayer <= attackRange)
        {
            ChangeState(AIState.Attack);
        }
    }
    
    void UpdateAttack(bool playerDetected)
    {
        if (!playerDetected || playerTarget == null)
        {
            ChangeState(AIState.Chase);
            return;
        }
        
        float distanceToPlayer = Vector3.Distance(transform.position, playerTarget.position);
        
        // If player moved out of range, chase
        if (distanceToPlayer > attackRange)
        {
            ChangeState(AIState.Chase);
            return;
        }
        
        // Stop moving
        agent.isStopped = true;
        
        // Face the player
        Vector3 directionToPlayer = (playerTarget.position - transform.position).normalized;
        directionToPlayer.y = 0;
        if (directionToPlayer != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToPlayer);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }
        
        // Check attack cooldown
        if (Time.time - lastAttackTime >= attackCooldown)
        {
            StartCoroutine(PerformAttack());
        }
    }
    
    IEnumerator PerformAttack()
    {
        lastAttackTime = Time.time;
        
        // Attack windup
        if (animator != null)
            animator.SetTrigger("AttackWindup");
        
        yield return new WaitForSeconds(attackWindup);
        
        // Check if player is still in range
        if (playerTarget != null && 
            Vector3.Distance(transform.position, playerTarget.position) <= attackRange)
        {
            // Attack animation
            if (animator != null)
                animator.SetTrigger("Attack");
            
            // Play attack sound
            if (attackSound != null && audioSource != null)
                audioSource.PlayOneShot(attackSound);
            
            // Damage player
            Entity playerEntity = playerTarget.GetComponent<Entity>();
            if (playerEntity != null)
            {
                playerEntity.Health -= attackDamage;
                
                // Spawn blood effect
                if (bloodEffect != null)
                {
                    Instantiate(bloodEffect, playerTarget.position + Vector3.up, Quaternion.identity);
                }
                
                Debug.Log($"Zombie attacked player for {attackDamage} damage!");
            }
        }
    }
    
    IEnumerator WaitAtPatrolPoint()
    {
        isWaiting = true;
        agent.isStopped = true;
        
        yield return new WaitForSeconds(waitTimeAtPoints);
        
        MoveToNextPatrolPoint();
        isWaiting = false;
    }
    
    void MoveToNextPatrolPoint()
    {
        if (patrolPoints.Length == 0 || !agent.isOnNavMesh) return;
        
        if (useRandomPatrol && patrolPoints.Length == 0)
        {
            // Random patrol within radius
            Vector3 randomDirection = Random.insideUnitSphere * randomPatrolRadius;
            randomDirection.y = 0;
            Vector3 randomPosition = spawnPosition + randomDirection;
            
            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomPosition, out hit, randomPatrolRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }
        else
        {
            // Sequential patrol points
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
            if (patrolPoints[currentPatrolIndex] != null)
            {
                agent.SetDestination(patrolPoints[currentPatrolIndex].position);
            }
        }
        
        agent.speed = walkSpeed;
        agent.isStopped = false;
    }
    
    void ResumePatrol()
    {
        if (patrolPoints.Length > 0 && patrolPoints[currentPatrolIndex] != null)
        {
            agent.SetDestination(patrolPoints[currentPatrolIndex].position);
        }
    }
    
    void ChangeState(AIState newState)
    {
        if (currentState == newState) return;
        
        // Exit current state
        switch (currentState)
        {
            case AIState.Attack:
                StopAllCoroutines();
                agent.isStopped = false;
                break;
        }
        
        // Enter new state
        switch (newState)
        {
            case AIState.Patrol:
                MoveToNextPatrolPoint();
                break;
                
            case AIState.Chase:
                agent.speed = runSpeed;
                agent.isStopped = false;
                if (audioSource != null && groanSounds.Length > 0)
                    audioSource.PlayOneShot(groanSounds[Random.Range(0, groanSounds.Length)]);
                break;
                
            case AIState.Attack:
                agent.isStopped = true;
                break;
                
            case AIState.Dead:
                OnZombieDeath();
                return;
        }
        
        currentState = newState;
    }
    
    void UpdateAnimations()
    {
        if (animator == null) return;
        
        // Speed parameter
        float speed = agent.velocity.magnitude / runSpeed;
        animator.SetFloat("Speed", speed);
        
        // State parameters
        animator.SetBool("IsChasing", currentState == AIState.Chase);
        animator.SetBool("IsAttacking", currentState == AIState.Attack);
    }
    
    void UpdateGroans()
    {
        if (Time.time >= nextGroanTime && groanSounds.Length > 0 && audioSource != null)
        {
            audioSource.PlayOneShot(groanSounds[Random.Range(0, groanSounds.Length)]);
            SetNextGroanTime();
        }
    }
    
    void SetNextGroanTime()
    {
        nextGroanTime = Time.time + Random.Range(minGroanTime, maxGroanTime);
    }
    
    // Called when zombie dies (connect to Entity's OnDeath event)
    public void OnZombieDeath()
    {
        if (isDead) return;
        
        isDead = true;
        currentState = AIState.Dead;
        
        // Stop agent
        if (agent != null)
        {
            agent.isStopped = true;
            agent.enabled = false;
        }
        
        // Death animation
        if (animator != null)
            animator.SetTrigger("Die");
            
        // Death sound
        if (deathSound != null && audioSource != null)
            audioSource.PlayOneShot(deathSound);
        
        // Disable collider after delay
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.enabled = false;
        
        // Destroy after delay
        Destroy(gameObject, 5f);
    }
    
    // Called when zombie takes damage
    public void OnZombieHurt(float currentHealth)
    {
        if (isDead) return;
        
        // When hurt, always chase the player
        if (currentState != AIState.Chase && currentState != AIState.Attack)
        {
            ChangeState(AIState.Chase);
        }
        
        // Hurt animation
        if (animator != null)
            animator.SetTrigger("Hurt");
            
        // Spawn blood effect
        if (bloodEffect != null)
        {
            Instantiate(bloodEffect, transform.position + Vector3.up, Quaternion.identity);
        }
    }
    
    // Gizmos for debugging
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
        
        // Patrol points
        if (patrolPoints.Length > 0)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] != null)
                {
                    Gizmos.DrawSphere(patrolPoints[i].position, 0.5f);
                    if (i < patrolPoints.Length - 1 && patrolPoints[i + 1] != null)
                    {
                        Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[i + 1].position);
                    }
                }
            }
        }
        
        // Random patrol radius
        if (useRandomPatrol && patrolPoints.Length == 0)
        {
            Gizmos.color = Color.gray;
            Gizmos.DrawWireSphere(spawnPosition, randomPatrolRadius);
        }
    }
}