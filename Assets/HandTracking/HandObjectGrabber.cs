using UnityEngine;

public class HandObjectGrabber : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HandGestureDetector gestureDetector;
    [SerializeField] private HandTrackingVisualizer visualizer;

    [Header("Grab Settings")]
    [SerializeField] private float grabRadius = 60f;
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float maxLift = 0.20f;
    [SerializeField] private float trackingGrace = 0.25f;

    [Header("Pour Settings")]
    [SerializeField] private float tiltThreshold = 45f;
    [SerializeField] private float pourDistance = 0.18f;

    private BeakerDrag heldObject;
    private NaohBottlePour heldBottle;
    private LabTrayPlacement placement;
    private NeutralizationExperiment experiment;

    private float grabDepth;
    private float originalHeight;
    private float initialHandAngle;
    private float lastSeen;
    private Vector3 grabOffset;
    private Quaternion originalRotation;
    private bool previousGrab;

    private void Start()
    {
        if (gestureDetector == null)
            gestureDetector = GetComponent<HandGestureDetector>();

        if (visualizer == null)
            visualizer = GetComponent<HandTrackingVisualizer>();

        placement = FindAnyObjectByType<LabTrayPlacement>();
        experiment = FindAnyObjectByType<NeutralizationExperiment>();
    }

    private void Update()
    {
        if (gestureDetector == null || visualizer == null)
            return;

        if (placement == null ||
            !placement.IsTracking ||
            placement.TrayRoot == null)
        {
            ReleaseObject();
            previousGrab = false;
            return;
        }

        if (!gestureDetector.HandDetected)
        {
            if (Time.unscaledTime - lastSeen > trackingGrace)
            {
                ReleaseObject();
                previousGrab = false;
            }

            return;
        }

        lastSeen = Time.unscaledTime;

        bool grabbing = gestureDetector.IsGrabbing;

        Vector2 guiPoint =
            visualizer.ToScreen(gestureDetector.GrabPosition);

        Vector2 screenPoint = new Vector2(
            guiPoint.x,
            Screen.height - guiPoint.y
        );

        if (grabbing && !previousGrab)
            TryGrab(screenPoint);

        if (grabbing && heldObject != null)
            MoveObject(screenPoint);

        if (!grabbing && previousGrab)
            ReleaseObject();

        previousGrab = grabbing;
    }

    private void TryGrab(Vector2 screenPoint)
    {
        Camera cam = Camera.main;

        if (cam == null || heldObject != null)
            return;

        var objects =
            placement.TrayRoot.GetComponentsInChildren<BeakerDrag>();

        BeakerDrag nearest = null;
        float bestDistance = grabRadius;

        foreach (var candidate in objects)
        {
            if (!candidate.isActiveAndEnabled ||
                candidate.InteractionLocked ||
                candidate.HandControlled)
                continue;

            var collider = candidate.GetComponent<BoxCollider>();

            Vector3 center = collider != null
                ? collider.bounds.center
                : candidate.transform.position;

            Vector3 projected = cam.WorldToScreenPoint(center);

            if (projected.z <= 0)
                continue;

            float distance = Vector2.Distance(
                screenPoint,
                new Vector2(projected.x, projected.y)
            );

            if (distance < bestDistance)
            {
                nearest = candidate;
                bestDistance = distance;
            }
        }

        if (nearest == null)
            return;

        heldObject = nearest;
        heldBottle = nearest.GetComponent<NaohBottlePour>();

        heldObject.HandControlled = true;

        if (heldBottle != null)
            heldBottle.Select();

        var tray = placement.TrayRoot;

        originalHeight =
            tray.InverseTransformPoint(nearest.transform.position).y;

        originalRotation = nearest.transform.localRotation;

        grabDepth =
            cam.WorldToScreenPoint(nearest.transform.position).z;

        Vector3 handWorld = cam.ScreenToWorldPoint(
            new Vector3(screenPoint.x, screenPoint.y, grabDepth)
        );

        grabOffset = nearest.transform.position - handWorld;

        initialHandAngle = GetHandAngle();

        Debug.Log("Grabbed: " + nearest.name);
    }

    private void MoveObject(Vector2 screenPoint)
    {
        if (heldObject.InteractionLocked)
        {
            ReleaseObject();
            return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        var tray = placement.TrayRoot;

        Vector3 worldTarget = cam.ScreenToWorldPoint(
            new Vector3(screenPoint.x, screenPoint.y, grabDepth)
        ) + grabOffset;

        Vector3 target = tray.InverseTransformPoint(worldTarget);

        Vector3 current =
            tray.InverseTransformPoint(heldObject.transform.position);

        float t = 1f - Mathf.Exp(-moveSpeed * Time.deltaTime);

        Vector3 smoothed = Vector3.Lerp(current, target, t);

        heldObject.MoveOnTray(smoothed);

        Vector3 position =
            tray.InverseTransformPoint(heldObject.transform.position);

        position.y = Mathf.Clamp(
            smoothed.y,
            originalHeight,
            originalHeight + maxLift
        );

        heldObject.transform.position = tray.TransformPoint(position);

        if (heldBottle != null)
            UpdateBottleTilt();
    }

    private float GetHandAngle()
    {
        var points = gestureDetector.Landmarks;

        if (points == null || points.Length < 21)
            return 0f;

        Vector2 wrist = visualizer.ToScreen(points[0]);
        Vector2 finger = visualizer.ToScreen(points[9]);

        Vector2 direction = finger - wrist;

        return Mathf.Atan2(direction.y, direction.x)
            * Mathf.Rad2Deg;
    }

    private void UpdateBottleTilt()
    {
        float angle = Mathf.DeltaAngle(
            initialHandAngle,
            GetHandAngle()
        );

        float tilt = Mathf.Clamp(-angle, -70f, 70f);

        heldObject.transform.localRotation =
            originalRotation * Quaternion.Euler(0, 0, tilt);

        if (Mathf.Abs(tilt) < tiltThreshold)
            return;

        var liquid =
            placement.TrayRoot.GetComponentInChildren<BeakerLiquid>();

        if (liquid == null || experiment == null)
            return;

        float distance = Vector3.Distance(
            heldObject.transform.position,
            liquid.transform.position
        );

        if (distance > pourDistance)
            return;

        ReleaseObject();

        experiment.ConfirmPour();

        Debug.Log("Hand pour requested.");
    }

    private void ReleaseObject()
    {
        if (heldObject != null)
        {
            if (!heldObject.InteractionLocked &&
                placement != null &&
                placement.TrayRoot != null &&
                heldObject.transform.IsChildOf(placement.TrayRoot))
            {
                var tray = placement.TrayRoot;

                Vector3 position =
                    tray.InverseTransformPoint(
                        heldObject.transform.position
                    );

                position.y = originalHeight;

                heldObject.transform.position =
                    tray.TransformPoint(position);

                heldObject.transform.localRotation =
                    originalRotation;
            }

            heldObject.HandControlled = false;

            Debug.Log("Released: " + heldObject.name);
        }

        heldObject = null;
        heldBottle = null;
    }

    private void OnDisable()
    {
        ReleaseObject();
        previousGrab = false;
    }
}