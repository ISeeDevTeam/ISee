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
        
        // Handle physical removal from the session
        foreach (var trackedImage in args.removed)
        {
            // In ARF 6, if trackedImage itself doesn't show .gameObject, 
            // it's likely already being destroyed by the Manager, 
            // but you can safely ignore this loop if your Update logic handles states.
            
        }
    }

    private void UpdateBoundingBox(ARTrackedImage trackedImage)
    {
        // If state is 'Tracking', show the box. 
        // If state is 'Limited' or 'None' (moved away), hide the box.
        bool isActive = trackedImage.trackingState == TrackingState.Tracking;
    
        // Toggle the visibility of the visual prefab
        trackedImage.gameObject.SetActive(isActive);

        if (isActive)
        {
            // Ensure the visual is lying flat and sized correctly
            // Unity 6 scales the parent ARTrackedImage automatically 
            // based on your Physical Size in the Library.
            trackedImage.transform.localScale = new Vector3(trackedImage.size.x, 1f, trackedImage.size.y);
        }
    }
}