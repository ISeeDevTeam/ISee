using UnityEngine;
using UnityEngine.XR.ARFoundation;
// using UnityEngine.XR.ARSubsystems;

public class PlaneDetection : MonoBehaviour
{
    private ARPlaneManager _arPlaneManager;

    void Start()
    {
        _arPlaneManager = GetComponent<ARPlaneManager>();
        if (_arPlaneManager == null)
        {
            Debug.LogError("ARPlaneManager component not found on the GameObject.");
        }
    }

    void Update()
    {
        // Check if the manager or session is actually active
        if (_arPlaneManager == null || _arPlaneManager.subsystem == null || !_arPlaneManager.subsystem.running)
        {
            Debug.LogWarning("ARPlaneManager component not found on the GameObject.");
            return;
        }
        foreach (ARPlane plane in _arPlaneManager.trackables)
        {
            // Perform actions with detected planes
            Debug.Log($"Detected plane: {plane.trackableId}");
        }
    }
}