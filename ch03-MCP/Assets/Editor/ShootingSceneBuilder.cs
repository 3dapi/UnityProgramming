using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ShootingSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ShootingScene.unity";
    private const string GeometryPath = "Assets/Shooting/ShootingGeometry.asset";

    [MenuItem("Tools/Shooting/Create Shooting Scene")]
    public static void CreateScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
        {
            EditorSceneManager.OpenScene(ScenePath);
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.48f, .53f, .64f);
        RenderSettings.fog = false;
        RenderSettings.skybox = null;

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0, 0, -25);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 6.2f;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 150;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.075f, .12f, .19f);
        camera.allowHDR = true;
        cameraObject.AddComponent<AudioListener>();

        AddLight("Key Light", new Vector3(26, -34, 0), new Color(1f, .89f, .76f), 1.35f);
        AddLight("Cool Fill Light", new Vector3(-15, 47, 0), new Color(.40f, .65f, 1f), .45f);

        GameObject cityObject = new GameObject("Scrolling Invasion City");
        ShootingCity city = cityObject.AddComponent<ShootingCity>();
        city.Build();

        GameObject player = ShootingModels.CreatePlayer();
        player.name = "Player - Vanguard Interceptor";
        player.transform.position = new Vector3(-6.2f, 0f, 0f);

        GameObject hudObject = new GameObject("Arcade HUD");
        ShootingHud hud = hudObject.AddComponent<ShootingHud>();

        GameObject gameObject = new GameObject("Shooting Game");
        ShootingGame game = gameObject.AddComponent<ShootingGame>();
        game.Configure(camera, city, hud, player.transform);

        PersistGeometry(cityObject, player);
        EditorUtility.SetDirty(city);
        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        Selection.activeGameObject = gameObject;

        SceneView lastView = SceneView.lastActiveSceneView;
        if (lastView != null)
        {
            lastView.LookAt(Vector3.zero, Quaternion.identity, 13f, true);
            lastView.Repaint();
        }
        Debug.Log("ShootingScene created at " + ScenePath);
    }

    private static void AddLight(string name, Vector3 euler, Color color, float intensity)
    {
        GameObject obj = new GameObject(name);
        obj.transform.rotation = Quaternion.Euler(euler);
        Light light = obj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
    }

    private static void PersistGeometry(params GameObject[] roots)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Shooting"))
            AssetDatabase.CreateFolder("Assets", "Shooting");

        var objects = new HashSet<Object>();
        foreach (GameObject root in roots)
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh && !AssetDatabase.Contains(filter.sharedMesh))
                    objects.Add(filter.sharedMesh);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (Material material in renderer.sharedMaterials)
                    if (material && !AssetDatabase.Contains(material))
                        objects.Add(material);
        }

        if (objects.Count == 0) return;
        Object first = objects.First();
        string assetPath = AssetDatabase.GenerateUniqueAssetPath(GeometryPath);
        AssetDatabase.CreateAsset(first, assetPath);
        foreach (Object obj in objects)
            if (obj != first)
                AssetDatabase.AddObjectToAsset(obj, assetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(assetPath);
    }

    private static void AddToBuildSettings()
    {
        // The project's old template scene may no longer exist on disk.
        var scenes = EditorBuildSettings.scenes
            .Where(scene => AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path) != null)
            .ToList();
        if (scenes.All(scene => scene.path != ScenePath))
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
