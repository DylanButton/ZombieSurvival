using UnityEngine;

public class GunDamage : MonoBehaviour
{
    public float Damage;
    public float bulletRange;


    private Transform playerCamera;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

        playerCamera = Camera.main.transform;
    }

    // Update is called once per frame
   public void Shoot()
    {
        Ray gunRay = new Ray(playerCamera.position, playerCamera.forward);
        if(Physics.Raycast(gunRay, out RaycastHit hitInfo, bulletRange))
        {
            if (hitInfo.collider.gameObject.TryGetComponent(out Entity enemy))
            {
                Debug.Log("HALLO");
                enemy.Health -= Damage;

            }
        }

    }

    void Update()
    {



    
    }


}
