using System;
using System.Collections;
using UnityEngine;

/// <summary>Selection and a cosmetic measured-pour animation. Chemistry commits only on success.</summary>
[RequireComponent(typeof(BeakerDrag))]
public class NaohBottlePour : MonoBehaviour
{
    public bool IsSelected { get; private set; }
    public bool IsPouring { get; private set; }
    BeakerDrag drag, beakerDrag;
    LabTrayPlacement placement;
    Vector3 savedPosition;
    Quaternion savedRotation;
    bool oldBottleLock, oldBeakerLock, capWasActive;
    Transform cap;
    Coroutine routine;
    Action<bool> completion;

    void Awake() { drag = GetComponent<BeakerDrag>(); cap = transform.Find("Cap"); }
    void OnEnable() { drag.Tapped += Select; }
    public void Select() { if (!IsPouring) IsSelected = true; }
    public void ClearSelection() { IsSelected = false; }

    public bool BeginPour(Transform beaker, LabTrayPlacement trayPlacement, Action<bool> onComplete)
    {
        if (!IsSelected || IsPouring || beaker == null || !trayPlacement.IsTracking) return false;
        placement = trayPlacement;
        if (transform.parent != placement.TrayRoot) return false;
        savedPosition = transform.localPosition;
        savedRotation = transform.localRotation;
        beakerDrag = beaker.GetComponent<BeakerDrag>();
        oldBottleLock = drag.InteractionLocked;
        oldBeakerLock = beakerDrag != null && beakerDrag.InteractionLocked;
        drag.InteractionLocked = true;
        if (beakerDrag != null) beakerDrag.InteractionLocked = true;
        capWasActive = cap != null && cap.gameObject.activeSelf;
        if (cap != null) cap.gameObject.SetActive(false);
        completion = onComplete;
        IsPouring = true;
        routine = StartCoroutine(Animate(beaker));
        return true;
    }

    IEnumerator Animate(Transform beaker)
    {
        var target = placement.TrayRoot.InverseTransformPoint(beaker.position);
        var raised = target + new Vector3(0.10f, 0.13f, 0);
        var tilted = Quaternion.Euler(0, 0, 65);
        float elapsed = 0f;
        const float duration = 1.3f;
        while (elapsed < duration)
        {
            if (placement == null || !placement.IsTracking || beaker == null)
            {
                Finish(false);
                yield break;
            }
            elapsed += Time.deltaTime;
            if (elapsed < 0.4f)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / 0.4f);
                transform.localPosition = Vector3.Lerp(savedPosition, raised, t);
                transform.localRotation = Quaternion.Slerp(savedRotation, tilted, t);
            }
            else if (elapsed < 0.85f)
            {
                transform.localPosition = raised;
                transform.localRotation = tilted;
            }
            else
            {
                float t = Mathf.SmoothStep(0, 1, (elapsed - 0.85f) / 0.45f);
                transform.localPosition = Vector3.Lerp(raised, savedPosition, t);
                transform.localRotation = Quaternion.Slerp(tilted, savedRotation, t);
            }
            yield return null;
        }
        Finish(placement != null && placement.IsTracking);
    }

    public void CancelPour()
    {
        if (!IsPouring) return;
        if (routine != null) StopCoroutine(routine);
        Finish(false);
    }

    void Finish(bool success)
    {
        if (!IsPouring) return;
        transform.localPosition = savedPosition;
        transform.localRotation = savedRotation;
        if (cap != null) cap.gameObject.SetActive(capWasActive);
        drag.InteractionLocked = oldBottleLock;
        if (beakerDrag != null) beakerDrag.InteractionLocked = oldBeakerLock;
        IsPouring = false;
        routine = null;
        var callback = completion;
        completion = null;
        callback?.Invoke(success);
    }

    void OnDisable()
    {
        drag.Tapped -= Select;
        CancelPour();
    }
}
