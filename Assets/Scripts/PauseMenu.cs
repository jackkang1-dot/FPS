using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using StarterAssets;

// Pauses the game when the player presses Escape, and shows a menu to resume, go back to the main menu, or quit.
// It goes on the Player, next to DeathHandler.
public class PauseMenu : MonoBehaviour
{
    // The canvas with the Paused message and buttons. It starts hidden.
    [SerializeField] Canvas pauseCanvas;
    // The main menu's place in the Build Profile's Scene List (MainMenu is 0, the level is 1).
    [SerializeField] int mainMenuBuildIndex = 0;

    // The Input System action that listens for the pause button.
    InputAction pauseAction;
    // True while the pause menu is open.
    bool isPaused = false;
    // The gun in the player's hands when the game paused, so it can be turned back on.
    Weapon pausedWeapon;
    // Turned off while paused so the number keys and scroll wheel can't switch guns.
    WeaponSwitcher weaponSwitcher;
    // Turned off while paused so the camera can't turn behind the pause menu.
    FirstPersonController fpsController;
    // Told not to re-lock the mouse while paused, even if the player switches windows and back.
    StarterAssetsInputs starterInputs;

    // Runs once when the object loads.
    void Awake()
    {
        // Create the pause action and bind it to the Escape key and the gamepad Start button.
        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");
    }

    // An input action does nothing until it's enabled.
    void OnEnable()
    {
        pauseAction.Enable();
    }

    void OnDisable()
    {
        pauseAction.Disable();
    }

    // Dispose() releases the resources the input action holds.
    void OnDestroy()
    {
        pauseAction.Dispose();
    }

    // Runs once when the game starts.
    void Start()
    {
        pauseCanvas.enabled = false;
        weaponSwitcher = GetComponentInChildren<WeaponSwitcher>();
        fpsController = GetComponent<FirstPersonController>();
        starterInputs = GetComponent<StarterAssetsInputs>();
    }

    // Runs once per frame.
    void Update()
    {
        if (!pauseAction.WasPressedThisFrame()) { return; }

        if (isPaused)
        {
            ResumeGame();
        }
        // The Game Over and Level Complete screens also freeze time, so don't open the pause menu on top of them.
        else if (Time.timeScale > 0)
        {
            PauseGame();
        }
    }

    // Freezes the game and shows the pause menu.
    void PauseGame()
    {
        isPaused = true;
        pauseCanvas.enabled = true;

        // Freeze the game so the raptors stop moving.
        Time.timeScale = 0;

        // Time.timeScale doesn't stop sounds, so pause every sound in the game too.
        AudioListener.pause = true;

        // Stop the camera from turning while the menu is open.
        if (fpsController != null) { fpsController.enabled = false; }
        if (starterInputs != null) { starterInputs.cursorLocked = false; }

        // Turn off the gun so clicking the buttons doesn't fire it.
        pausedWeapon = GetComponentInChildren<Weapon>();
        if (pausedWeapon != null) { pausedWeapon.enabled = false; }
        if (weaponSwitcher != null) { weaponSwitcher.enabled = false; }

        // Unlock and show the mouse so the player can click the buttons.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Hook this to the Resume button's On Click (). Pressing Escape again does the same thing.
    public void ResumeGame()
    {
        isPaused = false;
        pauseCanvas.enabled = false;
        Time.timeScale = 1;
        AudioListener.pause = false;

        // Let the camera turn again.
        if (fpsController != null) { fpsController.enabled = true; }
        if (starterInputs != null) { starterInputs.cursorLocked = true; }

        // Turn the gun and weapon switching back on.
        if (pausedWeapon != null) { pausedWeapon.enabled = true; }
        if (weaponSwitcher != null) { weaponSwitcher.enabled = true; }

        // Lock and hide the mouse again for gameplay.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Hook this to the Main Menu button's On Click ().
    public void LoadMainMenu()
    {
        Time.timeScale = 1;
        AudioListener.pause = false;
        SceneManager.LoadScene(mainMenuBuildIndex);
    }

    // Hook this to the Quit button's On Click (). Only works in a built game.
    public void QuitGame()
    {
        Application.Quit();
    }
}
