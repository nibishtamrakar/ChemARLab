using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Single-finger movement of lab equipment across its anchored tray.</summary>
public class BeakerDrag : MonoBehaviour
{
    public event System.Action Tapped;
    public bool InteractionLocked { get; set; }
    public bool HandControlled { get; set; }
    static readonly List<BeakerDrag> draggableObjects = new List<BeakerDrag>();
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    LabTrayPlacement placement;
    BoxCollider selectionCollider;
    Bounds modelBounds;
    bool dragging;
    Vector3 grabOffset;
    float surfaceHeight;
    Vector2 pressPosition;
    bool moved;

    void OnEnable() { if (!draggableObjects.Contains(this)) draggableObjects.Add(this); }

    void Start()
    {
        placement = FindAnyObjectByType<LabTrayPlacement>();
        bool found = false;
        // Use renderer-local bounds so rotated/scaled FBX meshes are handled correctly.
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            var bounds = renderer.localBounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = bounds.center + Vector3.Scale(bounds.extents, CornerSigns(i));
                var point = transform.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                if (!found) { modelBounds = new Bounds(point, Vector3.zero); found = true; }
                else modelBounds.Encapsulate(point);
            }
        }
        if (!found)
        {
            Debug.LogWarning("BeakerDrag needs visible beaker meshes under its GameObject.", this);
            enabled = false;
            return;
        }
        // Dedicated picking volume: no rigidbody or physics-based movement is needed.
        selectionCollider = gameObject.AddComponent<BoxCollider>();
        selectionCollider.center = modelBounds.center;
        selectionCollider.size = modelBounds.size;
        selectionCollider.isTrigger = true;
    }

    void Update()
    {
        if (HandControlled)
        {
            dragging = false;
            return;
        }
        if (InteractionLocked || placement == null || !placement.IsTracking || placement.TrayRoot == null ||
            !transform.IsChildOf(placement.TrayRoot)) { dragging = false; return; }
        var camera = Camera.main;
        if (camera == null) { dragging = false; return; }
        ReadPointer(out var position, out bool pressed, out bool started, out bool released);
        if (!pressed)
        {
            bool tapped = released && dragging && !moved &&
                Vector2.Distance(position, pressPosition) <= DragThreshold && !OverScreenUI(position);
            dragging = false;
            if (tapped) Tapped?.Invoke();
            return;
        }
        if (OverScreenUI(position)) { dragging = false; return; }
        Ray ray = camera.ScreenPointToRay(position);
        var tray = placement.TrayRoot;

        if (started)
        {
            dragging = false;
            if (!IsNearestObject(ray)) return;
            surfaceHeight = tray.InverseTransformPoint(transform.position).y;
            if (!TrySurfacePoint(ray, tray, out var point)) return;
            grabOffset = tray.InverseTransformPoint(transform.position) - point;
            pressPosition = position;
            moved = false;
            dragging = true;
        }
        if (dragging && Vector2.Distance(position, pressPosition) > DragThreshold) moved = true;
        if (dragging && moved && TrySurfacePoint(ray, tray, out var hit))
            MoveOnTray(hit + grabOffset);
    }

    bool IsNearestObject(Ray ray)
    {
        BeakerDrag nearest = null;
        float distance = 5f;
        foreach (var candidate in draggableObjects)
        {
            if (candidate == null || !candidate.isActiveAndEnabled || candidate.selectionCollider == null ||
                candidate.placement != placement || !candidate.transform.IsChildOf(placement.TrayRoot)) continue;
            if (candidate.selectionCollider.Raycast(ray, out var hit, distance) &&
                (nearest == null || hit.distance < distance))
            {
                nearest = candidate;
                distance = hit.distance;
            }
        }
        return nearest == this;
    }

    /// <summary>Shared movement constraint, usable by future hand interaction code.
    /// Target is in tray-local metres; Y remains at the object's existing height.</summary>
    public bool MoveOnTray(Vector3 target)
    {
        if (InteractionLocked || placement == null || !placement.IsTracking || placement.TrayRoot == null ||
            !transform.IsChildOf(placement.TrayRoot)) return false;
        if (float.IsNaN(target.x) || float.IsInfinity(target.x) ||
            float.IsNaN(target.z) || float.IsInfinity(target.z)) return false;
        var tray = placement.TrayRoot;
        var current = tray.InverseTransformPoint(transform.position);
        Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
        // Clamp the whole beaker footprint, not just its pivot, against the inner rim.
        for (int i = 0; i < 8; i++)
        {
            var corner = modelBounds.center + Vector3.Scale(modelBounds.extents, CornerSigns(i));
            var offset = tray.InverseTransformPoint(transform.TransformPoint(corner)) - current;
            min = Vector3.Min(min, offset);
            max = Vector3.Max(max, offset);
        }
        var half = placement.TrayUsableHalfSize;
        float minX = -half.x - min.x, maxX = half.x - max.x;
        float minZ = -half.y - min.z, maxZ = half.y - max.z;
        if (minX > maxX || minZ > maxZ) return false;
        target.x = Mathf.Clamp(target.x, minX, maxX);
        target.z = Mathf.Clamp(target.z, minZ, maxZ);
        target.y = current.y;
        transform.position = tray.TransformPoint(target);
        return true;
    }

    bool TrySurfacePoint(Ray ray, Transform tray, out Vector3 point)
    {
        var plane = new Plane(tray.up, tray.TransformPoint(new Vector3(0, surfaceHeight, 0)));
        if (plane.Raycast(ray, out float distance) && distance <= 5f)
        {
            point = tray.InverseTransformPoint(ray.GetPoint(distance));
            return true;
        }
        point = default;
        return false;
    }

    bool OverScreenUI(Vector2 position)
    {
        if (EventSystem.current == null) return false;
        uiHits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
        foreach (var hit in uiHits)
            if (hit.module is GraphicRaycaster) return true;
        return false;
    }

    static float DragThreshold => Mathf.Max(12f, Screen.dpi > 0 ? Screen.dpi * 0.06f : 12f);

    static void ReadPointer(out Vector2 position, out bool pressed, out bool started, out bool released)
    {
        position = default; pressed = false; started = false; released = false;
        var screen = Touchscreen.current;
        if (screen != null)
        {
            int count = 0;
            foreach (var touch in screen.touches) if (touch.press.isPressed) count++;
            if (count > 1) return; // A second finger cancels dragging; no accidental pinch movement.
            var primary = screen.primaryTouch;
            if (primary.press.isPressed || primary.press.wasReleasedThisFrame)
            {
                position = primary.position.ReadValue();
                pressed = primary.press.isPressed;
                started = primary.press.wasPressedThisFrame;
                released = primary.press.wasReleasedThisFrame &&
                    primary.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended;
                return;
            }
        }
        // Mouse support for Editor testing.
        if (Mouse.current == null) return;
        position = Mouse.current.position.ReadValue();
        pressed = Mouse.current.leftButton.isPressed;
        started = Mouse.current.leftButton.wasPressedThisFrame;
        released = Mouse.current.leftButton.wasReleasedThisFrame;
    }

    static Vector3 CornerSigns(int i) => new Vector3(
        (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);

    void OnDisable() { dragging = false; draggableObjects.Remove(this); }
    void OnDestroy() { if (selectionCollider != null) Destroy(selectionCollider); }
}
