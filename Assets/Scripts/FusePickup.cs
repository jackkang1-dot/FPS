using UnityEngine;

// Lets the player pick up the fuse by walking into it.
// The fuse needs a collider with Is Trigger checked.
public class FusePickup : MonoBehaviour
{
    // Optional sound that plays when the fuse is picked up.
    [SerializeField] AudioClip pickupSound;
    // Which objective on the list this crosses off (0 is the first one).
    [SerializeField] int objectiveNumber = 0;

    // Runs when something walks into the trigger.
    private void OnTriggerEnter(Collider other)
    {
        // Only the player has a PlayerInventory, so anything else is ignored.
        PlayerInventory inventory = other.GetComponent<PlayerInventory>();
        if (inventory == null) { return; }

        inventory.PickUpFuse();

        // Cross "Find the missing fuse" off the objective list.
        ObjectiveTracker objectives = FindAnyObjectByType<ObjectiveTracker>();
        if (objectives != null) { objectives.CompleteObjective(objectiveNumber); }

        // PlayClipAtPoint keeps playing even after the fuse is destroyed.
        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        }

        Destroy(gameObject);
    }
}
