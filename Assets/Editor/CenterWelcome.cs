using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Centers the object named "welcome" on the main menu
// Runs once when the script compiles/loads, and from the Tools menu
public static class CenterWelcome
{
    [InitializeOnLoadMethod]
    static void AutoRun()
    {
        EditorApplication.delayCall += () => Center(false);
    }

    [MenuItem("Tools/Center Welcome Text")]
    static void MenuRun()
    {
        Center(true);
    }

    static void Center(bool log)
    {
        int count = 0;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded)
                continue;

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.ToLowerInvariant() != "welcome")
                        continue;

                    CenterObject(t);
                    EditorSceneManager.MarkSceneDirty(scene);
                    count++;
                }
            }
        }

        if (count > 0)
            Debug.Log("CenterWelcome: centered " + count + " object(s) named welcome. Save the scene (Ctrl+S).");
        else if (log)
            Debug.LogWarning("CenterWelcome: no object named welcome found in the open scenes.");
    }

    static void CenterObject(Transform t)
    {
        var rt = t as RectTransform;
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            return;
        }

        // 3D text (TextMesh) in the scene: put it in the middle of the camera view
        var cam = Camera.main;
        if (cam != null)
        {
            t.position = cam.transform.position + cam.transform.forward * 5f;
            t.rotation = cam.transform.rotation;
        }
    }
}
