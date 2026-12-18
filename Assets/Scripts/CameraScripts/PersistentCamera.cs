using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps the camera alive across scenes only when a target scene doesn't provide its own Main Camera.
/// Prevents duplicate Cameras / AudioListeners when transitioning between Entry, MainMenu, and generated levels.
/// </summary>
public class PersistentCamera : MonoBehaviour
{
    private static PersistentCamera instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Destroy persistent camera if we return to MainMenu or load a scene that already brings its own Camera
        if (GameManager.Instance != null && GameManager.Instance.IsMenuScene(scene.name))
        {
            instance = null;
            Destroy(gameObject);
            return;
        }

        Camera[] allCams = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        if (allCams.Length > 1)
        {
            foreach (Camera c in allCams)
            {
                if (c.gameObject != gameObject && c.CompareTag("MainCamera"))
                {
                    // The newly loaded scene already has its own MainCamera — remove this persistent one cleanly
                    instance = null;
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
}
