using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class PlaneDetection : MonoBehaviour
{
    private ARPlaneManager arPlaneManager;

    void Start()
    {
        arPlaneManager = GetComponent<ARPlaneManager>();
    }

    void Update()
    {
        foreach (ARPlane plane in arPlaneManager.trackables)
        {
            // Perform actions with detected planes
            Debug.Log($"Detected plane: {plane.trackableId}");
        }
    }
}