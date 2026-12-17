using UnityEngine;
using UnityEngine.SceneManagement;

// main menu. start night loads the game scene, quit game closes the game
public class MainMenu : MonoBehaviour
{
    public string nightSceneName = "night 1";

    void Start()
    {
        //make sure the mouse is free for the buttons
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
    }

    //start night button
    public void StartNight()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(nightSceneName);
    }

    //quit game button
    public void QuitGame()
    {
#if UNITY_EDITOR
        //stops play mode when testing in the editor
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
