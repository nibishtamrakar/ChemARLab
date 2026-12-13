using UnityEngine;

/// <summary>Scales an imported liquid mesh vertically around its original bottom.</summary>
[ExecuteAlways]
public class BeakerLiquid : MonoBehaviour
{
    [Tooltip("Imported beaker model root, directly under this object.")]
    [SerializeField] Transform glassModel;
    [Tooltip("The imported beaker_liquid_fluid mesh. Keep its original parent and transform.")]
    [SerializeField] Transform liquid;
    [SerializeField, Range(0f, 1f)] float fillFraction = 0.25f;
    [SerializeField] Color liquidColor = new Color(1f, 0.8f, 0.12f, 1f);
    MaterialPropertyBlock properties;
    public bool IsConfigured => liquid != null && configuredLiquid == liquid;
    [SerializeField, HideInInspector] Transform configuredLiquid;
    [SerializeField, HideInInspector] Vector3 originalPosition, originalScale;
    [SerializeField, HideInInspector] Quaternion originalRotation;
    [SerializeField, HideInInspector] int verticalAxis;
    [SerializeField, HideInInspector] float bottomCoordinate;

    void OnEnable() => Refresh();
    void OnValidate() => Refresh();

#if UNITY_EDITOR
    [ContextMenu("Initialize Imported Liquid")]
    void InitializeLiquid()
    {
        if (liquid == null || liquid == transform || !liquid.IsChildOf(transform) ||
            !liquid.TryGetComponent<MeshRenderer>(out var renderer))
        {
            Debug.LogWarning("Assign the imported liquid mesh under this beaker first.", this);
            return;
        }
        // Re-running this command must not capture the already reduced fill as a new maximum.
        if (configuredLiquid == liquid) { Refresh(); return; }
        float alignment = 0f;
        int axis = 0;
        float sign = 1f;
        for (int i = 0; i < 3; i++)
        {
            var direction = Vector3.zero;
            direction[i] = 1f;
            float dot = Vector3.Dot(liquid.TransformVector(direction).normalized, transform.up);
            if (Mathf.Abs(dot) > alignment) { alignment = Mathf.Abs(dot); axis = i; sign = Mathf.Sign(dot); }
        }
        if (alignment < 0.99f)
        {
            Debug.LogWarning("Orient the beaker upright before initializing its liquid.", this);
            return;
        }
        UnityEditor.Undo.RecordObjects(new Object[] { this, liquid, renderer }, "Initialize imported liquid");
        configuredLiquid = liquid;
        originalPosition = liquid.localPosition;
        originalScale = liquid.localScale;
        originalRotation = liquid.localRotation;
        verticalAxis = axis;
        bottomCoordinate = sign > 0f ? renderer.localBounds.min[axis] : renderer.localBounds.max[axis];
        Refresh();
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(liquid);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
    }

    [ContextMenu("Fit Glass to 10 cm")]
    void FitGlass()
    {
        if (glassModel == null || glassModel.parent != transform)
        {
            Debug.LogWarning("Assign the glass model as a direct child of the beaker root.", this);
            return;
        }
        if (!TryGetGlassBounds(out var bounds) || bounds.size.y < 0.00001f) return;
        UnityEditor.Undo.RecordObject(glassModel, "Fit beaker model");
        glassModel.localScale *= 0.10f / bounds.size.y;
        TryGetGlassBounds(out bounds);
        glassModel.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(glassModel);
    }

    bool TryGetGlassBounds(out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        foreach (var renderer in glassModel.GetComponentsInChildren<Renderer>(true))
        {
            if (liquid != null && (renderer.transform == liquid || renderer.transform.IsChildOf(liquid))) continue;
            var local = renderer.localBounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = local.center + Vector3.Scale(local.extents, new Vector3(
                    (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var point = transform.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                else bounds.Encapsulate(point);
            }
        }
        return found;
    }
#endif

    public void SetFillFraction(float fraction)
    {
        fillFraction = Mathf.Clamp01(fraction);
        Refresh();
    }

    public void SetColor(Color color)
    {
        liquidColor = color;
        Refresh();
    }

    void Refresh()
    {
        if (liquid == null || liquid != configuredLiquid) return;
        float fraction = Mathf.Clamp01(fillFraction);
        var scale = originalScale;
        scale[verticalAxis] *= Mathf.Max(0.0001f, fraction);
        var bottom = Vector3.zero;
        bottom[verticalAxis] = bottomCoordinate;
        // Preserve the original bottom point in parent space, including rotated FBX axes.
        liquid.localPosition = originalPosition + originalRotation * Vector3.Scale(originalScale - scale, bottom);
        liquid.localScale = scale;
        liquid.localRotation = originalRotation;
        if (!liquid.TryGetComponent<Renderer>(out var renderer)) return;
        renderer.enabled = fillFraction > 0f;
        if (properties == null) properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", liquidColor);
        properties.SetColor("_Color", liquidColor);
        renderer.SetPropertyBlock(properties);
    }
}
