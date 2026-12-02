using UnityEngine;
using UnityEngine.SceneManagement;

// Runs the buttons on the main menu. It goes on an empty Game Session object in the MainMenu Scene.
public class MainMenu : MonoBehaviour
{
    // The game level's place in the Build Profile's Scene List (MainMenu is 0, the level is 1).
    [SerializeField] int levelBuildIndex = 1;

    // Runs once when the menu loads.
    private void Start()
    {
        // Coming back from the game, time may still be paused, so start it again.
        Time.timeScale = 1;

        // The cursor has to show on every menu so the player can click the buttons.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Connected to the Play button's On Click ().
    public void PlayGame()
    {
        // Hide the cursor for gameplay, then load the level.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene(levelBuildIndex);
    }

    // Connected to the Quit button's On Click ().
    // Recall that quitting doesn't do anything in the Editor, and only works in the built game.
    public void QuitGame()
    {
        Application.Quit();
    }
}
