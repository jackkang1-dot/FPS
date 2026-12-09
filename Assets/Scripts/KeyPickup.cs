using UnityEngine;

// Lets the player pick up the custodian's key by walking into it.
// The key needs a collider with Is Trigger checked.
public class KeyPickup : MonoBehaviour
{
    // Optional sound that plays when the key is picked up.
    [SerializeField] AudioClip pickupSound;
    // Which objective on the list this crosses off (0 is the first one).
    [SerializeField] int objectiveNumber = 2;

    // Runs when something walks into the trigger.
    private void OnTriggerEnter(Collider other)
    {
        // Only the player has a PlayerInventory, so anything else is ignored.
        PlayerInventory inventory = other.GetComponent<PlayerInventory>();
        if (inventory == null) { return; }

        inventory.PickUpKey();

        // Cross "Find the head custodian's key" off the objective list.
        ObjectiveTracker objectives = FindAnyObjectByType<ObjectiveTracker>();
        if (objectives != null) { objectives.CompleteObjective(objectiveNumber); }

        // PlayClipAtPoint keeps playing even after the key is destroyed.
        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        }

        Destroy(gameObject);
    }
}
