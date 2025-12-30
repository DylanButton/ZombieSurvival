using UnityEngine;

public class Entity : MonoBehaviour
{
    [SerializeField] private float startingHealth = 100f;
    [SerializeField] private float health;
    public Animator anim1;
    
    // Events for AI and Spawner
    public event System.Action OnDeath;
    public event System.Action<float> OnDamageTaken;
    
    public float Health
    {
        get { return health; }
        set
        {
            float oldHealth = health;
            health = Mathf.Max(0, value); // Prevent negative health
            
            Debug.Log($"{gameObject.name} health: {health}");
            
            // Notify damage taken
            if (health < oldHealth)
            {
                OnDamageTaken?.Invoke(health);
                
                // Play hurt animation
                if (anim1 != null)
                    anim1.SetTrigger("Hurt");
            }
            
            // Check for death
            if (health <= 0f && oldHealth > 0f)
            {
                OnDeath?.Invoke();
                Die();
            }
        }
    }
    
    void Start()
    {
        Health = startingHealth;
    }
    
    void Die()
    {
        Debug.Log($"{gameObject.name} died!");
        
        // Play death animation
        if (anim1 != null)
            anim1.SetTrigger("Die");
        
        // Optional: Add delay before destruction
        // Destroy(gameObject, 2f);
        
        // Immediate destruction (current behavior)
        Destroy(gameObject);
    }
    
    // Helper method
    public void TakeDamage(float damage)
    {
        Health -= damage;
    }
}