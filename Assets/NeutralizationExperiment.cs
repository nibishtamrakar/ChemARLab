using System.Globalization;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Connects the independent chemistry model to the anchored beaker and screen controls.</summary>
[RequireComponent(typeof(LabTrayPlacement))]
public class NeutralizationExperiment : MonoBehaviour
{
    readonly NeutralizationModel model = new NeutralizationModel();
    readonly DoseSelection dose = new DoseSelection();
    LabTrayPlacement placement;
    Transform currentTray;
    BeakerLiquid liquid;
    NaohBottlePour bottle;
    float cancelledUntil;
    readonly List<Vector2> samples = new List<Vector2>();
    GameObject graphPanel;
    RectTransform graphArea;
    Text graphToggleLabel;
    Texture2D graphTexture;
    bool graphOpen;

    GameObject ui;
    RectTransform safeArea;
    Text heading, readings, hint, pourLabel;
    Button coarse, fine, reset, pour, clear;
    static readonly Color AcidColor = new Color(1f, 0.82f, 0.08f);
    static readonly Color NeutralColor = new Color(0.2f, 0.75f, 0.22f);
    static readonly Color BaseColor = new Color(0.08f, 0.35f, 0.95f);

    void Start()
    {
        placement = GetComponent<LabTrayPlacement>();
        CreateInterface();
        ui.SetActive(false);
    }

    void Update()
    {
        if (placement == null || ui == null) return;
        bool placed = placement.IsPlaced;
        placement.ShowPlacementInterface(!placed);
        ui.SetActive(placed);
        if (!placed) { if (bottle != null) bottle.CancelPour(); currentTray = null; liquid = null; bottle = null; return; }
        if (currentTray != placement.TrayRoot)
        {
            currentTray = placement.TrayRoot;
            liquid = currentTray.GetComponentInChildren<BeakerLiquid>(true);
            bottle = currentTray.GetComponentInChildren<NaohBottlePour>(true);
            if (bottle != null) bottle.ClearSelection();
            model.Reset();
            ResetGraph();
            dose.Reset();
            RefreshLiquid();
        }
        var safe = Screen.safeArea;
        safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        bool configured = liquid != null && liquid.IsConfigured;
        bool canInteract = placement.IsTracking && configured;
        bool pouring = bottle != null && bottle.IsPouring;
        bool canDose = canInteract && bottle != null && bottle.IsSelected && !pouring;
        coarse.interactable = canDose && dose.CanIncrease(model, 10);
        fine.interactable = canDose && dose.CanIncrease(model, 1);
        pour.interactable = canDose && model.CanAdd(dose.TenthsMl);
        clear.interactable = canDose && dose.TenthsMl > 0;
        pourLabel.text = pouring ? "Pouring..." : string.Format(CultureInfo.InvariantCulture, "Pour {0:F1} mL", dose.VolumeMl);
        reset.interactable = canInteract && !pouring;
        heading.text = !placement.IsTracking ? "Tracking interrupted" : pouring ? "Pouring NaOH..." :
            model.AtEquivalence ? "Success! Neutralization achieved" : model.AddedBaseMl > 25 ? "Equivalence passed" :
            bottle != null && bottle.IsSelected ? "Selected: NaOH, 0.100 M" : "Select the NaOH bottle";
        string condition = model.AtEquivalence ? "Neutral - equivalence" : model.PH < 7 ? "Acidic" : "Basic";
        readings.text = string.Format(CultureInfo.InvariantCulture,
            "pH {0:F2}  |  {1}\nNaOH added: {2:F1} mL   |   Total: {3:F1} mL\nSelected to pour: {4:F1} mL",
            model.PH, condition, model.AddedBaseMl, model.TotalVolumeMl, dose.VolumeMl);
        hint.text = !configured ? "Beaker setup missing: assign the experiment prefab and initialize its Beaker Liquid component." :
            !placement.IsTracking ? "Additions paused. Move slowly back toward the table to recover tracking." :
            bottle == null ? "Add Naoh Bottle Pour to the NaOHBottle prefab to enable bottle selection." :
            pouring ? "Dispensing the measured dose. The bottle will return to its starting position." :
            Time.unscaledTime < cancelledUntil ? "Pour cancelled; no NaOH was added. Your selected amount is saved. Tap Pour to retry." :
            !bottle.IsSelected ? "Tap or pinch the NaOH bottle. Choose a dose with +, then tap Pour or tilt near the beaker." :
            dose.TenthsMl > 0 ? "Dose ready. Tap Pour or pinch and tilt the bottle near the beaker. Open fingers to release." :
            !model.CanAdd(1) ? "100 mL visual capacity reached. Reset the experiment to try again." :
            model.AtEquivalence ? "Goal achieved! 25.0 mL NaOH neutralizes the acid. Ideal pH 7 at 25 C. Reset to repeat." :
            model.AddedBaseMl > 25 ? "Excess base: you passed equivalence. Reset to try again. Indicator color is an approximate pH cue." :
            "Goal: reach pH 7. Start with 25 mL HCl (0.100 M). Use small doses near equivalence.";
    }

    // Public actions can later be called by touch or hand interactions.
    public void AddOneMl() => Stage(10);
    public void AddPointOneMl() => Stage(1);

    bool CanChooseDose => placement != null && placement.IsTracking && liquid != null && liquid.IsConfigured &&
        bottle != null && bottle.IsSelected && !bottle.IsPouring;

    void Stage(int tenthsMl)
    {
        if (CanChooseDose && dose.TryIncrease(model, tenthsMl)) cancelledUntil = 0f;
    }

    public void ClearAmount()
    {
        if (!CanChooseDose) return;
        dose.Clear();
        cancelledUntil = 0f;
    }

    public void ConfirmPour()
    {
        if (!CanChooseDose || !dose.TryBegin(model)) return;
        var doseTray = currentTray;
        bool started = bottle.BeginPour(liquid.transform, placement, success =>
        {
            if (this == null) return;
            bool committed = dose.Complete(model, success && isActiveAndEnabled && currentTray == doseTray && placement.IsTracking);
            if (committed)
            {
                cancelledUntil = 0f;
                RefreshLiquid();
                RecordGraph();
            }
            else cancelledUntil = Time.unscaledTime + 3f;
        });
        if (!started) dose.Complete(model, false);
    }

    public void ResetExperiment()
    {
        if (placement == null || !placement.IsTracking || (bottle != null && bottle.IsPouring)) return;
        model.Reset();
        ResetGraph();
        dose.Reset();
        cancelledUntil = 0f;
        RefreshLiquid();
    }

    void RefreshLiquid()
    {
        if (liquid == null || !liquid.IsConfigured) return;
        // Nominal visual capacity, not a measured calibration of the imported mesh.
        liquid.SetFillFraction((float)(model.TotalVolumeMl / 100.0));
        float ph = (float)model.PH;
        // Approximate bromothymol blue visualization, transition around pH 6.0-7.6.
        liquid.SetColor(ph <= 7f ? Color.Lerp(AcidColor, NeutralColor, Mathf.InverseLerp(6f, 7f, ph)) :
            Color.Lerp(NeutralColor, BaseColor, Mathf.InverseLerp(7f, 7.6f, ph)));
    }

    void Reposition()
    {
        if (bottle != null) bottle.CancelPour();
        placement.Reposition();
        model.Reset();
        ResetGraph();
        dose.Reset();
        currentTray = null;
        liquid = null;
        bottle = null;
        cancelledUntil = 0f;
    }

    void CreateInterface()
    {
        ui = new GameObject("Neutralization UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        ui.GetComponent<Canvas>().sortingOrder = 10;
        var scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720, 1280);
        scaler.matchWidthOrHeight = 0.5f;
        safeArea = Rect("Safe area", ui.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var panel = Rect("Experiment controls", safeArea, Vector2.zero, new Vector2(1, 0), new Vector2(20, 20), new Vector2(-20, 550));
        panel.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.09f, 0.12f, 0.95f);
        heading = Label("Heading", panel, 475, 520, 28);
        readings = Label("Readings", panel, 365, 475, 24);
        hint = Label("Instructions", panel, 260, 365, 21);
        coarse = MakeButton("+ 1 mL", panel, 0, 0.5f, 182, 248, AddOneMl);
        fine = MakeButton("+ 0.1 mL", panel, 0.5f, 1, 182, 248, AddPointOneMl);
        clear = MakeButton("Clear amount", panel, 0, 0.5f, 100, 166, ClearAmount);
        pour = MakeButton("Pour 0.0 mL", panel, 0.5f, 1, 100, 166, ConfirmPour);
        pourLabel = pour.GetComponentInChildren<Text>();
        reset = MakeButton("Reset experiment", panel, 0, 0.5f, 18, 84, ResetExperiment);
        MakeButton("Reposition (resets)", panel, 0.5f, 1, 18, 84, Reposition);
        CreateGraphInterface();
    }

    void CreateGraphInterface()
    {
        var top = Rect("Graph controls", safeArea, new Vector2(0, 1), Vector2.one,
            new Vector2(20, -76), new Vector2(-20, -12));
        var toggle = MakeButton("Show titration graph", top, 0, 0.65f, 0, 64, ToggleGraph);
        graphToggleLabel = toggle.GetComponentInChildren<Text>();
        MakeButton("Main menu", top, 0.65f, 1, 0, 64, () => SceneManager.LoadScene("MainMenu"));
        graphArea = Rect("Titration graph", safeArea, new Vector2(0, 1), Vector2.one,
            new Vector2(20, -390), new Vector2(-20, -86));
        graphPanel = graphArea.gameObject;
        graphPanel.AddComponent<Image>().color = new Color(0.03f, 0.09f, 0.12f, 0.97f);
        var equation = Label("Reaction", graphArea, 254, 300, 21);
        equation.text = "HCl + NaOH → NaCl + H₂O";
        equation.alignment = TextAnchor.MiddleCenter;
        var axis = Label("Axis", graphArea, 0, 35, 18);
        axis.text = "NaOH added (mL)   |   Goal: pH 7";
        axis.alignment = TextAnchor.MiddleCenter;
        var legend = Label("Legend", graphArea, 35, 62, 16);
        legend.text = "Gray: theory   Green: recorded pours";
        legend.alignment = TextAnchor.MiddleCenter;
        var plot = Rect("Plot", graphArea, Vector2.zero, new Vector2(1, 0), new Vector2(20, 65), new Vector2(-20, 250));
        var raw = plot.gameObject.AddComponent<RawImage>();
        raw.raycastTarget = false;
        graphTexture = new Texture2D(600, 200, TextureFormat.RGBA32, false);
        graphTexture.filterMode = FilterMode.Bilinear;
        raw.texture = graphTexture;
        // Axis labels are separate UI text, aligned with the texture plot bounds.
        for (int p = 0; p <= 14; p += 7)
        {
            var t = Label("pH tick", plot, 0, 20, 15);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0, (12f + p / 14f * 176f) / 200f);
            t.rectTransform.offsetMin = new Vector2(0, -10);
            t.rectTransform.offsetMax = new Vector2(34, 10);
            t.text = p.ToString();
        }
        for (int v = 0; v <= 75; v += 25)
        {
            var t = Label("Volume tick", plot, 0, 20, 15);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2((38f + v / 75f * 542f) / 600f, 0);
            t.rectTransform.offsetMin = new Vector2(-18, -7);
            t.rectTransform.offsetMax = new Vector2(18, 10);
            t.alignment = TextAnchor.MiddleCenter;
            t.text = v.ToString();
        }
        graphPanel.SetActive(false);
        ResetGraph();
    }

    void ToggleGraph()
    {
        graphOpen = !graphOpen;
        graphPanel.SetActive(graphOpen);
        graphToggleLabel.text = graphOpen ? "Hide titration graph" : "Show titration graph";
    }

    void ResetGraph()
    {
        samples.Clear();
        RecordGraph();
    }

    void RecordGraph()
    {
        samples.Add(new Vector2((float)model.AddedBaseMl, (float)model.PH));
        if (graphTexture == null) return;
        var pixels = new Color32[600 * 200];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(12, 30, 38, 255);
        graphTexture.SetPixels32(pixels);
        Color grid = new Color(0.23f, 0.34f, 0.38f);
        for (int p = 0; p <= 14; p += 2) GraphLine(GraphPoint(0,p), GraphPoint(75,p), grid);
        for (int v = 0; v <= 75; v += 25) GraphLine(GraphPoint(v,0), GraphPoint(v,14), grid);
        GraphLine(GraphPoint(0,7), GraphPoint(75,7), new Color(0.3f,0.6f,0.4f));
        var theory = new NeutralizationModel();
        Vector2 previous = GraphPoint(0, (float)theory.PH);
        for (int i = 1; i <= NeutralizationModel.MaximumTenthsMl; i++)
        {
            theory.TryAdd(1);
            Vector2 next = GraphPoint((float)theory.AddedBaseMl, (float)theory.PH);
            GraphLine(previous, next, Color.gray);
            previous = next;
        }
        Color green = new Color(0.25f, 1f, 0.55f);
        for (int i = 0; i < samples.Count; i++)
        {
            Vector2 p = GraphPoint(samples[i].x, samples[i].y);
            if (i > 0) GraphLine(GraphPoint(samples[i-1].x, samples[i-1].y), p, green);
            for (int x = -3; x <= 3; x++)
            for (int y = -3; y <= 3; y++)
                if (x*x+y*y <= 9) GraphPixel(Mathf.RoundToInt(p.x)+x, Mathf.RoundToInt(p.y)+y, green);
        }
        graphTexture.Apply();
    }

    static Vector2 GraphPoint(float volume, float ph) => new Vector2(38 + volume / 75f * 542, 12 + Mathf.Clamp(ph,0,14) / 14f * 176);
    void GraphPixel(int x, int y, Color c)
    {
        if (x >= 0 && x < 600 && y >= 0 && y < 200) graphTexture.SetPixel(x,y,c);
    }
    void GraphLine(Vector2 a, Vector2 b, Color c)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a,b)));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a,b,i/(float)steps);
            GraphPixel(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), c);
        }
    }

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetsMin, Vector2 offsetsMax)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = offsetsMin; rect.offsetMax = offsetsMax;
        return rect;
    }

    static Text Label(string name, Transform parent, float bottom, float top, int size)
    {
        var rect = Rect(name, parent, Vector2.zero, new Vector2(1, 0), new Vector2(20, bottom), new Vector2(-20, top));
        var text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size; text.color = Color.white;
        text.alignment = TextAnchor.MiddleLeft; text.raycastTarget = false;
        return text;
    }

    static Button MakeButton(string title, Transform parent, float left, float right, float bottom, float top,
        UnityEngine.Events.UnityAction callback)
    {
        var rect = Rect(title, parent, new Vector2(left, 0), new Vector2(right, 0),
            new Vector2(20, bottom), new Vector2(-20, top));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.04f, 0.52f, 0.46f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(callback);
        var label = Label("Label", rect, 0, top - bottom, 22);
        label.text = title;
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    void OnDisable()
    {
        if (bottle != null) bottle.CancelPour();
        if (ui != null) ui.SetActive(false);
        if (placement != null) placement.ShowPlacementInterface(true);
    }

    void OnDestroy() { if (ui != null) Destroy(ui); if (graphTexture != null) Destroy(graphTexture); }
}
