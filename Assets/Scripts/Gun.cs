using UnityEngine;
using UnityEngine.Events;
using System.Collections;

public class Gun : MonoBehaviour
{
    [Header("Shooting Settings")]
    public UnityEvent onGunShoot;          // Fires when bullet actually shoots (after all delays)
    public float fireCooldown = 0.5f;
    public bool singleFire = true;
    public float currentCooldown;
    
    [Header("Audio Timing")]
    [SerializeField] private AudioSource gunAudioSource;
    [SerializeField] private AudioClip hammerCockSound;
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private float hammerCockVolume = 1f;
    [SerializeField] private float shootVolume = 1f;
    [SerializeField] private float shootSoundDelay = 0.2f; // When shoot sound plays after mouse press
    
    [Header("Damage Timing")]
    [SerializeField] private float damageDelay = 0.2f;     // When bullet actually fires and damage is checked
    
    [Header("Visual & Animation")]
    public Animator anim1;
    [SerializeField] private ParticleSystem muzzleFlash;
    
    [Header("Damage System")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private float bulletRange = 100f;
    [SerializeField] private LayerMask targetLayers = ~0;
    [SerializeField] private GameObject hitEffectPrefab;
    
    [Header("Camera Effects")]
    [SerializeField] private bool useCameraShake = true;
    [SerializeField] private float shakeIntensity = 0.1f;
    [SerializeField] private float shakeDuration = 0.1f;
    [SerializeField] private float shakeFrequency = 25f;
    private Transform cameraTransform;
    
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
    private bool isInShootingSequence = false;
    private bool hasBulletFired = false;  // NEW: Track if bullet actually fired
    private Vector2 mouseLook;

    void Start()
    {
        currentCooldown = fireCooldown;
        
        // Camera reference
        cameraTransform = Camera.main.transform;
        
        // Audio setup
        if (gunAudioSource == null)
            gunAudioSource = GetComponent<AudioSource>();
        if (gunAudioSource == null)
            gunAudioSource = gameObject.AddComponent<AudioSource>();
        
        // Weapon sway setup
        initialSwayPosition = transform.localPosition;
        initialSwayRotation = transform.localRotation;
        
        // Character controller for weapon bob
        characterController = GetComponentInParent<CharacterController>();
    }

    void Update()
    {
        // Cooldown handling
        if (currentCooldown > 0)
            currentCooldown -= Time.deltaTime;
        
        // Get mouse input for sway
        mouseLook = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        
        // Apply weapon sway
        if (useWeaponSway)
            ApplyWeaponSway();
        
        // Recoil recovery
        if (currentRecoil > 0)
            currentRecoil = Mathf.Max(0, currentRecoil - Time.deltaTime * recoilRecoverySpeed);
        
        // Weapon bob
        if (useWeaponBob && characterController != null)
            ApplyWeaponBob();
        
        // Shooting input - prevent overlapping sequences
        if (canFire && currentCooldown <= 0 && !isInShootingSequence)
        {
            if (singleFire && Input.GetMouseButtonDown(0))
                StartShootingProcess();
            else if (!singleFire && Input.GetMouseButton(0))
                StartShootingProcess();
        }
    }
    
    void ApplyWeaponSway()
    {
        float swayX = Mathf.Clamp(-mouseLook.x * swayAmount, -maxSwayAmount, maxSwayAmount);
        float swayY = Mathf.Clamp(-mouseLook.y * swayAmount, -maxSwayAmount, maxSwayAmount);
        
        Vector3 targetPosition = initialSwayPosition + new Vector3(swayX, swayY, 0);
        Quaternion targetRotation = initialSwayRotation * 
            Quaternion.Euler(-swayY * 2, swayX * 2, swayX * 3);
        
        // Add recoil effect
        if (currentRecoil > 0)
            targetPosition += Vector3.back * currentRecoil * recoilAmount;
        
        // Smooth application
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, Time.deltaTime * swaySmoothness);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, Time.deltaTime * swaySmoothness);
    }
    
    void ApplyWeaponBob()
    {
        if (characterController.velocity.magnitude > 0.1f && characterController.isGrounded)
        {
            bobTimer += Time.deltaTime * bobSpeed;
            float bobX = Mathf.Cos(bobTimer * 0.5f) * bobAmount;
            float bobY = Mathf.Sin(bobTimer) * bobAmount * 2;
            Vector3 bobOffset = new Vector3(bobX, bobY, 0);
            
            transform.localPosition = Vector3.Lerp(
                transform.localPosition, 
                initialSwayPosition + bobOffset, 
                Time.deltaTime * swaySmoothness
            );
        }
        else
        {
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
        // Only start if we can actually fire a bullet
        if (isInShootingSequence || currentCooldown > 0)
            return;
            
        currentCooldown = fireCooldown;
        isInShootingSequence = true;
        hasBulletFired = false;  // Reset bullet fired flag
        
        if (currentShotRoutine != null)
            StopCoroutine(currentShotRoutine);
        
        currentShotRoutine = StartCoroutine(ShootingSequence());
    }
    
    IEnumerator ShootingSequence()
    {
        // === STEP 1: IMMEDIATE EFFECTS (Trigger Pull) ===
        // Hammer cock sound plays instantly
        if (hammerCockSound != null && gunAudioSource != null)
            gunAudioSource.PlayOneShot(hammerCockSound, hammerCockVolume);
        
        // Start animation
        if (anim1 != null)
            anim1.SetTrigger("Shoot");
        
        // Apply initial recoil
        currentRecoil = 1f;
        
        // === STEP 2: WAIT FOR SHOOT SOUND DELAY ===
        yield return new WaitForSeconds(shootSoundDelay);
        
        // === STEP 3: PLAY SHOOT SOUND (Only if we're still in the shooting sequence) ===
        // This prevents sound from playing if sequence was cancelled
        if (isInShootingSequence && !hasBulletFired)
        {
            if (shootSound != null && gunAudioSource != null)
                gunAudioSource.PlayOneShot(shootSound, shootVolume);
            
            // Muzzle flash
            if (muzzleFlash != null)
                muzzleFlash.Play();
        }
        
        // === STEP 4: WAIT FOR DAMAGE DELAY ===
        if (damageDelay > shootSoundDelay)
            yield return new WaitForSeconds(damageDelay - shootSoundDelay);
        
        // === STEP 5: BULLET FIRES (Damage Applied) ===
        // Only fire bullet if we're still in the shooting sequence
        if (isInShootingSequence && !hasBulletFired)
        {
            // Camera shake
            if (useCameraShake && cameraTransform != null)
                StartCoroutine(ShakeCamera());
            
            // Fire bullet (damage, hit effects) - enemy must be in crosshair NOW
            FireBullet();
            
            // Mark that bullet has fired
            hasBulletFired = true;
            
            // UnityEvent for other systems
            onGunShoot?.Invoke();
        }
        
        // === STEP 6: CLEANUP ===
        isInShootingSequence = false;
    }
    
    void FireBullet()
    {
        // Raycast for bullet - uses CURRENT camera position/direction
        Ray gunRay = new Ray(cameraTransform.position, cameraTransform.forward);
        Debug.DrawRay(cameraTransform.position, cameraTransform.forward * bulletRange, Color.red, 1f);
        
        if (Physics.Raycast(gunRay, out RaycastHit hitInfo, bulletRange, targetLayers))
        {
            // Hit effect
            if (hitEffectPrefab != null)
                Instantiate(hitEffectPrefab, hitInfo.point, Quaternion.LookRotation(hitInfo.normal));
            
            // Damage - only applied if enemy is in crosshair AFTER the delay
            if (hitInfo.collider.TryGetComponent(out Entity enemy))
            {
                Debug.Log($"Hit {enemy.name} for {damage} damage!");
                enemy.Health -= damage;
            }
        }
    }
    
    IEnumerator ShakeCamera()
    {
        float elapsedTime = 0f;
        Vector3 originalPos = cameraTransform.localPosition;
        
        while (elapsedTime < shakeDuration)
        {
            elapsedTime += Time.deltaTime;
            float shakeStrength = Mathf.Clamp01(1 - (elapsedTime / shakeDuration));
            
            float offsetX = Mathf.PerlinNoise(Time.time * shakeFrequency, 0) * 2 - 1;
            float offsetY = Mathf.PerlinNoise(0, Time.time * shakeFrequency) * 2 - 1;
            
            Vector3 shakeOffset = new Vector3(offsetX, offsetY, 0) * shakeIntensity * shakeStrength;
            cameraTransform.localPosition = originalPos + shakeOffset;
            
            yield return null;
        }
        
        cameraTransform.localPosition = originalPos;
    }
    
    // ========== PUBLIC METHODS ==========
    
    public void SetShootSoundDelay(float newDelay)
    {
        shootSoundDelay = Mathf.Max(0f, newDelay);
    }
    
    public void SetDamageDelay(float newDelay)
    {
        damageDelay = Mathf.Max(0f, newDelay);
    }
    
    public void SetHammerCockVolume(float volume)
    {
        hammerCockVolume = Mathf.Clamp01(volume);
    }
    
    public void SetShootVolume(float volume)
    {
        shootVolume = Mathf.Clamp01(volume);
    }
    
    public bool IsReadyToFire()
    {
        return canFire && currentCooldown <= 0 && !isInShootingSequence;
    }
    
    // Cancel the current shot (prevents sound from playing if bullet won't fire)
    public void CancelShot()
    {
        if (currentShotRoutine != null)
        {
            StopCoroutine(currentShotRoutine);
            currentShotRoutine = null;
        }
        isInShootingSequence = false;
        hasBulletFired = false;
    }
}