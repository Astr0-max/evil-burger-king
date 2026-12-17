using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// death screen overlay. shown when the player dies (shotgun self shot or zombie touch)
public class DeathScreen : MonoBehaviour
{
    [Header("UI")]
    public GameObject overlay;          //the full screen background with the title and buttons
    public Button restartButton;
    public Button menuButton;

    [Header("Menu")]
    public string menuSceneName = "";   //scene loaded by the menu button, set later

    public static DeathScreen Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        if (overlay != null) overlay.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    //called by playermvt when the death fall animation ends
    public static void Show()
    {
        if (Instance == null)
        {
            Debug.LogWarning("DeathScreen: no DeathScreen component in the scene.");
            return;
        }

        Instance.ShowOverlay();
    }

    public void ShowOverlay()
    {
        if (overlay != null) overlay.SetActive(true);

        //free the mouse so the buttons can be clicked
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    //restart night button
    public void RestartNight()
    {
        Time.timeScale = 1f;

        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex >= 0)
            SceneManager.LoadScene(active.buildIndex);
        else
            SceneManager.LoadScene(active.name);
    }

    //menu button. the menu screen is added later
    public void GoToMenu()
    {
        if (!string.IsNullOrEmpty(menuSceneName))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
            return;
        }

        Debug.Log("DeathScreen: menu button clicked (menu screen not built yet)");
    }
}
