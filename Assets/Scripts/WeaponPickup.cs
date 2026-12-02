using UnityEngine;
using TMPro;

// Gives the player a new weapon (the lever-action rifle) when they walk into the pickup.
// It goes on the display rifle in the armory, which needs a collider with Is Trigger checked.
public class WeaponPickup : MonoBehaviour
{
    // The real, working rifle. It's set up like the other guns, but it waits under
    // PlayerCameraRoot (switched off) instead of under Weapons until it's picked up.
    [SerializeField] GameObject weaponToGive;
    // The Weapons object on the Player (the one with the WeaponSwitcher script).
    [SerializeField] Transform weaponsParent;
    // The on-screen message text (the same MessageText the fuse box and generator use).
    [SerializeField] TextMeshProUGUI messageText;
    // How long the pickup message stays on screen, in seconds.
    [SerializeField] float messageTime = 3f;
    // Optional sound that plays when the rifle is picked up.
    [SerializeField] AudioClip pickupSound;

    // Runs when something walks into the trigger.
    private void OnTriggerEnter(Collider other)
    {
        // Only the player should be able to pick up the rifle.
        if (!other.CompareTag("Player")) { return; }

        // The WeaponSwitcher treats every child of Weapons as a weapon,
        // so moving the rifle under Weapons is what adds it to the player's guns.
        // SetParent keeps the rifle's position, so it stays where you placed it in the player's hands.
        weaponToGive.transform.SetParent(weaponsParent);

        // Keep it put away until the player switches to it.
        weaponToGive.SetActive(false);

        if (messageText != null)
        {
            messageText.text = "Picked up a .45-70 lever-action rifle. Press 2 to switch to it.";
        }

        // PlayClipAtPoint keeps playing even after the pickup is gone.
        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        }

        // Hide the display rifle and turn off its trigger so it can only be picked up once.
        foreach (Renderer part in GetComponentsInChildren<Renderer>())
        {
            part.enabled = false;
        }
        GetComponent<Collider>().enabled = false;

        // Clear the message after a few seconds.
        Invoke("ClearMessage", messageTime);
    }

    // Clears the message, then removes the pickup.
    private void ClearMessage()
    {
        if (messageText != null)
        {
            messageText.text = "";
        }

        Destroy(gameObject);
    }
}
