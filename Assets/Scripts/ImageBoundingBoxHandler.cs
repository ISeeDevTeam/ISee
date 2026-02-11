using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageBoundingBoxHandler : MonoBehaviour
{
    [SerializeField] private ARTrackedImageManager trackedImageManager;
    [SerializeField] private GameObject boundingBoxPrefab;

    private void OnEnable() => trackedImageManager.trackablesChanged.AddListener(OnTrackablesChanged);
    private void OnDisable() => trackedImageManager.trackablesChanged.RemoveListener(OnTrackablesChanged);

    private void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        // Handle newly detected images
        foreach (var trackedImage in args.added)
        {
            UpdateBoundingBox(trackedImage);
        }

        // Update position/scale of existing images
        foreach (var trackedImage in args.updated)
        {
            UpdateBoundingBox(trackedImage);
        }
    }

    private void UpdateBoundingBox(ARTrackedImage trackedImage)
    {
        if (trackedImage.trackingState == TrackingState.Tracking)
        {
            // The trackedImage GameObject itself is positioned at the center of the image.
            // We can scale our visual to match the 'size' property from the Reference Library.
            trackedImage.transform.localScale = new Vector3(trackedImage.size.x, 1f, trackedImage.size.y);
            
            // If you use a prefab in the Manager, it's already a child. 
            // If not, you can manually instantiate/enable a 'frame' object here.
        }
    }
}