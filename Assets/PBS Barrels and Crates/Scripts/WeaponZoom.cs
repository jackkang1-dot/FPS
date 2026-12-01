using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using StarterAssets;

public class WeaponZoom : MonoBehaviour
{
    // The CinemachineCamera on the PlayerFollowCamera object (a Scene object).
    [SerializeField] CinemachineCamera fpsCamera;
    // The first-person controller on the Player.
    [SerializeField] FirstPersonController fpsController;

    // Zoomed Out values should match the camera and controller settings.
    [SerializeField] float zoomedOutFOV = 40f;
    [SerializeField] float zoomedInFOV = 20f;
    [SerializeField] float zoomedOutSensitivity = 1f;
    [SerializeField] float zoomedInSensitivity = 0.4f;

    InputAction zoomAction;
    bool zoomedInToggle = false;

    void Awake()
    {
        zoomAction = new InputAction("Zoom", InputActionType.Button);
        zoomAction.AddBinding("<Mouse>/rightButton");
        zoomAction.AddBinding("<Gamepad>/leftTrigger");
    }

    void OnEnable()
    {
        zoomAction.Enable();
    }

    void OnDisable()
    {
        zoomAction.Disable();
        // Leaving the weapon (switching away) must not leave the camera zoomed in.
        SetZoom(false);
    }

    void OnDestroy()
    {
        zoomAction.Dispose();
    }

    void Update()
    {
        if (zoomAction.WasPressedThisFrame())
        {
            SetZoom(!zoomedInToggle);
        }
    }

    // A smaller Field of View zooms in. Looking slows down to make aiming easier.
    private void SetZoom(bool zoomedIn)
    {
        zoomedInToggle = zoomedIn;

        if (fpsCamera != null)
        {
            fpsCamera.Lens.FieldOfView = zoomedIn ? zoomedInFOV : zoomedOutFOV;
        }
        if (fpsController != null)
        {
            fpsController.RotationSpeed = zoomedIn ? zoomedInSensitivity : zoomedOutSensitivity;
        }
    }
}
