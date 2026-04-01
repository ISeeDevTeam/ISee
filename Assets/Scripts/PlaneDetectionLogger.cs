using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class PlaneDetectionLogger : MonoBehaviour
{
    private ARPlaneManager planeManager;

    void Awake()
    {
        planeManager = GetComponent<ARPlaneManager>();
    }

    void OnEnable()
    {
        planeManager.planesChanged += OnPlanesChanged;
    }

    void OnDisable()
    {
        planeManager.planesChanged -= OnPlanesChanged;
    }

    /// <summary>
    /// Handles AR plane change notifications and logs newly added planes.
    /// </summary>
    /// <param name="args">Plane collections added, updated, and removed for this frame.</param>
    void OnPlanesChanged(ARPlanesChangedEventArgs args)
    {
        foreach (var plane in args.added)
        {
            Debug.Log($"[PROOFER] New Plane Detected! ID: {plane.trackableId}");
        }
    }
}
