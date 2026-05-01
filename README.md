# iSee

# Development Team:
Tracey Tran, Karina Kendre, Jimmy Chen, Mason Malach

# Summary:
The iSee application is a software developed for the XREAL One Pro smart glasses. The software is used to assist drivers and allow a more hands-free drive, away from direct use of one's smartphone. The application will have a multitude of features such as taking first-person screenshot(s) through the lenses of the driver's eye of the environment. Following this, it analyzes the pictures for a few items. First of all, it scans for license plates, reads them, and references them with a database of local emergency alert license plates. The software does this to assist drivers and local law enforcement to find and answer emergency alerts in a more timely fashion. Secondly, it analyzes each image for signs of wildlife, pedestrians, construction zones, and car accidents. If any of these are found in the image, a relevant alert is displayed on the glasses to help warn the driver of potentially unseen hazards. In addition, the software will alert to all other drivers in their local area using the software to be careful for the same hazard.

In addition to its primary function, the software also incorporates AI assistant to allow the driver to easily find directions to a nearby location, or to change music on their playlist, all without having to remove their attention from the road in front of them.

# Key Features:
- Smart glasses image capturing and analyzing
- Image interpretation of license plates, pedestrians, traffic lights, stop signs, speed limit signs, and other cars
- License plate text comparison with emergency alert database
- Warnings to assist driver to be safe
- Danger zones to alert other drivers of risks in the area (TBD)
- Enable the smart glasses AI to pull up directions via Google/Apple Maps (TBD)
- Enable the smart glasses AI to change the song on a driver's phone (TBD)

# Link to Software Requirements Specification Document:
[iSee SRS Document](https://docs.google.com/document/d/1I5ajrVDYOb8le9FbNxRS8Db-u1cm9LfJMSuLkAiEbo0/edit?usp=sharing)

---

## Build & Deployment

### Prerequisites
- **Unity 6.3** or later (Editor for Windows/Mac)
- **Android SDK** and **Android NDK** configured in Unity
- **XREAL SDK** (local file reference: `D:/SDK/XREAL_SDK/package`)
- **Target Device**: XREAL One Pro with Beam Pro
- **Minimum SDK**: Android 10 (API level 29)

### Supported Hardware
- XREAL One Pro smart glasses
- XREAL eye accessory
- Beam Pro device

### Key Dependencies & Versions

#### Core Packages
| Package | Version | Purpose |
|---------|---------|---------|
| com.unity.xr.arcore | 6.3.3   | AR camera access and frame capture |
| com.unity.xr.openxr | 1.16.1  | XR runtime abstraction layer |
| com.unity.xr.management | 4.5.4   | XR plugin lifecycle management |
| com.unity.xr.interaction.toolkit | 3.3.1   | XR interaction and gesture handling |
| com.xreal.xr | 3.1.0   | XREAL hardware integration |

#### Computer Vision & ML
| Package | Version | Purpose |
|---------|---------|---------|
| com.unity.barracuda | 3.0.2 | Neural network inference backend |
| OpenCVForUnity | (external) | Image processing, Haar cascades, DNN support |

#### UI & Input
| Package | Version | Purpose |
|---------|---------|---------|
| com.unity.inputsystem | 1.18.0 | New input system for XR controllers |
| com.unity.ugui | 2.0.0 | Canvas, RawImage, UI overlays |
| com.unity.render-pipelines.universal | 17.3.0 | URP rendering for performance |

#### Development Tools
| Package | Version | Purpose |
|---------|---------|---------|
| com.unity.ide.rider | 3.0.39 | JetBrains Rider integration |
| com.unity.test-framework | 1.6.0 | Unit testing support |
| jp.keijiro.klak.testtools | 3.1.1 | Test utilities |

### Build Steps

#### 1. Editor Setup
```bash
# Clone or open the project in Unity 6.3+
# Open the ISee.sln in your IDE
# Let Unity import all packages from Packages/manifest.json
```

#### 2. Configure Build Settings
- **File > Build Settings**
- Set **Platform** to **Android**
- Set **Texture Compression** to **ASTC** (optimal for Beam Pro)
- Set **Graphics API** to **OpenGLES 3**
- Set **Minimum API Level** to **API level 29 (Android 10)**
- Set **Target API Level** to **API level 35** (or latest available)

#### 3. Player Settings Configuration
- **Project Settings > Player**
  - Set **Company Name**: ISee Development Team
  - Set **Product Name**: iSee
  - Set **Default Orientation**: Portrait
  - Enable **Depth Buffer** in Graphics
  - Disable unnecessary modules to reduce APK size

#### 4. Performance Optimization
- Set **Default Detection FPS** in `ArCameraProcessor` inspector to **10 FPS** (configurable in Inspector)
- Ensure **GPU Skinning** is disabled if not using skeletal meshes
- Use **Dynamic Resolution** in URP settings for adaptive performance

#### 5. Build for Android
```bash
# Use the Editor:
# File > Build Settings > Build (generates ISee.apk)
```

#### 6. Deploy to Device
```bash
# Using ADB (Android Debug Bridge)
# If haven't already, enable Developer Options and USB Debugging or Wireless Debugging (preferred) on the XREAL One Pro
# Pair the device with your development machine via ADB:
adb pair <BEAM_PRO_IP_ADDRESS>:PORT 

# Enter paring code from device after running "adb pair" command

adb connect <BEAM_PRO_IP_ADDRESS>:PORT
adb install <path-to-the-apk>/ISee.apk
```

### Running the Application

#### On XREAL One Pro / Beam Pro
1. **Ensure camera permissions** are granted:
   - Settings > Apps > Camera > Permissions > Camera
   - Settings > Apps > ISee > Permissions > Camera, Storage
2. **Launch ISee** from the application menu
3. **Enable detectors** via UI toggles:
   - Face Detection
   - Car Detection
   - Speed Sign Detection
   - License Plate Detection
   - etc.
4. **Point glasses at the environment** to start detection
5. **Observed alerts** appear as bounding boxes and popups on the glasses display
6. **Detected frames** are saved locally and optionally uploaded to Google Drive or AWS S3

#### Editor Testing (Development)
1. Open the project in Unity 6.3+
2. Create a test scene or open an existing AR Foundation scene
3. Assign a WebCam texture or AR camera source
4. Press **Play** to test detection in real-time
5. Toggle detectors on/off via the Inspector or runtime UI

### Troubleshooting

| Issue | Solution |
|-------|----------|
| Camera not initializing | Verify camera permissions in Android manifest; check AR Foundation setup |
| Haar cascade not found | Ensure cascade XML files (.xml) are in StreamingAssets folder |
| DNN model load fails | Check StreamingAssets for deploy.prototxt and .caffemodel files |
| Frame conversion errors | Verify YUV plane data accessibility on target camera format |
| S3 upload fails | Check AWS Cognito Identity Pool ID and region configuration |
| Low detection FPS | Reduce Detection FPS value in ArCameraProcessor or disable detectors |

### Version History

| Release | Date | Notes |
|---------|------|-------|
| v1.0 (Current) | May 2026 | Initial release: Haar cascade & DNN detectors, Google Drive integration |
| v0.9 | Apr 2026 | Beta: Core AR pipeline, multi-detector support |
| v0.5 | Feb 2026 | Prototype: Basic car and face detection |

### Recommended Project Structure
```
Assets/
├── Scripts/           # Detector and processor scripts
├── StreamingAssets/   # Model files (cascade XMLs, Caffe models)
├── Models/            # ONNX/pre-trained models (for YOLOv8)
├── Prefabs/           # Reusable UI and detector prefabs
├── Scenes/            # Main app scene, test scenes
└── Plugins/           # OpenCVForUnity, AWS SDK, etc.
```

### Additional Notes

- **OpenCVForUnity Integration**: Requires external import; ensure the package is correctly added to Packages folder
- **AI Inference / Sentis**: For YOLOv8 models, install via Package Manager: `com.unity.ai.inference`
- **Camera Permissions**: On Android 6+, request runtime permissions for camera and storage
- **Performance**: Frame processing defaults to 10 FPS; adjust in ArCameraProcessor inspector

[//]: # (- **Uploads**: Configure `GoogleDriveUploader` with a deployed Google Apps Script Web App URL)

[//]: # (- **AWS S3**: Populate `S3Uploader` fields with valid Cognito Identity Pool ID and bucket name)

---

## Quality Assurance & Testing

### Code Quality – SonarQube Analysis

![SonarQube Quality Gate Results](docs/sonarqube_results.png)

**Summary:**
The project has passed the SonarQube Quality Gate with an **A grade** overall. Key metrics are as follows:

| Metric | Result | Status |
|--------|--------|--------|
| **Quality Gate** | Passed | ✅ |
| **Vulnerabilities** | 0 Open Issues | A |
| **Bugs** | 0 Open Issues | A |
| **Code Smells** | 0 Open Issues | A |
| **Code Coverage** | 98.8% | ✅ Excellent |
| **Lines to Cover** | 167 lines | 98.8% Covered |
| **Duplications** | 0.0% | ✅ None |
| **Security Hotspots** | 0 | A |

**Analysis Notes:**
- The codebase exhibits high code quality with no detected vulnerabilities, bugs, or code smells.
- Code coverage is excellent at **98.8%**, indicating comprehensive testing across the codebase.
- Zero code duplication demonstrates clean, DRY (Don't Repeat Yourself) principles throughout the implementation.
- The small surface area (167 lines to cover) is due to the modular, interface-driven architecture where shared logic is properly abstracted.

---

### Unit Testing Results

![VSTest Unit Testing Results](docs/unit_testing_results.png)

**Summary:**
The project executes **20 unit tests** with a **100% pass rate**. Testing details are as follows:

| Test Metric | Result | Status |
|-------------|--------|--------|
| **Total Test Files** | 1 (ISeeNUnit.dll) | ✅ |
| **Tests Passed** | 20 | ✅ |
| **Tests Failed** | 0 | ✅ |
| **Tests Skipped** | 0 | ✅ |
| **Pass Rate** | 100% | ✅ |
| **Execution Duration** | 14 ms | ✅ Fast |
| **Line Coverage** | 98.8% | ✅ Excellent |
| **Branch Coverage** | 83.33% | ✅ Good |
| **Method Coverage** | 95.83% | ✅ Excellent |

**Test Suite Coverage:**
- The test suite is located in the `ISeeNUnit/` directory.
- All 20 tests execute in just **14 milliseconds**, demonstrating efficient test performance.
- **Line Coverage**: 98.8% ensures nearly all code paths are validated.
- **Branch Coverage**: 83.33% indicates thorough testing of conditional logic.
- **Method Coverage**: 95.83% shows comprehensive function-level testing.

**Key Testing Areas:**
- Detector initialization and frame processing
- Image conversion (YUV to RGB) pipelines
- Detection accuracy and filtering logic
- UI state management and event handling
- Cloud upload and storage integration

[//]: # (---)

[//]: # ()
[//]: # (### Continuous Integration / Continuous Deployment &#40;CI/CD&#41;)

[//]: # ()
[//]: # (The project uses automated testing and quality gates to ensure code reliability:)

[//]: # ()
[//]: # (- **Build Status**: Builds complete successfully with no errors or critical warnings.)

[//]: # (- **Test Automation**: Unit tests run automatically on each commit via the test pipeline.)

[//]: # (- **Code Analysis**: SonarQube analysis is performed to detect code smells, vulnerabilities, and maintain quality standards.)

[//]: # (- **Coverage Targets**: Minimum 90% line coverage enforced; project achieves 98.8%.)

[//]: # ()
[//]: # (---)

