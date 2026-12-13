using UnityEditor;
using UnityEngine;

public static class NaohBottleSetup
{
    [MenuItem("ChemAR/Fix NaOH Bottle Labels")]
    public static void FixBottleLabels()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play Mode before fixing the bottle labels.");
            return;
        }
        const string path = "Assets/Prefabs/NaOHBottle.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning("Create the NaOH bottle prefab first.");
            return;
        }
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int count = 0;
            foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
                if (text.name == "NaOH label") { FitLabel(text); count++; }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log($"Fitted {count} NaOH labels inside their white backing panels.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void FitLabel(TextMesh text)
    {
        // Fit the actual generated glyph mesh, keeping font resolution high.
        // localBounds is independent of Transform scale, making repeated fixes idempotent.
        var size = text.GetComponent<MeshRenderer>().localBounds.size;
        if (size.x <= 0f || size.y <= 0f)
            throw new System.InvalidOperationException("Label mesh bounds are not ready. Run Fix NaOH Bottle Labels again after Unity imports the prefab.");
        float scale = Mathf.Min(0.041f / size.x, 0.030f / size.y);
        text.transform.localScale = Vector3.one * scale;
    }

    [MenuItem("ChemAR/Create NaOH Bottle Prefab")]
    public static void CreateBottle()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play Mode before creating the bottle prefab.");
            return;
        }
        const string folder = "Assets/Prefabs";
        const string path = folder + "/NaOHBottle.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) { Selection.activeObject = existing; EditorGUIUtility.PingObject(existing); return; }
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Prefabs");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.InvalidOperationException("URP Lit shader is missing.");
        var body = CreateMaterial(folder + "/NaOHBottleBody.mat", shader, new Color(0.48f, 0.22f, 0.06f));
        var cap = CreateMaterial(folder + "/NaOHBottleCap.mat", shader, new Color(0.12f, 0.17f, 0.19f));
        var label = CreateMaterial(folder + "/NaOHBottleLabel.mat", shader, Color.white);
        var root = new GameObject("NaOHBottle");
        try
        {
            Part(root.transform, "Bottle body", PrimitiveType.Cylinder, new Vector3(0, 0.045f, 0),
                new Vector3(0.065f, 0.045f, 0.065f), body);
            Part(root.transform, "Neck", PrimitiveType.Cylinder, new Vector3(0, 0.100f, 0),
                new Vector3(0.038f, 0.010f, 0.038f), body);
            Part(root.transform, "Cap", PrimitiveType.Cylinder, new Vector3(0, 0.118f, 0),
                new Vector3(0.044f, 0.008f, 0.044f), cap);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(root.transform, "Label backing", PrimitiveType.Cube, new Vector3(0, 0.052f, side * 0.0325f),
                    new Vector3(0.047f, 0.038f, 0.002f), label);
                var textObject = new GameObject("NaOH label", typeof(TextMesh));
                textObject.transform.SetParent(root.transform, false);
                textObject.transform.localPosition = new Vector3(0, 0.052f, side * 0.0337f);
                textObject.transform.localRotation = Quaternion.Euler(0, side < 0 ? 0 : 180, 0);
                var text = textObject.GetComponent<TextMesh>();
                text.text = "NaOH\n0.100 M";
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 64;
                text.characterSize = 0.008f;
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.color = Color.black;
                textObject.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
                FitLabel(text);
            }
            root.AddComponent<BeakerDrag>();
            root.AddComponent<NaohBottlePour>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log("NaOH bottle created. Assign it to Lab Tray Placement > Reagent Bottle Prefab.");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static Material CreateMaterial(string path, Shader shader, Color color)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(shader) { color = color };
        material.SetFloat("_Smoothness", 0.3f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(part.GetComponent<Collider>());
    }
}
