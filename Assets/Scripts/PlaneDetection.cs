using UnityEngine;
using UnityEngine.XR.ARFoundation;
// using UnityEngine.XR.ARSubsystems;

public class PlaneDetection : MonoBehaviour
{
    private ARPlaneManager _arPlaneManager;

    /// <summary>
    /// Caches the ARPlaneManager component from this GameObject.
    /// </summary>
    void Start()
    {
        /* <summary>Snippet: cache ARPlaneManager dependency required for runtime plane iteration.</summary> */
        _arPlaneManager = GetComponent<ARPlaneManager>();
        /* <summary>Snippet: emit initialization error when ARPlaneManager is missing.</summary> */
        if (_arPlaneManager == null)
        {
            Debug.LogError("ARPlaneManager component not found on the GameObject.");
        }
    }

    /// <summary>
    /// Logs detected plane IDs while the AR plane subsystem is running.
    /// </summary>
    void Update()
    {
        /* <summary>Snippet: guard against inactive or unavailable plane subsystem before iterating trackables.</summary> */
        // Check if the manager or session is actually active
        if (_arPlaneManager == null || _arPlaneManager.subsystem == null || !_arPlaneManager.subsystem.running)
        {
            Debug.LogWarning("ARPlaneManager component not found on the GameObject.");
            return;
        }
        /* <summary>Snippet: iterate tracked planes and log each plane identifier.</summary> */
        foreach (ARPlane plane in _arPlaneManager.trackables)
        {
            // Perform actions with detected planes
            Debug.Log($"Detected plane: {plane.trackableId}");
        }
    }
}