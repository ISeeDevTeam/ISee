using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class TrackedImageInfoManager : MonoBehaviour
{
    [SerializeField] 
    private ARTrackedImageManager trackedImageManager;
    
    // Assign pre-made XRReferenceImageLibrary via Inspector
    public XRReferenceImageLibrary myLibrary;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        CreateTrackedImageManager();
    }

    void CreateTrackedImageManager()
    {
        if (myLibrary == null)
        {
            Debug.LogError("Reference Image Library is not assigned.");
            return;
        }
        
        // Add ARTrackedImageManager component to the GameObject
        // It will initially disable itself if there is no reference image library assigned
        // ARTrackedImageManager trackedImageManager = gameObject.AddComponent<ARTrackedImageManager>();
        
        // Assign the reference image library
        trackedImageManager.referenceLibrary = myLibrary;
        
        // Re-enable the manager now that it has a valid library
        trackedImageManager.enabled = true;
        
        Debug.Log("ARTrackedImageManager created and assigned the reference image library at runtime.");
    }

    // Deprecated (AR Foundation 6.x)
    // void OnEnable() => mTrackedImageManager.trackedImagesChanged += OnChanged;
    // void OnDisable() => mTrackedImageManager.trackedImagesChanged -= OnChanged;

    // NOTE: trackablesChanged is a public event, not a settable property
    void OnEnable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackablesChanged.AddListener(OnChanged);
    }

    void OnDisable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackablesChanged.RemoveListener(OnChanged);
    }

    private void OnChanged(ARTrackablesChangedEventArgs<ARTrackedImage> eventArgs)
    {
        foreach (var newImage in eventArgs.added)
        {
            // Handle added event
            Debug.Log($"Added image: {newImage.referenceImage.name}");
        }

        foreach (var updatedImage in eventArgs.updated)
        {
            // Handle updated event
        }

        foreach (var removedImage in eventArgs.removed)
        {
            // Handle removed event
        }
    }
    
}