using UnityEngine;

// A door that swings open when the player walks up to it. Works like LockedDoor, minus the key.
// Goes on the door itself (the part that moves). It finds the hinge edge on its own,
// so it works even if the model's pivot is in the middle of the door.
// Needs a collider with Is Trigger checked, bigger than the door, so the player can walk into it,
// plus a normal collider so the player can't walk through it while it's closed.
public class Door : MonoBehaviour
{
    // How far the door swings open, in degrees.
    [SerializeField] float openAngle = 90f;
    // How fast the door swings, in degrees per second.
    [SerializeField] float openSpeed = 120f;
    // Check this if the door swings from the wrong edge.
    [SerializeField] bool hingeOnOtherSide = false;
    // Optional sound when the door opens.
    [SerializeField] AudioClip openSound;

    // The point the door swings around, and a point on the edge across from it.
    private Vector3 hinge;
    private Vector3 freeEdge;
    // How far the door should end up swinging, and how far it has swung so far.
    private float targetAngle = 0f;
    private float currentAngle = 0f;
    // True once the door has been opened.
    private bool isOpen = false;

    // Runs once when the game starts.
    void Start()
    {
        // A door inside a stretched (scaled) parent would warp while it swings,
        // so unhook it from its parent first. Its size and position stay exactly the same.
        transform.SetParent(null, true);

        // Use the door's own size to find its two side edges.
        Bounds b = GetComponent<MeshFilter>().sharedMesh.bounds;
        bool widthAlongX = b.size.x >= b.size.z;
        Vector3 sideA = widthAlongX ? new Vector3(b.min.x, b.center.y, b.center.z) : new Vector3(b.center.x, b.center.y, b.min.z);
        Vector3 sideB = widthAlongX ? new Vector3(b.max.x, b.center.y, b.center.z) : new Vector3(b.center.x, b.center.y, b.max.z);

        hinge = transform.TransformPoint(hingeOnOtherSide ? sideB : sideA);
        freeEdge = transform.TransformPoint(hingeOnOtherSide ? sideA : sideB);
    }

    // Runs once per frame. Swings the door a little further each frame until it's fully open.
    void Update()
    {
        if (!isOpen || currentAngle == targetAngle) { return; }

        float nextAngle = Mathf.MoveTowards(currentAngle, targetAngle, openSpeed * Time.deltaTime);
        transform.RotateAround(hinge, Vector3.up, nextAngle - currentAngle);
        currentAngle = nextAngle;
    }

    // Runs when something walks into the trigger around the door.
    private void OnTriggerEnter(Collider other)
    {
        if (isOpen) { return; }

        // Only the player has a PlayerInventory, so anything else is ignored.
        if (other.GetComponent<PlayerInventory>() == null) { return; }

        // Swing away from the player: try both directions and keep the one that ends up farther from them.
        Vector3 player = other.transform.position;
        Vector3 openOneWay = SwingPoint(freeEdge, openAngle);
        Vector3 openOtherWay = SwingPoint(freeEdge, -openAngle);
        targetAngle = FlatDistance(openOneWay, player) >= FlatDistance(openOtherWay, player) ? openAngle : -openAngle;
        isOpen = true;

        // Turn off the door's solid collider once it starts opening, so the open door can never block the player.
        foreach (Collider c in GetComponents<Collider>())
        {
            if (!c.isTrigger) { c.enabled = false; }
        }

        if (openSound != null)
        {
            AudioSource.PlayClipAtPoint(openSound, transform.position);
        }
    }

    // Where a point ends up after swinging around the hinge by an angle.
    private Vector3 SwingPoint(Vector3 point, float angle)
    {
        return hinge + Quaternion.AngleAxis(angle, Vector3.up) * (point - hinge);
    }

    // Distance between two points, ignoring height.
    private float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
