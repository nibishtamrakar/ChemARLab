using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>A single, fixed-size workstation attached to an AR anchor.</summary>
[RequireComponent(typeof(ARPlaneManager), typeof(ARRaycastManager), typeof(ARAnchorManager))]
public class LabTrayPlacement : MonoBehaviour
{
    [SerializeField] Material trayMaterial;
    [SerializeField] Vector2 traySize = new Vector2(0.40f, 0.28f);
    [Header("Experiment")]
    [Tooltip("Prefab with its origin at the bottom of the beaker and scale (1,1,1).")]
    [SerializeField] GameObject experimentPrefab;
    [Tooltip("Position on the tray in metres. Y is the top of the tray base.")]
    [SerializeField] Vector3 experimentLocalPosition = new Vector3(0f, 0.012f, 0f);
    [Header("Reagent bottle")]
    [SerializeField] GameObject reagentBottlePrefab;
    [SerializeField] Vector3 reagentBottleLocalPosition = new Vector3(0.11f, 0.012f, 0f);
    [Header("Instant placement")]
    [SerializeField, Min(0.3f)] float instantDistance = 0.6f;
    readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    readonly List<Material> materials = new List<Material>();
    ARPlaneManager planes;
    ARRaycastManager rays;
    ARAnchorManager anchors;
    ARAnchor anchor;
    ARPlane candidate;
    Pose candidatePose;
    GameObject preview, tray, interfaceRoot;
    RectTransform safeArea;
    Text status, detail, buttonLabel;
    Button action;
    Material previewMaterial, baseMaterial, rimMaterial;
    float messageUntil;
    bool ready, placing, disposed;
    string message;

    public bool IsPlaced => anchor != null;
    public bool IsTracking => IsPlaced && ARSession.state == ARSessionState.SessionTracking &&
                              anchor.trackingState == TrackingState.Tracking;
    public Transform TrayRoot => tray == null ? null : tray.transform;
    // Keep objects clear of the raised rim, including its thickness.
    public Vector2 TrayUsableHalfSize => Vector2.Max(Vector2.zero, traySize * 0.5f - Vector2.one * 0.012f);

    public void ShowPlacementInterface(bool visible)
    {
        if (interfaceRoot != null) interfaceRoot.SetActive(visible);
    }

    void Start()
    {
        planes = GetComponent<ARPlaneManager>();
        rays = GetComponent<ARRaycastManager>();
        anchors = GetComponent<ARAnchorManager>();
        planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        previewMaterial = MakeMaterial(new Color(1f, 0.65f, 0.15f));
        baseMaterial = MakeMaterial(new Color(0.86f, 0.92f, 0.93f));
        rimMaterial = MakeMaterial(new Color(0.04f, 0.32f, 0.35f));
        preview = new GameObject("Tray footprint preview");
        AddRim(preview.transform, previewMaterial, 0.003f);
        preview.SetActive(false);
        CreateInterface();
    }

    void Update()
    {
        var safe = Screen.safeArea;
        safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        if (IsPlaced)
        {
            // Do not present a frozen, untracked tray as a reliable workspace.
            tray.SetActive(IsTracking);
            status.text = IsTracking ? "Lab tray anchored" : "Tracking interrupted";
            detail.text = IsTracking ? "40 x 28 cm workspace. Move around to inspect it." :
                "Move slowly back toward the table. The tray will return when tracking recovers.";
            buttonLabel.text = "Reposition tray";
            action.interactable = !placing;
            return;
        }

        ready = false;
        candidate = null;
        preview.SetActive(false);
        buttonLabel.text = placing ? "Anchoring..." : "Place tray";
        status.text = "Place your lab tray";
        detail.text = "Aim at your workspace and tap Place tray.";
        if (ARSession.state == ARSessionState.Unsupported)
            detail.text = "AR is not supported on this device.";
        else if (ARSession.state != ARSessionState.SessionTracking)
            detail.text = "Waiting for camera tracking. Move slowly and keep the table in view.";
        else if (!placing)
            UpdateCandidate();
        else
            detail.text = "Creating a stable AR anchor...";
        if (Time.unscaledTime < messageUntil) detail.text = message;
        action.interactable = ready && !placing;
    }

    void UpdateCandidate()
    {
        var camera = Camera.main;
        if (camera == null) return;
        var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f)
            forward = Vector3.ProjectOnPlane(camera.transform.up, Vector3.up);
        var rotation = Quaternion.LookRotation(forward, Vector3.up);
        var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        var ray = camera.ScreenPointToRay(center);
        candidatePose = new Pose(ray.GetPoint(instantDistance), rotation);
        candidate = null;
        if (rays.Raycast(center, hits, TrackableType.PlaneWithinPolygon))
        {
            foreach (var hit in hits)
            {
                var plane = planes.GetPlane(hit.trackableId);
                if (plane == null || plane.alignment != PlaneAlignment.HorizontalUp ||
                    plane.trackingState != TrackingState.Tracking || plane.subsumedBy != null ||
                    hit.distance < 0.25f || hit.distance > 2f) continue;
                candidate = plane;
                candidatePose = new Pose(hit.pose.position, rotation);
                break;
            }
        }
        ready = true;
        preview.transform.SetPositionAndRotation(candidatePose.position, candidatePose.rotation);
        preview.SetActive(true);
        previewMaterial.color = new Color(0.1f, 0.85f, 0.65f);
        status.text = "Ready to place";
        detail.text = candidate != null ? "Surface found. Tap Place tray." :
            "Instant placement: aim at your workspace and tap Place tray. No surface scan needed.";
    }

    async void OnAction()
    {
        if (placing) return;
        if (IsPlaced) { Reposition(); return; }
        if (!ready || ARSession.state != ARSessionState.SessionTracking) return;
        var pose = candidatePose;
        var plane = candidate;
        placing = true;
        ready = false;
        preview.SetActive(false);
        ARAnchor created = null;
        try
        {
            if (anchors.subsystem == null) throw new InvalidOperationException("Anchor subsystem not ready.");
            if (plane != null && plane.trackingState == TrackingState.Tracking &&
                anchors.subsystem.subsystemDescriptor.supportsTrackableAttachments)
                created = anchors.AttachAnchor(plane, pose);
            if (created == null)
            {
                var result = await anchors.TryAddAnchorAsync(pose);
                if (result.status.IsSuccess()) created = result.value;
            }
            if (disposed || !isActiveAndEnabled)
            {
                if (created != null) Destroy(created.gameObject);
                return;
            }
            if (created == null) throw new InvalidOperationException("Provider could not create an anchor.");
            anchor = created;
            tray = new GameObject("Anchored Lab Tray");
            tray.transform.SetParent(anchor.transform, false);
            AddBox(tray.transform, "Tray base", new Vector3(0, 0.006f, 0),
                new Vector3(traySize.x, 0.012f, traySize.y), baseMaterial);
            AddRim(tray.transform, rimMaterial, 0.012f);
            if (experimentPrefab != null)
            {
                var experiment = Instantiate(experimentPrefab, tray.transform, false);
                experiment.transform.localPosition = experimentLocalPosition;
                experiment.transform.localRotation = Quaternion.identity;
            }
            if (reagentBottlePrefab != null)
            {
                var bottle = Instantiate(reagentBottlePrefab, tray.transform, false);
                bottle.transform.localPosition = reagentBottleLocalPosition;
                bottle.transform.localRotation = Quaternion.identity;
            }
            Debug.Log("ChemAR: lab tray anchored at " + anchor.transform.position, this);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("ChemAR placement failed: " + exception.Message, this);
            message = "Could not anchor here. Move your phone slightly and try again.";
            messageUntil = Time.unscaledTime + 4;
        }
        finally { placing = false; }
    }

    public void Reposition()
    {
        if (placing) return;
        if (anchor != null)
        {
            if (!anchors.TryRemoveAnchor(anchor)) Destroy(anchor.gameObject);
        }
        anchor = null;
        tray = null;
        ready = false;
    }

    void LateUpdate()
    {
        // Keep detection running for recovery; hide only its debug geometry.
        foreach (var plane in planes.trackables)
            foreach (var renderer in plane.GetComponentsInChildren<Renderer>())
                renderer.forceRenderingOff = true;
    }

    Material MakeMaterial(Color color)
    {
        var material = new Material(trayMaterial) { color = color };
        materials.Add(material);
        return material;
    }

    void AddRim(Transform parent, Material material, float thickness)
    {
        AddBox(parent, "Left rim", new Vector3(-traySize.x / 2, 0.018f, 0),
            new Vector3(thickness, thickness, traySize.y), material);
        AddBox(parent, "Right rim", new Vector3(traySize.x / 2, 0.018f, 0),
            new Vector3(thickness, thickness, traySize.y), material);
        AddBox(parent, "Back rim", new Vector3(0, 0.018f, traySize.y / 2),
            new Vector3(traySize.x, thickness, thickness), material);
        AddBox(parent, "Front rim", new Vector3(0, 0.018f, -traySize.y / 2),
            new Vector3(traySize.x, thickness, thickness), material);
    }

    static void AddBox(Transform parent, string label, Vector3 position, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = label;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        Destroy(box.GetComponent<Collider>());
    }

    void CreateInterface()
    {
        interfaceRoot = new GameObject("Lab Placement UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        interfaceRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = interfaceRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720, 1280);
        scaler.matchWidthOrHeight = 0.5f;
        safeArea = Rect("Safe area", interfaceRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var panel = Rect("Instructions", safeArea, Vector2.zero, new Vector2(1, 0), new Vector2(20, 20), new Vector2(-20, 300));
        panel.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.09f, 0.12f, 0.94f);
        status = Label("Status", panel, new Vector2(22, 212), new Vector2(-22, 267), 30);
        detail = Label("Instructions", panel, new Vector2(22, 98), new Vector2(-22, 210), 23);
        var buttonRect = Rect("Place or reposition", panel, Vector2.zero, new Vector2(1, 0), new Vector2(22, 18), new Vector2(-22, 86));
        buttonRect.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.52f, 0.46f);
        action = buttonRect.gameObject.AddComponent<Button>();
        action.targetGraphic = buttonRect.GetComponent<Image>();
        action.onClick.AddListener(OnAction);
        buttonLabel = Label("Button label", buttonRect, Vector2.zero, new Vector2(0, 68), 26);
        buttonLabel.alignment = TextAnchor.MiddleCenter;
        var crosshair = Rect("Aim", interfaceRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-12, -12), new Vector2(12, 12));
        var aim = crosshair.gameObject.AddComponent<Text>();
        aim.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        aim.text = "+"; aim.fontSize = 24; aim.alignment = TextAnchor.MiddleCenter; aim.raycastTarget = false;
        aim.horizontalOverflow = HorizontalWrapMode.Overflow;
        aim.verticalOverflow = VerticalWrapMode.Overflow;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        return rect;
    }

    static Text Label(string name, Transform parent, Vector2 min, Vector2 max, int size)
    {
        var rect = Rect(name, parent, Vector2.zero, new Vector2(1, 0), min, max);
        var text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size; text.color = Color.white; text.raycastTarget = false;
        text.alignment = TextAnchor.MiddleLeft;
        return text;
    }

    void OnDestroy()
    {
        disposed = true;
        if (anchor != null) Destroy(anchor.gameObject);
        if (preview != null) Destroy(preview);
        if (interfaceRoot != null) Destroy(interfaceRoot);
        foreach (var material in materials) Destroy(material);
    }
}
