using System.Collections.Generic;
using EchoAfterlight.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CameraLightSporesPrefabBuilder
{
    private const string ShaderName = "EchoAfterlight/Camera Light Spores";
    private const string MaterialPath = "Assets/Materials/VFX/CameraLightSpores.mat";
    private const string PrefabPath = "Assets/Prefabs/VFX/CameraLightSpores.prefab";
    private const string ScenePath = "Assets/Scenes/Prologue.unity";

    [MenuItem("Tools/Echo Afterlight/Build Camera Light Spores")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Camera Light Spores cannot be built while entering or running Play Mode.");
            return;
        }

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogError("Save or discard open scene changes before building Camera Light Spores.");
                return;
            }
        }

        AssetDatabase.ImportAsset(
            "Assets/Shaders/CameraLightSpores.shader",
            ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"Shader '{ShaderName}' was not found.");
            return;
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader)
            {
                name = "CameraLightSpores",
                enableInstancing = true,
                renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent
            };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else
        {
            material.shader = shader;
            material.enableInstancing = true;
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
        }

        GameObject root = new GameObject("CameraLightSpores");
        ParticleSystem particleSystem = root.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particleSystem.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 32;
        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.enabled = false;

        ParticleSystemRenderer particleRenderer = root.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = material;
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.alignment = ParticleSystemRenderSpace.View;
        particleRenderer.sortingLayerName = "Default";
        particleRenderer.sortingOrder = 5;
        particleRenderer.enableGPUInstancing = true;
        root.AddComponent<CameraLightSpores>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        if (prefab == null)
        {
            Debug.LogError($"Could not create prefab '{PrefabPath}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            if (FindInScene(scene, "CameraLightSpores") == null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.name = "CameraLightSpores";
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                instance.transform.localScale = Vector3.one;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Camera Light Spores prefab created and integrated exclusively into Prologue.");
    }

    [MenuItem("Tools/Echo Afterlight/Verify Camera Light Spores Runtime")]
    public static void VerifyRuntime()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("Enter Play Mode before verifying Camera Light Spores.");
            return;
        }

        CameraLightSpores spores = Object.FindAnyObjectByType<CameraLightSpores>();
        UnityEngine.Camera camera = UnityEngine.Camera.main;
        if (spores == null || camera == null)
        {
            Debug.LogError("Camera Light Spores runtime verification could not find the effect or Main Camera.");
            return;
        }

        ParticleSystem particleSystem = spores.GetComponent<ParticleSystem>();
        ParticleSystemRenderer particleRenderer = spores.GetComponent<ParticleSystemRenderer>();
        ParticleSystem.Particle[] particles = new ParticleSystem.Particle[particleSystem.main.maxParticles];
        int count = particleSystem.GetParticles(particles);
        float halfHeight = camera.orthographicSize;
        float halfWidth = halfHeight * camera.aspect;
        Rect visibleRect = new Rect(
            camera.transform.position.x - halfWidth,
            camera.transform.position.y - halfHeight,
            halfWidth * 2f,
            halfHeight * 2f);

        int insideCount = 0;
        float minimumObservedSize = float.PositiveInfinity;
        float maximumObservedSize = 0f;
        float minimumObservedSpeed = float.PositiveInfinity;
        float maximumObservedSpeed = 0f;
        HashSet<int> directionBuckets = new HashSet<int>();
        for (int i = 0; i < count; i++)
        {
            ParticleSystem.Particle particle = particles[i];
            if (visibleRect.Contains(particle.position))
            {
                insideCount++;
            }

            minimumObservedSize = Mathf.Min(minimumObservedSize, particle.startSize);
            maximumObservedSize = Mathf.Max(maximumObservedSize, particle.startSize);
            float speed = particle.velocity.magnitude;
            minimumObservedSpeed = Mathf.Min(minimumObservedSpeed, speed);
            maximumObservedSpeed = Mathf.Max(maximumObservedSpeed, speed);
            float angle = Mathf.Atan2(particle.velocity.y, particle.velocity.x) * Mathf.Rad2Deg;
            directionBuckets.Add(Mathf.FloorToInt(Mathf.Repeat(angle, 360f) / 30f));
        }

        bool valid = count >= 25
            && count <= 40
            && insideCount >= Mathf.FloorToInt(count * 0.8f)
            && directionBuckets.Count >= 4
            && minimumObservedSize >= 0.024f
            && maximumObservedSize <= 0.091f
            && particleRenderer.sortingOrder < 10
            && particleRenderer.sharedMaterial != null;

        string result =
            $"Camera Light Spores runtime verification: particles={count}, inside={insideCount}, "
            + $"directionBuckets={directionBuckets.Count}, speed={minimumObservedSpeed:F3}-{maximumObservedSpeed:F3}, "
            + $"size={minimumObservedSize:F3}-{maximumObservedSize:F3}, "
            + $"orthographicSize={camera.orthographicSize:F2}, aspect={camera.aspect:F3}, "
            + $"sortingOrder={particleRenderer.sortingOrder}, material={particleRenderer.sharedMaterial.name}.";

        if (valid)
        {
            Debug.Log(result, spores);
        }
        else
        {
            Debug.LogError(result, spores);
        }
    }

    private static GameObject FindInScene(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == objectName)
                {
                    return transforms[i].gameObject;
                }
            }
        }

        return null;
    }
}
