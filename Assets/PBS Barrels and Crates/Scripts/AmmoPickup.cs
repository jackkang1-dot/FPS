using UnityEngine;

public class AmmoPickup : MonoBehaviour
{
    [SerializeField] int ammoAmount = 5;
    [SerializeField] AmmoType ammoType;

    // Runs when something enters this object's trigger collider.
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Ammo ammo = other.GetComponentInParent<Ammo>();
            if (ammo == null)
            {
                return;
            }
            ammo.IncreaseCurrentAmmo(ammoType, ammoAmount);
            // Remove the pickup so it can only be collected once.
            Destroy(gameObject);
        }
    }
}
