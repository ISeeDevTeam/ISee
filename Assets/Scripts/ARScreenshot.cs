using System.Collections;
using UnityEngine;
using System.IO;

public class ARScreenshot : MonoBehaviour
{
    public Camera targetCamera; // Assign your AR camera (XR Origin camera)

    [ContextMenu("Take Screenshot")]
    public void TakeScreenshot()
    {
        StartCoroutine(Capture());
    }

    private IEnumerator Capture()
    {
        yield return new WaitForEndOfFrame();

        // Create a texture the size of the screen
        Texture2D tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);

        // Read screen contents into the texture
        tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        tex.Apply();

        // Encode to PNG
        byte[] png = tex.EncodeToPNG();
        Destroy(tex);

        // Save to Android Pictures folder
        string folder = Path.Combine(Application.persistentDataPath, "Screenshots");
        Directory.CreateDirectory(folder);

        string filename = $"screenshot_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
        string path = Path.Combine(folder, filename);

        File.WriteAllBytes(path, png);

        Debug.Log($"Screenshot saved to: {path}");
    }
}