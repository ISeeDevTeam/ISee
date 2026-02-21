using UnityEngine;
using UnityEngine.UI;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using OpenCVForUnity.UnityIntegration;
using OpenCVForUnity.UnityUtils;

namespace Unity.XR.XREAL.Samples
{
    public class FaceDetectionRGB : MonoBehaviour
    {
        [SerializeField]
        private RawImage m_OutputImage;

        private XREALRGBCameraTexture m_RGBCameraTexture;
        private CascadeClassifier m_FaceCascade;

        private Mat m_YUV420Mat;
        private Mat m_RGBMat;
        private MatOfRect m_Faces;

        private Texture2D m_OutputTexture;
        private int m_FrameCount = 0;

        void Start()
        {
            // IMPORTANT: use the existing instance created by ARFoundationCameraSample
            m_RGBCameraTexture = Object.FindAnyObjectByType<XREALRGBCameraTexture>();
            if (m_RGBCameraTexture == null)
            {
                Debug.LogError("FaceDetectionRGB: No XREALRGBCameraTexture found. Add ARFoundationCameraSample to the scene.");
                enabled = false;
                return;
            }

            string cascadePath = System.IO.Path.Combine(
                Application.streamingAssetsPath,
                "haarcascade_frontalface_default.xml"
            );

            m_FaceCascade = new CascadeClassifier(cascadePath);
            m_Faces = new MatOfRect();
        }

        void Update()
        {
            m_FrameCount++;
            if (m_FrameCount % 2 != 0) return; // ~30 FPS

            var yuvTextures = m_RGBCameraTexture.GetYUVFormatTextures();

            if (yuvTextures == null || yuvTextures.Length < 3)
                return;

            Texture2D yTex = yuvTextures[0] as Texture2D;
            Texture2D uTex = yuvTextures[1] as Texture2D;
            Texture2D vTex = yuvTextures[2] as Texture2D;

            if (yTex == null || uTex == null || vTex == null)
                return;

            int width = yTex.width;
            int height = yTex.height;

            // Allocate once
            if (m_YUV420Mat == null)
            {
                m_YUV420Mat = new Mat(height + height / 2, width, CvType.CV_8UC1);
                m_RGBMat = new Mat(height, width, CvType.CV_8UC3);

                m_OutputTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
                m_OutputImage.texture = m_OutputTexture;
            }

            // Convert textures to Mats
            Mat yMat = new Mat(height, width, CvType.CV_8UC1);
            Mat uMat = new Mat(height / 2, width / 2, CvType.CV_8UC1);
            Mat vMat = new Mat(height / 2, width / 2, CvType.CV_8UC1);

            Utils.texture2DToMat(yTex, yMat);
            Utils.texture2DToMat(uTex, uMat);
            Utils.texture2DToMat(vTex, vMat);

            // Pack into I420 layout: Y | U | V
            int ySize = width * height;
            int uvSize = (width / 2) * (height / 2);

            byte[] yData = new byte[ySize];
            byte[] uData = new byte[uvSize];
            byte[] vData = new byte[uvSize];

            yMat.get(0, 0, yData);
            uMat.get(0, 0, uData);
            vMat.get(0, 0, vData);

            m_YUV420Mat.put(0, 0, yData);
            m_YUV420Mat.put(height, 0, uData);
            m_YUV420Mat.put(height + height / 4, 0, vData);

            // Convert YUV → RGB
            Imgproc.cvtColor(m_YUV420Mat, m_RGBMat, Imgproc.COLOR_YUV2RGB_I420);

            // Face detection
            Mat gray = new Mat();
            Imgproc.cvtColor(m_RGBMat, gray, Imgproc.COLOR_RGB2GRAY);

            m_Faces.release();
            m_Faces = new MatOfRect();

            m_FaceCascade.detectMultiScale(
                gray,
                m_Faces,
                1.1,
                3,
                0,
                new Size(50, 50),
                new Size(500, 500)
            );

            foreach (var face in m_Faces.toArray())
            {
                Imgproc.rectangle(
                    m_RGBMat,
                    new Point(face.x, face.y),
                    new Point(face.x + face.width, face.y + face.height),
                    new Scalar(0, 255, 0),
                    3
                );
            }

            // Push to texture
            // Utils.matToTexture2D(m_RGBMat, m_OutputTexture);
            Debug.Log("Updating output texture with detected faces");
            OpenCVMatUtils.MatToTexture2D(m_RGBMat, m_OutputTexture);
        }

        void OnDestroy()
        {
            m_YUV420Mat?.Dispose();
            m_RGBMat?.Dispose();
            m_Faces?.Dispose();
            m_FaceCascade?.Dispose();
        }
    }
}