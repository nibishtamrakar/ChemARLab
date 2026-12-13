using UnityEngine;

public class HandTrackingVisualizer : MonoBehaviour
{
    [SerializeField] private HandGestureDetector gestureDetector;

    [Header("Display Settings")]
    [SerializeField] private float dotSize = 28f;
    [SerializeField] private bool flipX = false;
    [SerializeField] private bool flipY = false;
    [SerializeField] private bool swapXY = false;

    private Texture2D ringTexture;
    private Texture2D filledTexture;

    private void Awake()
    {
        if (gestureDetector == null)
            gestureDetector = GetComponent<HandGestureDetector>();

        ringTexture = CreateCircleTexture(64, false);
        filledTexture = CreateCircleTexture(64, true);
    }

    public Vector2 ToScreen(Vector3 landmark)
    {
        float x = landmark.x;
        float y = landmark.y;

        if (swapXY)
            (x, y) = (y, x);

        if (flipX) x = 1f - x;
        if (flipY) y = 1f - y;

        return new Vector2(
            x * Screen.width,
            y * Screen.height
        );
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        if (gestureDetector == null ||
            !gestureDetector.HandDetected)
            return;

        Vector2 pinch = ToScreen(
            gestureDetector.GrabPosition
        );

        bool grabbing = gestureDetector.IsGrabbing;

        Color previousColor = GUI.color;

        GUI.color = grabbing
            ? new Color(1f, 0.82f, 0.1f)
            : new Color(0.2f, 1f, 0.5f);

        GUI.DrawTexture(
            new Rect(
                pinch.x - dotSize / 2f,
                pinch.y - dotSize / 2f,
                dotSize,
                dotSize
            ),
            grabbing ? filledTexture : ringTexture
        );

        GUI.color = previousColor;
    }

    private Texture2D CreateCircleTexture(
        int size, bool filled)
    {
        Texture2D texture = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        float center = (size - 1) / 2f;
        float radius = center - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(center, center)
                );

                float outer = Mathf.Clamp01(
                    radius - distance + 0.5f
                );

                float inner = filled ? 1f :
                    Mathf.Clamp01(
                        distance - (radius - 5f) + 0.5f
                    );

                texture.SetPixel(x, y,
                    new Color(1f, 1f, 1f, outer * inner));
            }
        }

        texture.Apply();
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        return texture;
    }

    private void OnDestroy()
    {
        if (ringTexture != null)
            Destroy(ringTexture);

        if (filledTexture != null)
            Destroy(filledTexture);
    }
}