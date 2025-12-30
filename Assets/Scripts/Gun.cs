using UnityEngine;
using UnityEngine.Events;
using System.Collections;

public class Gun : MonoBehaviour
{
    [Header("Shooting Settings")]
    public UnityEvent onGunShoot;          // For immediate effects (muzzle flash, sound)
    public UnityEvent onBulletFired;       // For when bullet actually fires (after delay)
    public float fireCooldown = 0.5f;      // Time between shots
    public bool singleFire = true;
    public float currentCooldown;
    
    [Header("Audio Timing Control")]
    [SerializeField] private AudioSource gunAudioSource;
    
    [Header("Hammer Cock Audio")]
    [SerializeField] private AudioClip hammerCockSound;
    [SerializeField] private float hammerCockVolume = 1f;
    [SerializeField] private bool playHammerCockImmediately = true;
    
    [Header("Shoot Audio")]
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private float shootVolume = 1f;
    [SerializeField] private float shootSoundDelay = 0f;  // Additional delay for shoot sound (after damage delay)
    
    [Header("Visual & Animation")]
    public Animator anim1;
    [SerializeField] private ParticleSystem muzzleFlash;
    
    [Header("Damage System")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private float bulletRange = 100f;
    [SerializeField] private LayerMask targetLayers = ~0; // Default to all layers
    [SerializeField] private GameObject hitEffectPrefab;
    
    [Header("Damage Timing")]
    [SerializeField] private float damageDelay = 0.2f;  // Time between trigger pull and bullet impact
    
    [Header("Camera Shake")]
    [SerializeField] private bool useCameraShake = true;
    [SerializeField] private float shakeIntensity = 0.1f;
    [SerializeField] private float shakeDuration = 0.1f;
    [SerializeField] private float shakeFrequency = 25f;
    private Transform cameraTransform;
    private Vector3 originalCameraPos;
    
    [Header("Weapon Sway")]
    [SerializeField] private bool useWeaponSway = true;
    [SerializeField] private float swayAmount = 0.02f;
    [SerializeField] private float maxSwayAmount = 0.06f;
    [SerializeField] private float swaySmoothness = 6f;
    private Vector3 initialSwayPosition;
    private Quaternion initialSwayRotation;
    
    [Header("Recoil")]
    [SerializeField] private float recoilAmount = 0.1f;
    [SerializeField] private float recoilRecoverySpeed = 2f;
    private float currentRecoil = 0f;
    
    [Header("Weapon Bob")]
    [SerializeField] private bool useWeaponBob = true;
    [SerializeField] private float bobSpeed = 10f;
    [SerializeField] private float bobAmount = 0.05f;
    private float bobTimer = 0f;
    private CharacterController characterController;
    
    private Coroutine currentShotRoutine;
    private bool canFire = true;
    private bool isInShootingSequence = false; // Prevent overlapping shots
    private Vector2 mouseLook;

    void Start()
    {
        currentCooldown = fireCooldown;
        
        // Setup camera reference
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            originalCameraPos = cameraTransform.localPosition;
        }
        
        // Setup audio
        if (gunAudioSource == null)
            gunAudioSource = GetComponent<AudioSource>();
        if (gunAudioSource == null)
            gunAudioSource = gameObject.AddComponent<AudioSource>();
        
        // Store initial weapon position for sway
        initialSwayPosition = transform.localPosition;
        initialSwayRotation = transform.localRotation;
        
        // Get character controller for weapon bob
        characterController = GetComponentInParent<CharacterController>();
    }

    void Update()
    {
        // Handle cooldown
        if (currentCooldown > 0)
        {
            currentCooldown -= Time.deltaTime;
        }
        
        // Get mouse input for sway
        mouseLook = new Vector2(
            Input.GetAxis("Mouse X"),
            Input.GetAxis("Mouse Y")
        );
        
        // Apply weapon sway
        if (useWeaponSway)
        {
            ApplyWeaponSway();
        }
        
        // Handle recoil recovery
        if (currentRecoil > 0)
        {
            currentRecoil = Mathf.Max(0, currentRecoil - Time.deltaTime * recoilRecoverySpeed);
        }
        
        // Apply weapon bob when moving
        if (useWeaponBob && characterController != null)
        {
            ApplyWeaponBob();
        }
        
        // Handle shooting input - only if not already in shooting sequence
        if (canFire && currentCooldown <= 0 && !isInShootingSequence)
        {
            if (singleFire && Input.GetMouseButtonDown(0))
            {
                StartShootingProcess();
            }
            else if (!singleFire && Input.GetMouseButton(0))
            {
                StartShootingProcess();
            }
        }
    }
    
    void ApplyWeaponSway()
    {
        // Calculate sway based on mouse movement
        float swayX = Mathf.Clamp(-mouseLook.x * swayAmount, -maxSwayAmount, maxSwayAmount);
        float swayY = Mathf.Clamp(-mouseLook.y * swayAmount, -maxSwayAmount, maxSwayAmount);
        
        // Calculate target position and rotation
        Vector3 targetPosition = initialSwayPosition + new Vector3(swayX, swayY, 0);
        Quaternion targetRotation = initialSwayRotation * 
            Quaternion.Euler(-swayY * 2, swayX * 2, swayX * 3);
        
        // Add recoil effect
        if (currentRecoil > 0)
        {
            targetPosition += Vector3.back * currentRecoil * recoilAmount;
        }
        
        // Smoothly apply sway
        transform.localPosition = Vector3.Lerp(
            transform.localPosition, 
            targetPosition, 
            Time.deltaTime * swaySmoothness
        );
        
        transform.localRotation = Quaternion.Slerp(
            transform.localRotation, 
            targetRotation, 
            Time.deltaTime * swaySmoothness
        );
    }
    
    void ApplyWeaponBob()
    {
        if (characterController.velocity.magnitude > 0.1f && characterController.isGrounded)
        {
            bobTimer += Time.deltaTime * bobSpeed;
            
            // Calculate bob offset
            float bobX = Mathf.Cos(bobTimer * 0.5f) * bobAmount;
            float bobY = Mathf.Sin(bobTimer) * bobAmount * 2;
            
            // Apply bob to weapon position
            Vector3 bobOffset = new Vector3(bobX, bobY, 0);
            transform.localPosition = Vector3.Lerp(
                transform.localPosition, 
                initialSwayPosition + bobOffset, 
                Time.deltaTime * swaySmoothness
            );
        }
        else
        {
            // Gradually return to original position
            bobTimer = 0;
            transform.localPosition = Vector3.Lerp(
                transform.localPosition, 
                initialSwayPosition, 
                Time.deltaTime * swaySmoothness
            );
        }
    }
    
    void StartShootingProcess()
    {
        // Reset cooldown immediately
        currentCooldown = fireCooldown;
        isInShootingSequence = true; // Prevent overlapping shots
        
        // Start the shooting sequence with delay
        if (currentShotRoutine != null)
            StopCoroutine(currentShotRoutine);
        
        currentShotRoutine = StartCoroutine(ShootingSequence());
    }
    
    IEnumerator ShootingSequence()
    {
        // === STEP 1: IMMEDIATE EFFECTS (trigger pull, hammer cocking) ===
        PlayImmediateEffects();
        
        // Fire the onGunShoot event (for UI, recoil, etc.)
        onGunShoot?.Invoke();
        
        // Apply initial recoil
        currentRecoil = 1f;
        
        // === STEP 2: WAIT FOR DAMAGE DELAY ===
        yield return new WaitForSeconds(damageDelay);
        
        // === STEP 3: ACTUAL BULLET FIRING (after delay) ===
        FireBullet();
        
        // Fire the onBulletFired event
        onBulletFired?.Invoke();
        
        // Allow next shot
        isInShootingSequence = false;
    }
    
    void PlayImmediateEffects()
    {
        // Animation
        if (anim1 != null)
            anim1.SetTrigger("Shoot");
        
        // Hammer cock sound - plays immediately on button press
        if (playHammerCockImmediately && hammerCockSound != null && gunAudioSource != null)
        {
            gunAudioSource.PlayOneShot(hammerCockSound, hammerCockVolume);
        }
        
        // Muzzle flash
        if (muzzleFlash != null)
            muzzleFlash.Play();
    }
    
    void FireBullet()
    {
        // Play shoot sound (if not already played immediately)
        if (shootSound != null && gunAudioSource != null)
        {
            // If shootSoundDelay is > 0, wait before playing shoot sound
            if (shootSoundDelay > 0)
            {
                StartCoroutine(PlayShootSoundDelayed());
            }
            else
            {
                gunAudioSource.PlayOneShot(shootSound, shootVolume);
            }
        }
        
        // Camera shake
        if (useCameraShake && cameraTransform != null)
        {
            StartCoroutine(ShakeCamera());
        }
        
        // Create ray from camera
        Ray gunRay = new Ray(cameraTransform.position, cameraTransform.forward);
        
        // Debug visualization
        Debug.DrawRay(cameraTransform.position, cameraTransform.forward * bulletRange, Color.red, 1f);
        
        // Raycast to check for hits
        if (Physics.Raycast(gunRay, out RaycastHit hitInfo, bulletRange, targetLayers))
        {
            // Show hit effect
            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, hitInfo.point, Quaternion.LookRotation(hitInfo.normal));
            }
            
            // Apply damage to entity
            if (hitInfo.collider.TryGetComponent(out Entity enemy))
            {
                Debug.Log($"Hit {enemy.name} for {damage} damage!");
                enemy.Health -= damage;
            }
            else
            {
                Debug.Log($"Hit {hitInfo.collider.name}");
            }
        }
        else
        {
            Debug.Log("Shot missed!");
        }
    }
    
    IEnumerator PlayShootSoundDelayed()
    {
        yield return new WaitForSeconds(shootSoundDelay);
        if (gunAudioSource != null)
        {
            gunAudioSource.PlayOneShot(shootSound, shootVolume);
        }
    }
    
    IEnumerator ShakeCamera()
    {
        float elapsedTime = 0f;
        Vector3 originalPos = cameraTransform.localPosition;
        
        while (elapsedTime < shakeDuration)
        {
            elapsedTime += Time.deltaTime;
            
            // Calculate shake amount
            float shakeStrength = Mathf.Clamp01(1 - (elapsedTime / shakeDuration));
            
            // Apply perlin noise for smooth random shake
            float offsetX = Mathf.PerlinNoise(Time.time * shakeFrequency, 0) * 2 - 1;
            float offsetY = Mathf.PerlinNoise(0, Time.time * shakeFrequency) * 2 - 1;
            float offsetZ = Mathf.PerlinNoise(Time.time * shakeFrequency, Time.time * shakeFrequency) * 2 - 1;
            
            Vector3 shakeOffset = new Vector3(offsetX, offsetY, offsetZ) * 
                                 shakeIntensity * shakeStrength;
            
            cameraTransform.localPosition = originalPos + shakeOffset;
            
            yield return null;
        }
        
        // Return camera to original position
        cameraTransform.localPosition = originalPos;
    }
    
    // ========== PUBLIC METHODS FOR AUDIO CONTROL ==========
    
    // Control whether hammer cock sound plays immediately
    public void SetPlayHammerCockImmediately(bool playImmediately)
    {
        playHammerCockImmediately = playImmediately;
    }
    
    // Set delay for shoot sound (additional delay after damage delay)
    public void SetShootSoundDelay(float delay)
    {
        shootSoundDelay = Mathf.Max(0f, delay);
    }
    
    // Set volume levels separately
    public void SetHammerCockVolume(float volume)
    {
        hammerCockVolume = Mathf.Clamp01(volume);
    }
    
    public void SetShootVolume(float volume)
    {
        shootVolume = Mathf.Clamp01(volume);
    }
    
    // Play hammer cock sound manually (if not playing immediately)
    public void PlayHammerCockSound()
    {
        if (hammerCockSound != null && gunAudioSource != null)
        {
            gunAudioSource.PlayOneShot(hammerCockSound, hammerCockVolume);
        }
    }
    
    // Play shoot sound manually
    public void PlayShootSound()
    {
        if (shootSound != null && gunAudioSource != null)
        {
            gunAudioSource.PlayOneShot(shootSound, shootVolume);
        }
    }
    
    // ========== OTHER PUBLIC METHODS ==========
    
    public void SetDamageDelay(float newDelay)
    {
        damageDelay = Mathf.Max(0f, newDelay);
    }
    
    public bool IsReadyToFire()
    {
        return canFire && currentCooldown <= 0 && !isInShootingSequence;
    }
    
    public void SetCameraShake(bool enable, float intensity = 0.1f, float duration = 0.1f)
    {
        useCameraShake = enable;
        shakeIntensity = intensity;
        shakeDuration = duration;
    }
    
    public void SetWeaponSway(bool enable, float amount = 0.02f)
    {
        useWeaponSway = enable;
        swayAmount = amount;
    }
    
    // Method to cancel current shot (optional)
    public void CancelShot()
    {
        if (currentShotRoutine != null)
        {
            StopCoroutine(currentShotRoutine);
            currentShotRoutine = null;
            isInShootingSequence = false;
            Debug.Log("Shot cancelled");
        }
    }
}