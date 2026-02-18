using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MultiSceneLoader : MonoBehaviour
{
    public string sceneA = "XRRoot";
    public string sceneB = "UIScene";

    public Vector3 sceneAOffset = new Vector3(0, 0, 1.5f);
    public Vector3 sceneBOffset = new Vector3(1.0f, 0, 1.5f);

    IEnumerator Start()
    {
        // Load both scenes additively
        AsyncOperation loadA = SceneManager.LoadSceneAsync(sceneA, LoadSceneMode.Additive);
        AsyncOperation loadB = SceneManager.LoadSceneAsync(sceneB, LoadSceneMode.Additive);

        yield return loadA;
        yield return loadB;

        // Get the loaded scenes
        Scene sA = SceneManager.GetSceneByName(sceneA);
        Scene sB = SceneManager.GetSceneByName(sceneB);

        // Position their root objects in AR space
        PositionSceneRoot(sA, sceneAOffset);
        PositionSceneRoot(sB, sceneBOffset);
    }

    void PositionSceneRoot(Scene scene, Vector3 offset)
    {
        if (!scene.isLoaded) return;

        // Use the AR camera as reference (XREAL uses Unity Camera)
        Transform cam = Camera.main.transform;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            root.transform.position = cam.position + cam.forward * offset.z + cam.right * offset.x + cam.up * offset.y;
            root.transform.LookAt(cam);
        }
    }
}