using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// win screen overlay. shown when all clients of the night have left
public class WinScreen : MonoBehaviour
{
    [Header("UI")]
    public GameObject overlay;          //the full screen background with the title and buttons
    public Button menuButton;
    public Button playAgainButton;

    [Header("Menu")]
    public string menuSceneName = "main menu";

    [Header("Video (optional)")]
    public VideoPlayer videoPlayer;     //leave the clip empty if you dont want a video
    public AudioSource audioSource;     //optional music or sound for the win screen
    public AudioSource backgroundAudio; //restaurant music, muted while the win screen is open

    public static WinScreen Instance { get; private set; }

    Coroutine videoRoutine;

    void Awake()
    {
        Instance = this;
        if (overlay != null) overlay.SetActive(false);

        if (videoPlayer != null)
        {
            videoPlayer.errorReceived += OnVideoError;
            videoPlayer.playOnAwake = false;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;

        if (videoPlayer != null)
            videoPlayer.errorReceived -= OnVideoError;
    }

    void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogWarning("WinScreen video error: " + message);
    }

    //waits for the clip to be ready, then plays it
    //the video frames go to the RenderTexture set on the VideoPlayer, and the RawImage on the Video object shows it
    IEnumerator PlayVideoRoutine()
    {
        if (videoPlayer == null) yield break;

        if (videoPlayer.clip == null)
        {
            Debug.LogWarning("WinScreen: no video clip set on the Video object.");
            yield break;
        }

        videoPlayer.Stop();
        videoPlayer.Prepare();

        float waited = 0f;
        while (!videoPlayer.isPrepared && waited < 5f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!videoPlayer.isPrepared)
        {
            Debug.LogWarning("WinScreen: video is not ready. Check the Console for a video error.");
            yield break;
        }

        videoPlayer.Play();
    }

    void Update()
    {
        //debug: pressing / jumps straight to the win screen
        if (Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.KeypadDivide))
        {
            if (overlay == null || !overlay.activeSelf)
                ShowOverlay();
        }
    }

    //called by Gamemanager when the last client leaves
    public static void Show()
    {
        if (Instance == null)
        {
            Debug.LogWarning("WinScreen: no WinScreen component in the scene.");
            return;
        }

        Instance.ShowOverlay();
    }

    public void ShowOverlay()
    {
        if (overlay != null) overlay.SetActive(true);

        //stop the restaurant background music
        if (backgroundAudio != null) backgroundAudio.mute = true;

        //free the mouse so the buttons can be clicked
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        //start the video after the Video object is active
        if (videoRoutine != null) StopCoroutine(videoRoutine);
        videoRoutine = StartCoroutine(PlayVideoRoutine());

        //loop and volume come from the AudioSource settings in the editor
        if (audioSource != null && audioSource.clip != null)
            audioSource.Play();
    }

    //play again button
    public void PlayAgain()
    {
        Time.timeScale = 1f;

        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex >= 0)
            SceneManager.LoadScene(active.buildIndex);
        else
            SceneManager.LoadScene(active.name);
    }

    //head back to menu button
    public void GoToMenu()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(menuSceneName))
            SceneManager.LoadScene(menuSceneName);
    }
}
