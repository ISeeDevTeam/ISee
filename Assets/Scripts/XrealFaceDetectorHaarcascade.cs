using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityUtils;

namespace Unity.XR.XREAL.Samples
{
    public class ARFoundationFaceDetection : MonoBehaviour
    {
        [Header("AR Foundation")]
        [SerializeField]
        private ARCameraManager m_CameraManager;

        [Header("Output")]
        [SerializeField]
        private RawImage m_OutputImage;

        [Header("Face Detection")]
        [SerializeField]
        private string m_CascadeFileName = "haarcascade_frontalface_default.xml";

        private Texture2D m_OutputTexture;

        private Mat m_YUV420Mat;
        private Mat m_RGBMat;
        private Mat m_GrayMat;
        private MatOfRect m_Faces;
        private CascadeClassifier m_FaceCascade;

        private bool m_Initialized = false;
        private int m_FrameCount = 0;

        void OnEnable()
        {
            if (m_CameraManager != null)
                m_CameraManager.frameReceived += OnCameraFrameReceived;

            string cascadePath = System.IO.Path.Combine(
                Application.streamingAssetsPath,
                m_CascadeFileName
            );

            m_FaceCascade = new CascadeClassifier(cascadePath);
            m_Faces = new MatOfRect();
        }

        void OnDisable()
        {
            if (m_CameraManager != null)
                m_CameraManager.frameReceived -= OnCameraFrameReceived;

            m_YUV420Mat?.Dispose();
            m_RGBMat?.Dispose();
            m_GrayMat?.Dispose();
            m_Faces?.Dispose();
            m_FaceCascade?.Dispose();
        }

        void OnCameraFrameReceived(ARCameraFrameEventArgs args)
        {
            // Simple frame throttling (~30 FPS if device is 60 FPS)
            m_FrameCount++;
            if (m_FrameCount % 2 != 0)
                return;

            if (!m_CameraManager.TryAcquireLatestCpuImage(out XRCpuImage image))
                return;

            ProcessCameraImage(image);
            image.Dispose();
        }

        void ProcessCameraImage(XRCpuImage image)
        {
            // ARFoundation on XREAL: YUV_420_888 with 3 planes
            if (image.planeCount < 3)
                return;

            int width = image.width;
            int height = image.height;

            if (!m_Initialized)
            {
                // I420 buffer: Y (h) + U (h/2) + V (h/2) → total h * 3/2
                m_YUV420Mat = new Mat(height + height / 2, width, CvType.CV_8UC1);
                m_RGBMat = new Mat(height, width, CvType.CV_8UC3);
                m_GrayMat = new Mat(height, width, CvType.CV_8UC1);

                m_OutputTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
                m_OutputImage.texture = m_OutputTexture;
                
                // NOTE: LocalScale and Pivot manipulation removed. 
                // Please set Scale Y to -1 and Pivot Y to 0.5 in the Unity Inspector.

                m_Initialized = true;
            }

            var planeY = image.GetPlane(0);
            var planeU = image.GetPlane(1);
            var planeV = image.GetPlane(2);

            int ySize = width * height;
            int uvWidth = width / 2;
            int uvHeight = height / 2;
            int uvSize = uvWidth * uvHeight;

            byte[] yData = new byte[ySize];
            byte[] uData = new byte[uvSize];
            byte[] vData = new byte[uvSize];

            planeY.data.CopyTo(yData);
            planeU.data.CopyTo(uData);
            planeV.data.CopyTo(vData);

            // Pack into I420 layout: Y | U | V
            m_YUV420Mat.put(0, 0, yData);
            m_YUV420Mat.put(height, 0, uData);
            m_YUV420Mat.put(height + height / 4, 0, vData);

            // I420 → RGB
            Imgproc.cvtColor(m_YUV420Mat, m_RGBMat, Imgproc.COLOR_YUV2RGB_I420);
            
            // MANDATORY FLIP: Flips pixels vertically so OpenCV sees the face right-side up.
            Core.flip(m_RGBMat, m_RGBMat, 0);

            // Optional: upscale for better detection (comment out if too heavy)
            Imgproc.resize(m_RGBMat, m_RGBMat, new Size(), 2.0, 2.0, Imgproc.INTER_LINEAR);

            // Grayscale + equalize
            Imgproc.cvtColor(m_RGBMat, m_GrayMat, Imgproc.COLOR_RGB2GRAY);
            Imgproc.equalizeHist(m_GrayMat, m_GrayMat);

            // Detect faces
            m_Faces.release();
            m_Faces = new MatOfRect();

            m_FaceCascade.detectMultiScale(
                m_GrayMat,
                m_Faces,
                1.1,
                3,
                0,
                new Size(80, 80),   // adjust if needed
                new Size()
            );

            var faces = m_Faces.toArray();
            Debug.LogWarning("Faces detected: " + faces.Length);

            foreach (var face in faces)
            {
                Imgproc.rectangle(
                    m_RGBMat,
                    new Point(face.x, face.y),
                    new Point(face.x + face.width, face.y + face.height),
                    new Scalar(0, 255, 0),
                    3
                );
            }

            // Downscale back to original size for UI display
            Mat resized = new Mat(height, width, CvType.CV_8UC3);
            Imgproc.resize(m_RGBMat, resized, new Size(width, height));

            // Push processed data back to the Texture
            Utils.matToTexture2D(resized, m_OutputTexture);
            resized.Dispose();
        }
    }
}