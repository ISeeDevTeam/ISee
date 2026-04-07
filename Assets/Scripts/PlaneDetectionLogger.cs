using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class PlaneDetectionLogger : MonoBehaviour
{
    private ARPlaneManager planeManager;

    /// <summary>
    /// Retrieves and caches the ARPlaneManager on this GameObject.
    /// </summary>
    void Awake()
    {
        /* <summary>Snippet: cache ARPlaneManager reference once during component initialization.</summary> */
        planeManager = GetComponent<ARPlaneManager>();
    }

    /// <summary>
    /// Subscribes to plane change events while this component is enabled.
    /// </summary>
    void OnEnable()
    {
        /* <summary>Snippet: subscribe to ARFoundation plane change callbacks while enabled.</summary> */
        planeManager.planesChanged += OnPlanesChanged;
    }

    /// <summary>
    /// Unsubscribes from plane change events when this component is disabled.
    /// </summary>
    void OnDisable()
    {
        /* <summary>Snippet: unsubscribe from plane events to avoid callbacks on disabled objects.</summary> */
        planeManager.planesChanged -= OnPlanesChanged;
    }

    /// <summary>
    /// Handles AR plane change notifications and logs newly added planes.
    /// </summary>
    /// <param name="args">Plane collections added, updated, and removed for this frame.</param>
    void OnPlanesChanged(ARPlanesChangedEventArgs args)
    {
        /* <summary>Snippet: log each newly added ARPlane for verification and debugging.</summary> */
        foreach (var plane in args.added)
        {
            Debug.Log($"[PROOFER] New Plane Detected! ID: {plane.trackableId}");
        }
    }
}
