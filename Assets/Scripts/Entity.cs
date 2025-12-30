using UnityEngine;
using System;

public class Entity : MonoBehaviour
{
    [SerializeField] private float startingHealth;
    [SerializeField] float health;
    public Animator anim1;
    
    // Events for AI and other systems
    public event Action<float> OnHealthChanged;
    public event Action OnDeath;
    public event Action<float> OnDamageTaken;
    
    public float Health
    {
        get
        {
            return health;
        }
        set
        {
            float oldHealth = health;
            health = value;
            Debug.Log(health);

            // Notify health changed
            OnHealthChanged?.Invoke(health);
            
            // Check if damage was taken
            if (health < oldHealth)
            {
                OnDamageTaken?.Invoke(health);
            }
            
            if (health <= 0f)
            {
                OnDeath?.Invoke();
                Destroy(gameObject);
            }
        }
    }
    
    void Start()
    {
        Health = startingHealth;
    }
    
    // Convenience method
    public void TakeDamage(float damage)
    {
        Health -= damage;
    }
}