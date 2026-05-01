using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Unity.XR.XREAL.Samples
{
    /// <summary>
    /// Links Canvas UI Toggles to detection scripts (like CarDetector, FaceDetector).
    /// Place this on your UI Canvas or a dedicated UI Manager GameObject.
    /// </summary>
    public class DetectionUIManager : MonoBehaviour
    {
        [System.Serializable]
        public class DetectorTogglePair
        {
            [Tooltip("Name of the detector for organization in the inspector")]
            public string detectorName;
            
            [Tooltip("Drag the GameObject from the Hierarchy that has the detector script attached.")]
            public GameObject targetGameObject;

            [Tooltip("Optional: The exact class name of the script (e.g. 'FaceDetector'). Use this if you have multiple different detectors on the exact same GameObject.")]
            public string scriptClassName;
            
            [Tooltip("The UI Toggle that controls this detector")]
            public Toggle uiToggle;
        }

        [Header("Detection Controls")]
        [Tooltip("Assign your detector GameObjects and their corresponding UI toggles here.")]
        public List<DetectorTogglePair> detectorToggles = new List<DetectorTogglePair>();

        void Start()
        {
            // Initialize each toggle based on the starting state of the detector script
            foreach (var pair in detectorToggles)
            {
                if (pair.uiToggle != null && pair.targetGameObject != null)
                {
                    Behaviour targetBehavior = null;

                    // If a specific class name is provided, look for that exact component
                    if (!string.IsNullOrEmpty(pair.scriptClassName))
                    {
                        targetBehavior = pair.targetGameObject.GetComponent(pair.scriptClassName) as Behaviour;
                    }
                    else
                    {
                        // Otherwise, fallback to the first IDetector it finds on the GameObject
                        var detectorComponent = pair.targetGameObject.GetComponent<IDetector>();
                        targetBehavior = detectorComponent as Behaviour;
                    }

                    if (targetBehavior != null)
                    {
                        // Set the UI toggle to match the initial enabled state of the script
                        pair.uiToggle.SetIsOnWithoutNotify(targetBehavior.enabled);

                        // Add listener to update the script state when the toggle is flipped
                        pair.uiToggle.onValueChanged.AddListener((isOn) =>
                        {
                            targetBehavior.enabled = isOn;
                            Debug.Log($"[DetectionUIManager] {pair.detectorName ?? targetBehavior.GetType().Name} set to: {isOn}");
                        });
                    }
                    else
                    {
                        Debug.LogWarning($"[DetectionUIManager] Could not find a valid detector Behaviour on {pair.targetGameObject.name}. Check the script class name.");
                    }
                }
            }
        }
    }
}
