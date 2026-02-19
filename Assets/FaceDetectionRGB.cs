using UnityEngine;
using UnityEngine.UI;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityUtils;

namespace Unity.XR.XREAL.Samples
{
    public class FaceDetectionRGB : MonoBehaviour
    {
        [SerializeField]
        private RawImage m_OutputImage; // assign in Inspector

        private XREALRGBCameraTexture m_RGBCameraTexture;
        private CascadeClassifier m_FaceCascade;
        private Mat m_GrayMat;
        private Mat m_RGBAMat;
        private MatOfRect m_Faces;
        private Texture2D m_OutputTexture;
        private int m_FrameCount = 0;

        void Start()
        {
            m_RGBCameraTexture = XREALRGBCameraTexture.CreateSingleton();
        
            string cascadePath = System.IO.Path.Combine(
                Application.streamingAssetsPath,
                "haarcascade_frontalface_default.xml"
            );
        
            Debug.Log($"[FaceDetection] Loading cascade from: {cascadePath}");
            m_FaceCascade = new CascadeClassifier(cascadePath);
        
            if (m_FaceCascade.empty())
            {
                Debug.LogError("[FaceDetection] Cascade file failed to load! Check StreamingAssets folder.");
            }
            else
            {
                Debug.Log("[FaceDetection] Cascade loaded successfully.");
            }
        
            m_Faces = new MatOfRect();
        }

        void Update()
        {
            m_FrameCount++;
            if (m_FrameCount % 4 != 0) return;

            var yuvTextures = m_RGBCameraTexture.GetYUVFormatTextures();
            Texture2D yTex = yuvTextures[0] as Texture2D;
            if (yTex == null) return;

            // Initialize mats and output texture once we know the size
            if (m_GrayMat == null)
            {
                m_GrayMat = new Mat(yTex.height, yTex.width, CvType.CV_8UC1);
                m_RGBAMat = new Mat(yTex.height, yTex.width, CvType.CV_8UC4);
                m_OutputTexture = new Texture2D(yTex.width, yTex.height, TextureFormat.RGBA32, false);
                if (m_OutputImage != null)
                    m_OutputImage.texture = m_OutputTexture;
            }

            // Y plane to grayscale mat for detection
            Utils.texture2DToMat(yTex, m_GrayMat);

            // Convert grayscale to RGBA so we can draw colored rectangles
            Imgproc.cvtColor(m_GrayMat, m_RGBAMat, Imgproc.COLOR_GRAY2RGBA);

            // Detect faces
            m_FaceCascade.detectMultiScale(
                m_GrayMat,
                m_Faces,
                scaleFactor: 1.1,
                minNeighbors: 3,
                flags: 0,
                minSize: new Size(50, 50),
                maxSize: new Size(500, 500)
            );

            // Draw green rectangle around each face
            OpenCVForUnity.CoreModule.Rect[] faces = m_Faces.toArray();
            foreach (var face in faces)
            {
                Imgproc.rectangle(
                    m_RGBAMat,
                    new Point(face.x, face.y),
                    new Point(face.x + face.width, face.y + face.height),
                    new Scalar(0, 255, 0, 255), // green
                    3
                );
            }

            // Write result to texture and display it
            Utils.matToTexture2D(m_RGBAMat, m_OutputTexture);
        }

        void OnDestroy()
        {
            m_FaceCascade?.Dispose();
            m_GrayMat?.Dispose();
            m_RGBAMat?.Dispose();
            m_Faces?.Dispose();
        }
    }
}