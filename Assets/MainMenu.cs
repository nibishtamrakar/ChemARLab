using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class ChemARMainMenu : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string experimentScene = "ExperimentScene";

    [Header("Experiment Settings")]
    [SerializeField] private string experimentTitle = "Acid–Base Titration";

    private Color background = new Color32(11, 20, 36, 255);
    private Color accent = new Color32(94, 234, 212, 255);
    private Color cardColor = new Color32(21, 36, 56, 255);
    private Color secondary = new Color32(148, 163, 184, 255);

    private void Start()
    {
        CreateMainMenu();
    }

    private void CreateMainMenu()
    {
        // Create Canvas
        GameObject canvasObject = new GameObject(
            "ChemAR Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasObject.transform;

        // Full-screen background
        GameObject bg = new GameObject(
            "Background",
            typeof(RectTransform),
            typeof(Image)
        );

        bg.transform.SetParent(root, false);

        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        bg.GetComponent<Image>().color = background;

        // Header
        CreateText(root, "Lab Label",
            "AUGMENTED REALITY LABORATORY",
            26, accent, 0, -460, 1000, 60);

        CreateText(root, "App Title",
            "ChemAR Lab",
            100, accent, 0, -570, 1000, 140, true);

        CreateText(root, "Subtitle",
            "Explore. Experiment. Discover.",
            36, Color.white, 0, -680, 1000, 80);

        // Introduction
        CreateText(root, "Introduction",
            "Experience chemistry beyond the classroom.\n"
            + "Bring your laboratory to life with AR.",
            34, secondary, 0, -850, 920, 140);

        // Experiments heading
        CreateText(root, "Experiments Heading",
            "Available Experiments",
            46, Color.white, 0, -1020, 920, 80,
            true, TextAlignmentOptions.MidlineLeft);

        // Experiment card
        GameObject card = CreatePanel(
            root, "Experiment Card",
            cardColor, 0, -1320, 920, 470);

        Transform cardRoot = card.transform;

        CreateText(cardRoot, "Experiment Number",
            "EXPERIMENT 01",
            28, accent, 0, -55, 820, 60,
            true, TextAlignmentOptions.MidlineLeft);

        CreateText(cardRoot, "Experiment Title",
            experimentTitle,
            54, Color.white, 0, -130, 820, 90,
            true, TextAlignmentOptions.MidlineLeft);

        CreateText(cardRoot, "Description",
            "Add sodium hydroxide to hydrochloric acid and track the pH as you approach neutralization.",
            32, secondary, 0, -240, 820, 130,
            false, TextAlignmentOptions.MidlineLeft);

        // Start button
        GameObject buttonObject = CreatePanel(
            cardRoot, "Start Experiment Button",
            accent, 0, -385, 820, 105);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color32(220, 255, 250, 255);
        colors.pressedColor = new Color32(160, 210, 200, 255);
        button.colors = colors;

        button.onClick.AddListener(StartExperiment);

        CreateText(buttonObject.transform, "Button Label",
            "Start Experiment  >",
            40, background, 0, -52, 800, 100, true);

        // Footer
        CreateText(root, "Footer",
            "POWERED BY AUGMENTED REALITY",
            24, secondary, 0, -1740, 1000, 60);

        CreateText(root, "Version",
            "ChemAR Lab  |  v1.0",
            24, secondary, 0, -1800, 1000, 60);
    }

    private GameObject CreatePanel(
        Transform parent, string name, Color color,
        float x, float y, float width, float height)
    {
        GameObject obj = new GameObject(
            name, typeof(RectTransform), typeof(Image));

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);

        obj.GetComponent<Image>().color = color;

        return obj;
    }

    private void CreateText(
        Transform parent, string name, string content,
        float fontSize, Color color,
        float x, float y, float width, float height,
        bool bold = false,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        GameObject obj = new GameObject(
            name, typeof(RectTransform), typeof(TextMeshProUGUI));

        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);

        TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.raycastTarget = false;
    }

    public void StartExperiment()
    {
        SceneManager.LoadScene(experimentScene);
    }
}
