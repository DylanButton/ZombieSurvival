using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ZombieSpawner : MonoBehaviour
{
    [System.Serializable]
    public class Wave
    {
        public string waveName = "Wave 1";
        public int zombieCount = 5;
        public float spawnInterval = 2f;
        public float timeBeforeNextWave = 10f;
        public GameObject[] zombiePrefabs; // Different zombie types
    }
    
    [Header("Spawn Points")]
    [SerializeField] private Transform[] spawnPoints;
    
    [Header("Waves")]
    [SerializeField] private Wave[] waves;
    [SerializeField] private bool loopWaves = true;
    
    [Header("Spawning")]
    [SerializeField] private float initialDelay = 5f;
    [SerializeField] private float spawnRadius = 2f;
    [SerializeField] private int maxZombiesAlive = 20;
    
    [Header("Debug")]
    [SerializeField] private bool showSpawnRadius = true;
    [SerializeField] private bool logDebugMessages = true;
    
    private int currentWaveIndex = 0;
    private int zombiesRemainingInWave = 0;
    private int zombiesAlive = 0;
    private bool isSpawning = false;
    private List<GameObject> spawnedZombies = new List<GameObject>();
    
    void Start()
    {
        if (logDebugMessages) Debug.Log($"[Spawner] Starting spawner at {transform.position}");
        
        // Check if waves array is empty
        if (waves == null || waves.Length == 0)
        {
            Debug.LogError($"[Spawner] ERROR: No waves configured! Add at least one wave in the Inspector.");
            CreateDefaultWave();
            return;
        }
        
        // Check if zombie prefabs are assigned in each wave
        foreach (Wave wave in waves)
        {
            if (wave.zombiePrefabs == null || wave.zombiePrefabs.Length == 0)
            {
                Debug.LogError($"[Spawner] ERROR: Wave '{wave.waveName}' has no zombie prefabs assigned!");
            }
        }
        
        if (spawnPoints.Length == 0)
        {
            Debug.LogWarning("[Spawner] No spawn points assigned! Using spawner position.");
            spawnPoints = new Transform[] { transform };
        }
        
        StartCoroutine(StartWavesAfterDelay());
    }
    
    void CreateDefaultWave()
    {
        Debug.LogWarning("[Spawner] Creating a default wave with 5 zombies");
        
        // Create a default wave
        waves = new Wave[1];
        waves[0] = new Wave();
        waves[0].waveName = "Default Wave";
        waves[0].zombieCount = 5;
        waves[0].spawnInterval = 2f;
        waves[0].timeBeforeNextWave = 15f;
        waves[0].zombiePrefabs = new GameObject[0]; // Still empty, but we'll handle this
        
        Debug.LogWarning("[Spawner] WARNING: No zombie prefabs assigned. Zombies will not spawn until you assign prefabs!");
    }
    
    IEnumerator StartWavesAfterDelay()
    {
        if (logDebugMessages) Debug.Log($"[Spawner] Waiting {initialDelay} seconds before starting waves");
        yield return new WaitForSeconds(initialDelay);
        StartNextWave();
    }
    
    void StartNextWave()
    {
        // Safety check: if waves array is still empty or null
        if (waves == null || waves.Length == 0)
        {
            Debug.LogError("[Spawner] Cannot start wave: waves array is empty!");
            return;
        }
        
        // Check if we've gone through all waves
        if (currentWaveIndex >= waves.Length)
        {
            if (loopWaves)
            {
                currentWaveIndex = 0;
                Debug.Log("[Spawner] Looping waves... Starting from wave 0");
            }
            else
            {
                Debug.Log("[Spawner] All waves complete!");
                return;
            }
        }
        
        // Get current wave
        Wave currentWave = waves[currentWaveIndex];
        
        // Check if this wave has zombie prefabs
        if (currentWave.zombiePrefabs == null || currentWave.zombiePrefabs.Length == 0)
        {
            Debug.LogError($"[Spawner] ERROR: Wave {currentWaveIndex} ('{currentWave.waveName}') has no zombie prefabs assigned! Skipping wave.");
            currentWaveIndex++;
            StartNextWave(); // Try next wave
            return;
        }
        
        zombiesRemainingInWave = currentWave.zombieCount;
        
        Debug.Log($"[Spawner] Starting {currentWave.waveName}: {zombiesRemainingInWave} zombies, {currentWave.zombiePrefabs.Length} prefab types");
        
        StartCoroutine(SpawnWave(currentWave));
    }
    
    IEnumerator SpawnWave(Wave wave)
    {
        isSpawning = true;
        
        for (int i = 0; i < wave.zombieCount; i++)
        {
            // Wait if too many zombies alive
            while (zombiesAlive >= maxZombiesAlive)
            {
                if (logDebugMessages) Debug.Log($"[Spawner] Too many zombies alive ({zombiesAlive}/{maxZombiesAlive}), waiting...");
                yield return new WaitForSeconds(1f);
            }
            
            SpawnZombie(wave);
            
            if (i < wave.zombieCount - 1)
            {
                yield return new WaitForSeconds(wave.spawnInterval);
            }
        }
        
        isSpawning = false;
        Debug.Log($"[Spawner] Wave {wave.waveName} spawning complete");
        
        // Wait for wave completion or timer
        StartCoroutine(WaitForNextWave(wave));
    }
    
    void SpawnZombie(Wave wave)
    {
        if (spawnPoints.Length == 0) 
        {
            Debug.LogError("[Spawner] No spawn points!");
            return;
        }
        
        // Choose random spawn point
        Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
        
        // Choose random zombie prefab
        GameObject zombiePrefab = wave.zombiePrefabs[Random.Range(0, wave.zombiePrefabs.Length)];
        
        if (zombiePrefab == null)
        {
            Debug.LogError("[Spawner] Zombie prefab is null!");
            return;
        }
        
        // Calculate spawn position with random offset
        Vector3 spawnPosition = spawnPoint.position + 
            Random.insideUnitSphere * spawnRadius;
        spawnPosition.y = spawnPoint.position.y;
        
        // Spawn zombie
        GameObject zombie = Instantiate(zombiePrefab, spawnPosition, spawnPoint.rotation);
        spawnedZombies.Add(zombie);
        
        // Set up zombie tracking
        EnhancedZombieAI zombieAI = zombie.GetComponent<EnhancedZombieAI>();
        if (zombieAI != null)
        {
            // Connect to spawner events
            Entity zombieEntity = zombie.GetComponent<Entity>();
            if (zombieEntity != null)
            {
                zombieEntity.OnDeath += () => OnZombieDeath(zombie);
                zombieEntity.OnDamageTaken += (currentHealth) => { 
                    // Optional damage handling
                };
            }
            else
            {
                Debug.LogWarning("[Spawner] Spawned zombie has no Entity component!");
            }
        }
        else
        {
            Debug.LogWarning("[Spawner] Spawned zombie has no EnhancedZombieAI component!");
        }
        
        zombiesAlive++;
        zombiesRemainingInWave--;
        
        if (logDebugMessages) Debug.Log($"[Spawner] Spawned zombie {zombiesAlive}/{wave.zombieCount} at {spawnPosition}");
    }
    
    IEnumerator WaitForNextWave(Wave wave)
    {
        if (logDebugMessages) Debug.Log($"[Spawner] Waiting for wave {wave.waveName} to end...");
        
        // Wait for all zombies to die OR timer
        float timer = 0f;
        while (zombiesAlive > 0 && timer < wave.timeBeforeNextWave)
        {
            timer += Time.deltaTime;
            
            // Log progress every 5 seconds
            if (Mathf.Floor(timer) % 5 == 0 && logDebugMessages)
            {
                Debug.Log($"[Spawner] Wave {wave.waveName}: {zombiesAlive} zombies alive, timer: {timer:F1}/{wave.timeBeforeNextWave}");
            }
            
            yield return null;
        }
        
        // Clean up any dead zombies from list
        spawnedZombies.RemoveAll(z => z == null);
        
        // Start next wave
        currentWaveIndex++;
        StartNextWave();
    }
    
    void OnZombieDeath(GameObject zombie)
    {
        zombiesAlive--;
        spawnedZombies.Remove(zombie);
        
        if (logDebugMessages) Debug.Log($"[Spawner] Zombie died. {zombiesAlive} zombies remaining alive");
    }
    
    // Public methods for external control
    public void StartWaveImmediately(int waveIndex)
    {
        if (waveIndex >= 0 && waveIndex < waves.Length)
        {
            StopAllCoroutines();
            currentWaveIndex = waveIndex;
            StartNextWave();
        }
        else
        {
            Debug.LogError($"[Spawner] Invalid wave index: {waveIndex}. Waves array length: {waves.Length}");
        }
    }
    
    public void StopSpawning()
    {
        StopAllCoroutines();
        isSpawning = false;
        Debug.Log("[Spawner] Spawning stopped");
    }
    
    public int GetCurrentWave()
    {
        return currentWaveIndex;
    }
    
    public int GetZombiesRemaining()
    {
        return zombiesRemainingInWave + zombiesAlive;
    }
    
    // Gizmos for debugging
    void OnDrawGizmos()
    {
        if (showSpawnRadius)
        {
            // Draw spawn points
            Gizmos.color = Color.red;
            foreach (Transform spawnPoint in spawnPoints)
            {
                if (spawnPoint != null)
                {
                    Gizmos.DrawWireSphere(spawnPoint.position, 0.5f);
                    Gizmos.DrawWireSphere(spawnPoint.position, spawnRadius);
                    
                    // Draw line from spawner to spawn point
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(transform.position, spawnPoint.position);
                    Gizmos.color = Color.red;
                }
            }
            
            // Draw spawner position if no points
            if (spawnPoints.Length == 0)
            {
                Gizmos.DrawWireSphere(transform.position, 0.5f);
                Gizmos.DrawWireSphere(transform.position, spawnRadius);
            }
        }
    }
}