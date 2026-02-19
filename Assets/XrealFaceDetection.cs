using UnityEngine;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityUtils;

public class XrealFaceDetection : MonoBehaviour
{
    // This will appear in the Inspector
    public Renderer displayRenderer;

    // Internal variables
    private Texture2D cameraTexture;
    private CascadeClassifier faceCascade;

    void Start()
    {
        // Load Haar Cascade
        string cascadePath = Utils.getFilePath("haarcascade_frontalface_default.xml");
        faceCascade = new CascadeClassifier(cascadePath);

        // TEMP: Create a placeholder texture until XREAL camera is connected
        cameraTexture = new Texture2D(640, 480, TextureFormat.RGB24, false);

        // Fill placeholder with gray
        Color32[] pixels = new Color32[cameraTexture.width * cameraTexture.height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(128, 128, 128, 255);

        cameraTexture.SetPixels32(pixels);
        cameraTexture.Apply();

        // Assign placeholder to the renderer
        if (displayRenderer != null)
            displayRenderer.material.mainTexture = cameraTexture;
    }

    void Update()
    {
        if (cameraTexture == null)
            return;

        // Convert Texture2D → Mat
        Mat mat = new Mat(cameraTexture.height, cameraTexture.width, CvType.CV_8UC3);
        Utils.texture2DToMat(cameraTexture, mat);

        // Convert to grayscale
        Mat gray = new Mat();
        Imgproc.cvtColor(mat, gray, Imgproc.COLOR_RGB2GRAY);

        // Detect faces
        MatOfRect faces = new MatOfRect();
        faceCascade.detectMultiScale(gray, faces, 1.1, 3, 0);

        // Draw rectangles
        foreach (var face in faces.toArray())
        {
            Imgproc.rectangle(mat, face.tl(), face.br(), new Scalar(255, 0, 0), 2);
        }

        // Convert Mat → Texture2D
        Utils.matToTexture2D(mat, cameraTexture);

        // Update display
        if (displayRenderer != null)
            displayRenderer.material.mainTexture = cameraTexture;
    }
}
