using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.Collections;

using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.UnityUtils;
using OpenCVForUnity.ObjdetectModule;

public class XrealFaceDetection : MonoBehaviour
{
    [Header("AR Foundation")]
    public ARCameraManager cameraManager;

    [Header("HUD Overlay")]
    public RectTransform hud;   // UI element that follows the face

    [Header("OpenCV")]
    CascadeClassifier faceCascade;

    int camWidth;
    int camHeight;

    void Start()
    {
        // Load Haar Cascade from StreamingAssets
        string path = Utils.getFilePath("haarcascade_frontalface_default.xml");
        faceCascade = new CascadeClassifier(path);

        if (faceCascade.empty())
            Debug.LogError("Failed to load Haar Cascade!");

        Debug.Log("Face detector loaded.");
    }

    void Update()
    {
        if (cameraManager == null)
            return;

        if (!cameraManager.TryAcquireLatestCpuImage(out XRCpuImage cpuImage))
            return;

        using (cpuImage)
        {
            camWidth = cpuImage.width;
            camHeight = cpuImage.height;

            Texture2D tex = ConvertCpuImageToTexture(cpuImage);
            if (tex == null) return;

            Mat mat = ConvertTextureToMat(tex);
            DetectFaces(mat);
        }
    }

    // ---------------------------------------------------------
    // Convert XREAL CPU image → Texture2D
    // ---------------------------------------------------------
    Texture2D ConvertCpuImageToTexture(XRCpuImage cpuImage)
    {
        var conversionParams = new XRCpuImage.ConversionParams
        {
            inputRect = new RectInt(0, 0, cpuImage.width, cpuImage.height),
            outputDimensions = new Vector2Int(cpuImage.width, cpuImage.height),
            outputFormat = TextureFormat.RGBA32,
            transformation = XRCpuImage.Transformation.None
        };

        int size = cpuImage.GetConvertedDataSize(conversionParams);
        var buffer = new NativeArray<byte>(size, Allocator.Temp);

        cpuImage.Convert(conversionParams, buffer);

        Texture2D tex = new Texture2D(cpuImage.width, cpuImage.height, TextureFormat.RGBA32, false);
        tex.LoadRawTextureData(buffer);
        tex.Apply();

        buffer.Dispose();
        return tex;
    }

    // ---------------------------------------------------------
    // Convert Texture2D → OpenCV Mat (BGR)
    // ---------------------------------------------------------
    Mat ConvertTextureToMat(Texture2D tex)
    {
        Mat rgba = new Mat(tex.height, tex.width, CvType.CV_8UC4);
        Utils.texture2DToMat(tex, rgba);

        Mat bgr = new Mat();
        Imgproc.cvtColor(rgba, bgr, Imgproc.COLOR_RGBA2BGR);

        return bgr;
    }

    // ---------------------------------------------------------
    // FACE DETECTION
    // ---------------------------------------------------------
    void DetectFaces(Mat bgr)
    {
        Mat gray = new Mat();
        Imgproc.cvtColor(bgr, gray, Imgproc.COLOR_BGR2GRAY);
        Imgproc.equalizeHist(gray, gray);

        MatOfRect faces = new MatOfRect();
        faceCascade.detectMultiScale(
            gray,
            faces,
            1.1,
            3,
            0,
            new Size(80, 80),
            new Size()
        );

        var faceArray = faces.toArray();
        if (faceArray.Length > 0)
        {
            // Use the first detected face
            HandleHUDOverlay(faceArray[0]);
        }
    }

    // ---------------------------------------------------------
    // HUD OVERLAY POSITIONING
    // ---------------------------------------------------------
    void HandleHUDOverlay(OpenCVForUnity.CoreModule.Rect face)
    {
        // Normalize face rect
        float x = face.x / (float)camWidth;
        float y = face.y / (float)camHeight;
        float w = face.width / (float)camWidth;
        float h = face.height / (float)camHeight;

        // Convert to screen space
        float screenX = x * Screen.width;
        float screenY = (1f - y) * Screen.height;

        // Position the top-left corner
        hud.position = new Vector2(screenX, screenY);

        // Resize the bounding box
        hud.sizeDelta = new Vector2(
            w * Screen.width,
            h * Screen.height
        );
    }

}
