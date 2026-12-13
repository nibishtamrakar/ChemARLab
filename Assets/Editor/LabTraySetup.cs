using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;

public static class LabTraySetup
{
    [MenuItem("ChemAR/Build Tray Android APK")]
    public static void BuildAndroid()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Exit Play Mode first.");
        System.IO.Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = "Builds/ChemARLab_tray.apk",
            target = BuildTarget.Android,
            options = BuildOptions.Development
        });
        Debug.Log("ChemAR tray build: " + report.summary.result + "; errors: " + report.summary.totalErrors);
    }

    [MenuItem("ChemAR/Configure Anchored Lab Tray")]
    public static void Configure()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Exit Play Mode before configuring.");
        if (SceneManager.GetActiveScene().path != "Assets/Scenes/SampleScene.unity")
            throw new System.InvalidOperationException("Open the ChemAR SampleScene first.");
        var planes = Object.FindAnyObjectByType<ARPlaneManager>();
        if (planes == null) throw new System.InvalidOperationException("No AR plane manager in scene.");
        // Keep the template assets intact; disable only their scene instances.
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == "UI") { Undo.RecordObject(root, "Disable template UI"); root.SetActive(false); }
        }
        foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (behaviour == null) continue;
            string type = behaviour.GetType().Name;
            if (type == "ShowLargestPlane" || type == "GuitarPickFlask" || type == "ARTrackedImageManager" ||
                type == "ObjectSpawner" || type == "ARInteractorSpawnTrigger" || type == "ARContactSpawnTrigger" ||
                type == "ARTemplateMenuManager" || type == "GoalManager")
            {
                Undo.RecordObject(behaviour, "Disable template interaction");
                behaviour.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(behaviour);
            }
        }
        var placement = planes.GetComponent<LabTrayPlacement>();
        if (placement == null) placement = Undo.AddComponent<LabTrayPlacement>(planes.gameObject);
        const string materialPath = "Assets/LabTraySurface.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var serialized = new SerializedObject(placement);
        serialized.FindProperty("trayMaterial").objectReferenceValue = material;
        serialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = planes.gameObject;
        Debug.Log("ChemAR: anchored lab tray configured and scene saved.");
    }
}
