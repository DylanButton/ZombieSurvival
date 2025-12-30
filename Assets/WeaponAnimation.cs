using UnityEngine;

public class WeaponAnimation : MonoBehaviour
{
    public Animator anim1;
    public Animator anim2;
    
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Mouse0))
        {
            anim1.SetTrigger("Shoot");
            Debug.Log("BANG");
        }
    }
}
