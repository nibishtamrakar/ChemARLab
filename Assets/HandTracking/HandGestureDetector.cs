using UnityEngine;

public class HandGestureDetector : MonoBehaviour
{
    [Header("Gesture Settings")]
    [SerializeField] private float grabThreshold = 0.25f;
    [SerializeField] private float releaseThreshold = 0.40f;

    public bool IsGrabbing { get; private set; }
    public bool HandDetected { get; private set; }
    public Vector3 GrabPosition { get; private set; }
    public Vector3[] Landmarks { get; private set; }

    public void UpdateHand(Vector3[] landmarks)
    {
        if (landmarks == null || landmarks.Length < 21)
        {
            ResetHand();
            return;
        }

        HandDetected = true;
        Landmarks = landmarks;

        Vector3 thumbTip = landmarks[4];
        Vector3 indexTip = landmarks[8];

        Vector3 wrist = landmarks[0];
        Vector3 middleFingerBase = landmarks[9];

        float handSize = Vector3.Distance(
            wrist, middleFingerBase);

        float pinchDistance = Vector3.Distance(
            thumbTip, indexTip);

        float normalizedDistance =
            pinchDistance / Mathf.Max(handSize, 0.0001f);

        GrabPosition = (thumbTip + indexTip) / 2f;

        if (!IsGrabbing &&
            normalizedDistance < grabThreshold)
        {
            IsGrabbing = true;
            Debug.Log("Hand: Grab");
        }
        else if (IsGrabbing &&
                 normalizedDistance > releaseThreshold)
        {
            IsGrabbing = false;
            Debug.Log("Hand: Release");
        }
    }

    public void ResetHand()
    {
        HandDetected = false;
        IsGrabbing = false;
        GrabPosition = Vector3.zero;
        Landmarks = null;
    }
}