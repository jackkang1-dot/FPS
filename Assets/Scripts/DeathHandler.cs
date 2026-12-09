using UnityEngine;
using UnityEngine.SceneManagement;
using StarterAssets;

// Shows the Game Over screen when the player dies. It goes on the Player, next to PlayerHealth.
public class DeathHandler : MonoBehaviour
{
    // The canvas with the Game Over message and buttons. It starts hidden.
    [SerializeField] Canvas gameOverCanvas;

    // Runs once when the game starts.
    void Start()
    {
        gameOverCanvas.enabled = false;

        // Turn sound back on whenever the level loads. HandleDeath() pauses it, and it stays paused between Scenes.
        AudioListener.pause = false;
    }

    // Called by PlayerHealth when the player's hit points reach zero.
    public void HandleDeath()
    {
        gameOverCanvas.enabled = true;

        // Freeze the game so the raptors stop moving.
        Time.timeScale = 0;

        // Time.timeScale doesn't stop sounds, so pause every sound in the game too.
        AudioListener.pause = true;

        // Turn off the gun so clicking the buttons doesn't fire it.
        Weapon weapon = GetComponentInChildren<Weapon>();
        if (weapon != null)
        {
            weapon.enabled = false;
        }

        // Unlock and show the mouse so the player can click the buttons.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // From the Week 17 handout: stop the camera from turning behind the Game Over screen,
        // and keep the controller from locking the mouse again if the player switches windows and back.
        GetComponent<FirstPersonController>().enabled = false;
        GetComponent<StarterAssetsInputs>().cursorLocked = false;
    }

    // Hook this to a Restart button's On Click ().
    // The scene must be in File > Build Profiles > Scene List.
    public void ReloadLevel()
    {
        Time.timeScale = 1;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Hook this to a Quit button's On Click (). Only works in a built game.
    public void QuitGame()
    {
        Application.Quit();
    }
}
