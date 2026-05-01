using UnityEngine;

public class DualDisplayManager : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("Displays connected: " + Display.displays.Length);
        
        // Display.displays[0] is the primary, default display and is always ON.
        // It should be targeted by the UI Camera (Target Display 1).
        
        // Check if additional displays are available (like XREAL glasses) and activate them.
        if (Display.displays.Length > 1)
        {
            // Activate the secondary display.
            // In Unity, this corresponds to Target Display 2.
            Display.displays[1].Activate();
            Debug.Log("Activated secondary display (XREAL Glasses).");
        }
        
        // Optional snippet if more than 2 displays are somehow connected
        if (Display.displays.Length > 2)
        {
            Display.displays[2].Activate();
        }
    }
}

