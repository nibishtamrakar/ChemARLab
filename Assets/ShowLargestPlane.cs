using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARPlaneManager), typeof(ARRaycastManager))]
public class ShowLargestPlane : MonoBehaviour
{
    private readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private ARPlaneManager planeManager;
    private ARRaycastManager raycastManager;

    private void Awake()
    {
        planeManager = GetComponent<ARPlaneManager>();
        raycastManager = GetComponent<ARRaycastManager>();
    }

    private void LateUpdate()
    {
        ARPlane selectedPlane = null;
        var screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        if (raycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon))
        {
            float closestDistance = float.PositiveInfinity;

            foreach (var hit in hits)
            {
                var plane = planeManager.GetPlane(hit.trackableId);
                if (plane == null ||
                    plane.alignment != PlaneAlignment.HorizontalUp ||
                    plane.trackingState != TrackingState.Tracking ||
                    plane.subsumedBy != null ||
                    hit.distance >= closestDistance)
                {
                    continue;
                }

                selectedPlane = plane;
                closestDistance = hit.distance;
            }
        }

        foreach (var plane in planeManager.trackables)
            SetOverlayVisible(plane, plane == selectedPlane);
    }

    private void OnDisable()
    {
        if (planeManager == null)
            return;

        foreach (var plane in planeManager.trackables)
            SetOverlayVisible(plane, true);
    }

    private static void SetOverlayVisible(ARPlane plane, bool visible)
    {
        if (plane.TryGetComponent<MeshRenderer>(out var fill))
            fill.forceRenderingOff = !visible;

        if (plane.TryGetComponent<LineRenderer>(out var border))
            border.forceRenderingOff = !visible;
    }
}