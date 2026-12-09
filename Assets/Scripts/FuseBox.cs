using TMPro;
using UnityEngine;

// Step one of getting the power back. When the player walks up with the fuse, it goes in,
// and then the Generator can be restarted.
// Needs a second collider with Is Trigger checked, bigger than the box.
public class FuseBox : MonoBehaviour
{
    // Lights that turn on once the fuse is in, such as dim emergency lights in the electrical room.
    // The script turns them off when the game starts.
    [SerializeField] GameObject[] fuseLights;
    // On-screen text used to tell the player what to do.
    [SerializeField] TextMeshProUGUI messageText;
    // Optional sound that plays when the fuse goes in.
    [SerializeField] AudioClip fuseSound;
    // Which objective on the list this crosses off (0 is the first one).
    [SerializeField] int objectiveNumber = 1;
    // A hidden raptor that charges the player the moment the fuse goes in. It starts switched off.
    [SerializeField] GameObject ambushRaptor;
    // Where that raptor appears (an empty object by the hole in the fence).
    [SerializeField] Transform ambushSpawnPoint;

    // True once the fuse is in, so it can only be installed once.
    private bool isFuseInstalled = false;

    // Runs once when the game starts.
    void Start()
    {
        SetLights(fuseLights, false);
        ShowMessage("");
    }

    // Lets the Generator ask whether the fuse is in yet.
    public bool IsFuseInstalled()
    {
        return isFuseInstalled;
    }

    // Runs when something walks into the trigger around the box.
    private void OnTriggerEnter(Collider other)
    {
        if (isFuseInstalled) { return; }

        // Only the player has a PlayerInventory, so anything else is ignored.
        PlayerInventory inventory = other.GetComponent<PlayerInventory>();
        if (inventory == null) { return; }

        if (inventory.HasFuse())
        {
            inventory.UseFuse();
            InstallFuse(other.transform);
        }
        else
        {
            ShowMessage("The fuse is missing.");
        }
    }

    // Runs when something walks back out of the trigger. Clears the message.
    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerInventory>() == null) { return; }
        ShowMessage("");
    }

    // Everything that happens when the fuse goes in. "player" is whoever walked up with the fuse.
    private void InstallFuse(Transform player)
    {
        isFuseInstalled = true;
        ShowMessage("Fuse installed. Restart the generator.");

        // Cross "Install the fuse in the fuse box" off the objective list.
        ObjectiveTracker objectives = FindAnyObjectByType<ObjectiveTracker>();
        if (objectives != null) { objectives.CompleteObjective(objectiveNumber); }

        SetLights(fuseLights, true);

        if (fuseSound != null)
        {
            AudioSource.PlayClipAtPoint(fuseSound, transform.position);
        }

        SpringAmbush(player);
    }

    // Moves the hidden raptor to its spawn point, switches it on, and sends it after the player.
    private void SpringAmbush(Transform player)
    {
        if (ambushRaptor == null || ambushSpawnPoint == null) { return; }

        // Put it at the spawn point facing the player, then switch it on.
        ambushRaptor.transform.position = ambushSpawnPoint.position;
        Vector3 toPlayer = player.position - ambushSpawnPoint.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.01f) { ambushRaptor.transform.rotation = Quaternion.LookRotation(toPlayer); }
        ambushRaptor.SetActive(true);

        // OnDamageTaken() is what makes a raptor chase you when it gets shot.
        // Calling it here makes this one charge right away.
        EnemyScript raptor = ambushRaptor.GetComponent<EnemyScript>();
        if (raptor != null) { raptor.OnDamageTaken(); }
    }

    // Turns a whole group of lights on or off.
    private void SetLights(GameObject[] lights, bool isOn)
    {
        foreach (GameObject lightObject in lights)
        {
            if (lightObject != null) { lightObject.SetActive(isOn); }
        }
    }

    // Changes the on-screen message. Does nothing if no text is assigned.
    private void ShowMessage(string message)
    {
        if (messageText != null) { messageText.text = message; }
    }
}
