using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARTrackedImageManager))]
public class GuitarPickFlask : MonoBehaviour
{
    [SerializeField] private GameObject flaskPrefab;
    [SerializeField] private string referenceImageName = "GuitarPick";
    [SerializeField] private Vector3 localOffset = new Vector3(0f, 0.01f, 0f);
    [SerializeField] private Vector3 localRotation;
    [SerializeField, Min(0.01f)] private float flaskScale = 0.25f;

    private ARTrackedImageManager imageManager;
    private GameObject flask;

    private void Awake()
    {
        imageManager = GetComponent<ARTrackedImageManager>();
    }

    private void Update()
    {
        if (flaskPrefab == null)
            return;

        foreach (var image in imageManager.trackables)
        {
            if (image.referenceImage.name != referenceImageName ||
                image.trackingState != TrackingState.Tracking)
                continue;

            if (flask == null)
            {
                flask = Instantiate(flaskPrefab, image.transform, false);
                flask.transform.localScale *= flaskScale;
            }
            else if (flask.transform.parent != image.transform)
            {
                flask.transform.SetParent(image.transform, false);
            }

            flask.transform.localPosition = localOffset;
            flask.transform.localRotation = Quaternion.Euler(localRotation);
            flask.SetActive(true);
            return;
        }

        if (flask != null)
            flask.SetActive(false);
    }

    private void OnDisable()
    {
        if (flask != null)
            flask.SetActive(false);
    }
}