using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Put this on the player camera.
// Press N: the NVG_Goggles child moves down to the eyes, then hides.
// The screen switches to the white phosphor night vision look with the 3 hole mask.
// Press N again: night vision turns off and the goggles move back up.
public class NVGController : MonoBehaviour
{
    [Header("Controls")]
    public KeyCode toggleKey = KeyCode.N;

    [Header("Goggles animation")]
    [Tooltip("The NVG_Goggles object. It should be a child of the camera.")]
    public Transform goggles;
    [Tooltip("Seconds the goggles need to move down to the eyes.")]
    public float moveDuration = 0.45f;
    [Tooltip("Local position in front of the camera eyes where the center of the goggles ends up.")]
    public Vector3 eyeLocalPosition = new Vector3(-0.005f, 0f, 0.05f);
    [Tooltip("Rest pose of the goggles on the head (local to the camera). Used when the goggles start in the world as a pickup.")]
    public Vector3 restLocalPosition = new Vector3(-0.005f, 0.529f, 0.267f);
    public Vector3 restLocalEuler = new Vector3(-45.601f, 3.615f, -1.996f);
    [Tooltip("Local rotation (euler angles) of the goggles on the eyes. 0,0,0 makes them straight with the camera.")]
    public Vector3 eyeLocalEuler = Vector3.zero;
    [Tooltip("How far forward the goggles move during the animation, so they do not go through the head.")]
    public float arcForward = 0.14f;

    [Header("Sound")]
    [Tooltip("Sound played when the NVG turns on. Add your clip here in the Inspector.")]
    public AudioClip nvgOnSound;
    [Range(0f, 1f)] public float soundVolume = 1f;

    [Header("Night vision look")]
    [Range(1f, 25f)] public float gain = 7f;
    public Color phosphorColor = new Color(0.55f, 0.82f, 1f, 1f);
    [Range(0f, 3f)] public float glow = 1.1f;
    [Range(0f, 1f)] public float noise = 0.10f;
    [Range(0.1f, 1f)] public float centerHoleRadius = 0.44f;
    [Range(0.1f, 1f)] public float sideHoleRadius = 0.40f;
    [Range(0.3f, 1.5f)] public float sideHoleOffset = 0.81f;

    Camera cam;
    playermvt player;
    Vector3 startLocalPosition;
    Quaternion startLocalRotation;
    Vector3 eyePosePosition;      //goggles origin position when the center sits on the eyes
    bool gogglesFound;
    bool equipped;                //the goggles are on the player (picked up)
    bool isOn;
    bool moving;

    GameObject overlay;
    RawImage view;
    Material nvgMaterial;
    RenderTexture screenRT;
    Camera displayHelper;
    AudioSource audioSource;
    bool savedFog;
    bool fogSaved;

    public bool Equipped { get { return equipped; } }

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        player = GetComponentInParent<playermvt>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;   //2D sound, it is your own NVG

        if (goggles == null && cam != null)
        {
            Transform t = cam.transform.Find("NVG_Goggles");
            if (t == null)
            {
                // fallback: any child with nvg in the name
                foreach (Transform child in cam.transform)
                {
                    if (child.name.ToLowerInvariant().Contains("nvg"))
                    {
                        t = child;
                        break;
                    }
                }
            }
            goggles = t;
        }

        if (goggles != null)
        {
            gogglesFound = true;

            if (cam != null && goggles.IsChildOf(cam.transform))
            {
                //the goggles are already on the camera in the scene
                equipped = true;
                startLocalPosition = goggles.localPosition;
                startLocalRotation = goggles.localRotation;
            }
            else
            {
                //the goggles are a pickup in the world. they are not worn yet.
                equipped = false;
                startLocalPosition = restLocalPosition;
                startLocalRotation = Quaternion.Euler(restLocalEuler);
            }

            ComputeEyePose();
        }
        else
        {
            Debug.LogWarning("NVGController: no NVG_Goggles found under the camera.");
        }
    }

    //the model rotates around its origin, not around its middle.
    //find the middle of the model, so the script can put that middle on the eyes.
    void ComputeEyePose()
    {
        Vector3 localCenter = Vector3.zero;
        Renderer[] renderers = goggles.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            localCenter = goggles.InverseTransformPoint(b.center);
        }

        //localCenter is in model units, convert it with the goggles scale
        Vector3 scaledCenter = Vector3.Scale(localCenter, goggles.localScale);
        Quaternion eyeRot = Quaternion.Euler(eyeLocalEuler);
        eyePosePosition = eyeLocalPosition - eyeRot * scaledCenter;
    }

    //called by NVGPickup when the player picks up the goggles in the world
    public void Equip(playermvt newPlayer, Transform worldGoggles = null)
    {
        if (equipped) return;
        if (worldGoggles != null) goggles = worldGoggles;
        if (goggles == null || cam == null) return;

        if (newPlayer != null) player = newPlayer;

        //the goggles must not block the player or the gun after they go on the camera
        foreach (Collider c in goggles.GetComponentsInChildren<Collider>())
            c.enabled = false;

        goggles.SetParent(cam.transform, false);
        goggles.localPosition = startLocalPosition;
        goggles.localRotation = startLocalRotation;
        gogglesFound = true;
        ComputeEyePose();
        equipped = true;

        StartCoroutine(PutOn());
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (equipped && (player == null || !player.dead))
                Toggle();
        }

        if (isOn)
            SyncViewSize();
    }

    void Toggle()
    {
        if (moving) return;

        if (!isOn) StartCoroutine(PutOn());
        else StartCoroutine(TakeOff());
    }

    //sets position and rotation for one moment of the animation, k = 0..1
    void SetGogglesPose(Vector3 fromPos, Vector3 toPos, Quaternion fromRot, Quaternion toRot, float k)
    {
        //move forward a bit in the middle of the motion
        Vector3 pos = Vector3.Lerp(fromPos, toPos, k);
        pos += Vector3.forward * (Mathf.Sin(k * Mathf.PI) * arcForward);
        goggles.localPosition = pos;

        //turn the goggles straight to the eye pose, around their own axis (no side roll)
        goggles.localRotation = Quaternion.Slerp(fromRot, toRot, k);
    }

    IEnumerator PutOn()
    {
        moving = true;

        if (nvgOnSound != null && audioSource != null)
            audioSource.PlayOneShot(nvgOnSound, soundVolume);

        if (gogglesFound)
        {
            if (!goggles.gameObject.activeSelf) goggles.gameObject.SetActive(true);

            //start from where the goggles are now in the scene
            Vector3 from = goggles.localPosition;
            Quaternion fromRot = goggles.localRotation;
            Vector3 to = eyePosePosition;
            Quaternion toRot = Quaternion.Euler(eyeLocalEuler);

            SetGogglesPose(from, to, fromRot, toRot, 0f);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, moveDuration);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                SetGogglesPose(from, to, fromRot, toRot, k);
                yield return null;
            }

            goggles.localPosition = to;
            goggles.localRotation = toRot;

            // hide the goggles so they do not block the view
            goggles.gameObject.SetActive(false);
        }

        isOn = true;
        EnableNightVision();
        moving = false;
    }

    IEnumerator TakeOff()
    {
        moving = true;

        isOn = false;
        DisableNightVision();

        if (gogglesFound)
        {
            Vector3 from = eyePosePosition;
            Quaternion fromRot = Quaternion.Euler(eyeLocalEuler);
            Vector3 to = startLocalPosition;
            Quaternion toRot = startLocalRotation;

            goggles.localPosition = from;
            goggles.localRotation = fromRot;
            goggles.gameObject.SetActive(true);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, moveDuration);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                SetGogglesPose(from, to, fromRot, toRot, k);
                yield return null;
            }

            goggles.localPosition = to;
            goggles.localRotation = toRot;
        }

        moving = false;
    }

    void EnableNightVision()
    {
        if (cam == null) return;

        EnsureOverlay();
        if (overlay == null) return;

        EnsureRenderTexture();
        view.texture = screenRT;
        cam.targetTexture = screenRT;
        EnableDisplayHelper();
        overlay.SetActive(true);

        //fog is too bright with the NVG gain, so turn it off while the NVG is on
        if (!fogSaved)
        {
            savedFog = RenderSettings.fog;
            fogSaved = true;
        }
        RenderSettings.fog = false;
    }

    void DisableNightVision()
    {
        if (cam != null && cam.targetTexture == screenRT)
            cam.targetTexture = null;

        if (displayHelper != null)
            displayHelper.gameObject.SetActive(false);

        if (overlay != null)
            overlay.SetActive(false);

        //put the fog back as it was
        if (fogSaved)
        {
            RenderSettings.fog = savedFog;
            fogSaved = false;
        }
    }

    // The main camera renders into the night vision texture so it no longer draws to the screen
    // Unity then shows "Display 1 No cameras rendering" sooo
    //  helper camera draws only black to the screen The NVG overlay canvas covers it
    void EnableDisplayHelper()
    {
        if (displayHelper == null)
        {
            GameObject helperGO = new GameObject("NVG Display Helper");
            helperGO.transform.SetParent(transform, false);
            displayHelper = helperGO.AddComponent<Camera>();
            displayHelper.clearFlags = CameraClearFlags.SolidColor;
            displayHelper.backgroundColor = Color.black;
            displayHelper.cullingMask = 0;
            displayHelper.depth = -100;
            displayHelper.allowHDR = false;
            displayHelper.allowMSAA = false;
            displayHelper.useOcclusionCulling = false;
        }

        if (!displayHelper.gameObject.activeSelf)
            displayHelper.gameObject.SetActive(true);
    }

    // keeps the render texture the same size as the game window
    void SyncViewSize()
    {
        if (screenRT == null || view == null || cam == null) return;

        int w = Mathf.Max(1, Screen.width);
        int h = Mathf.Max(1, Screen.height);

        if (screenRT.width != w || screenRT.height != h)
        {
            EnsureRenderTexture();
            view.texture = screenRT;
            cam.targetTexture = screenRT;
        }
    }

    void EnsureOverlay()
    {
        if (overlay != null) return;

        Shader sh = Resources.Load<Shader>("NVGWhitePhosphor");
        if (sh == null) sh = Shader.Find("Hidden/NVG/WhitePhosphor");
        if (sh == null)
        {
            Debug.LogWarning("NVGController: shader NVGWhitePhosphor was not found.");
            return;
        }

        nvgMaterial = new Material(sh);
        nvgMaterial.name = "NVG Material (runtime)";
        ApplyMaterialSettings();

        overlay = new GameObject("NVG Overlay");

        Canvas canvas = overlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // behind the HUD, death screen and win screen

        GameObject viewGO = new GameObject("NVG View");
        viewGO.transform.SetParent(overlay.transform, false);

        view = viewGO.AddComponent<RawImage>();
        view.raycastTarget = false;
        view.material = nvgMaterial;

        RectTransform rect = view.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        overlay.SetActive(false);
    }

    void EnsureRenderTexture()
    {
        int w = Mathf.Max(1, Screen.width);
        int h = Mathf.Max(1, Screen.height);

        if (screenRT != null && screenRT.width == w && screenRT.height == h) return;

        if (cam != null && cam.targetTexture == screenRT)
            cam.targetTexture = null;

        if (screenRT != null)
        {
            screenRT.Release();
            Destroy(screenRT);
        }

        screenRT = new RenderTexture(w, h, 24, RenderTextureFormat.Default);
        screenRT.name = "NVG Screen";
        screenRT.Create();

        if (nvgMaterial != null)
            nvgMaterial.SetFloat("_Aspect", (float)w / h);
    }

    void ApplyMaterialSettings()
    {
        if (nvgMaterial == null) return;

        nvgMaterial.SetFloat("_Gain", gain);
        nvgMaterial.SetColor("_PhosphorColor", phosphorColor);
        nvgMaterial.SetFloat("_Glow", glow);
        nvgMaterial.SetFloat("_Noise", noise);
        nvgMaterial.SetFloat("_CenterRadius", centerHoleRadius);
        nvgMaterial.SetFloat("_SideRadius", sideHoleRadius);
        nvgMaterial.SetFloat("_SideOffset", sideHoleOffset);
    }

    void OnDestroy()
    {
        if (cam != null && screenRT != null && cam.targetTexture == screenRT)
            cam.targetTexture = null;

        if (fogSaved)
            RenderSettings.fog = savedFog;

        if (displayHelper != null) Destroy(displayHelper.gameObject);
        if (overlay != null) Destroy(overlay);
        if (nvgMaterial != null) Destroy(nvgMaterial);
        if (screenRT != null)
        {
            screenRT.Release();
            Destroy(screenRT);
        }
    }
}
