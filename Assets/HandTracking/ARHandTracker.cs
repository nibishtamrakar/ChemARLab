using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Tasks.Vision.HandLandmarker;

public class ARHandTracker : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ARCameraManager cameraManager;
    [SerializeField] private TextAsset handLandmarkerModel;
    [SerializeField] private HandGestureDetector gestureDetector;

    [Header("Tracking Settings")]
    [SerializeField] private float trackingFPS = 10f;
    [SerializeField] private int processingWidth = 640;
    [SerializeField] private int rotationDegrees = 90;

    private HandLandmarker handLandmarker;
    private HandLandmarkerResult result;
    private Texture2D cameraTexture;

    private float nextFrameTime;
    private long lastTimestamp = -1;
    private bool handVisible;

    private readonly Vector3[] landmarks = new Vector3[21];

    private void Start()
    {
        if (cameraManager == null ||
            handLandmarkerModel == null ||
            gestureDetector == null)
        {
            Debug.LogError("Hand tracker references are missing.");
            return;
        }

        try
        {
            var baseOptions = new BaseOptions(
                BaseOptions.Delegate.CPU,
                modelAssetBuffer: handLandmarkerModel.bytes
            );

            var options = new HandLandmarkerOptions(
                baseOptions,
                runningMode: RunningMode.VIDEO,
                numHands: 1,
                minHandDetectionConfidence: 0.5f,
                minHandPresenceConfidence: 0.5f,
                minTrackingConfidence: 0.5f
            );

            handLandmarker =
                HandLandmarker.CreateFromOptions(options);

            result = HandLandmarkerResult.Alloc(1);

            Debug.Log("MediaPipe initialized successfully!");
        }
        catch (Exception e)
        {
            Debug.LogError("MediaPipe initialization failed: " + e);
        }
    }

    private void Update()
    {
        if (handLandmarker == null)
            return;

        if (Time.unscaledTime < nextFrameTime)
            return;

        nextFrameTime = Time.unscaledTime +
            1f / Mathf.Max(trackingFPS, 1f);

        if (!cameraManager.TryAcquireLatestCpuImage(
            out XRCpuImage cpuImage))
        {
            ClearHand();
            return;
        }

        try
        {
            ProcessCameraImage(cpuImage);
        }
        catch (Exception e)
        {
            ClearHand();
            Debug.LogError("Hand tracking failed: " + e);
        }
        finally
        {
            cpuImage.Dispose();
        }
    }

    private void ProcessCameraImage(XRCpuImage cpuImage)
    {
        int width = Mathf.Min(processingWidth, cpuImage.width);

        int height = Mathf.Max(1, Mathf.RoundToInt(
            width * (float)cpuImage.height / cpuImage.width));

        var conversionParams = new XRCpuImage.ConversionParams
        {
            inputRect = new RectInt(
                0, 0, cpuImage.width, cpuImage.height),

            outputDimensions = new Vector2Int(width, height),

            outputFormat = TextureFormat.RGBA32,

            transformation = XRCpuImage.Transformation.None
        };

        if (cameraTexture == null ||
            cameraTexture.width != width ||
            cameraTexture.height != height)
        {
            if (cameraTexture != null)
                Destroy(cameraTexture);

            cameraTexture = new Texture2D(
                width, height, TextureFormat.RGBA32, false);
        }

        var rawData = cameraTexture.GetRawTextureData<byte>();

        cpuImage.Convert(conversionParams, rawData);

        using var image = new Mediapipe.Image(cameraTexture);

        var imageOptions = new ImageProcessingOptions(
            rotationDegrees: rotationDegrees);

        long timestamp = Math.Max(
            (long)(Time.realtimeSinceStartupAsDouble * 1000),
            lastTimestamp + 1);

        lastTimestamp = timestamp;

        bool detected = handLandmarker.TryDetectForVideo(
            image,
            timestamp,
            imageOptions,
            ref result
        );

        if (!detected ||
            result.handLandmarks == null ||
            result.handLandmarks.Count == 0)
        {
            ClearHand();
            return;
        }

        var hand = result.handLandmarks[0].landmarks;

        if (hand == null || hand.Count < 21)
        {
            ClearHand();
            return;
        }

        for (int i = 0; i < 21; i++)
        {
            landmarks[i] = new Vector3(
                hand[i].x,
                hand[i].y,
                hand[i].z
            );
        }

        if (!handVisible)
        {
            handVisible = true;
            Debug.Log("Hand detected!");
        }

        gestureDetector.UpdateHand(landmarks);
    }

    private void ClearHand()
    {
        if (handVisible)
        {
            handVisible = false;
            Debug.Log("Hand lost.");
        }

        if (gestureDetector != null)
            gestureDetector.ResetHand();
    }

    private void OnDisable()
    {
        ClearHand();
    }

    private void OnDestroy()
    {
        handLandmarker?.Close();
        handLandmarker = null;

        if (cameraTexture != null)
            Destroy(cameraTexture);
    }
}