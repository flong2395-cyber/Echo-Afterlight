using System;
using System.Linq;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEngine;

public static class RangedEnemyTriplePrefabBuilder
{
    private const string SourcePath = "Assets/Prefabs/Enemies/Ranged/RangedEnemy.prefab";
    private const string TargetPath = "Assets/Prefabs/Enemies/Ranged/RangedEnemy_Triple.prefab";

    [MenuItem("Echo Afterlight/Enemies/Rebuild Ranged Enemy Triple")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath) == null)
        {
            throw new InvalidOperationException($"Missing source prefab: {SourcePath}");
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(TargetPath) == null
            && !AssetDatabase.CopyAsset(SourcePath, TargetPath))
        {
            throw new InvalidOperationException($"Could not copy prefab to: {TargetPath}");
        }

        GameObject root = PrefabUtility.LoadPrefabContents(TargetPath);
        try
        {
            root.name = "RangedEnemy_Triple";
            RangedEnemyAI controller = root.GetComponent<RangedEnemyAI>();
            if (controller == null)
            {
                throw new InvalidOperationException("RangedEnemyAI is missing from copied prefab.");
            }

            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("projectilesPerBurst").intValue = 3;
            serializedController.FindProperty("burstShotInterval").floatValue = 0.35f;
            serializedController.FindProperty("burstCooldown").floatValue = 3f;
            serializedController.FindProperty("enablePatrolIdle").boolValue = true;
            serializedController.FindProperty("patrolIdleIntervalMin").floatValue = 4f;
            serializedController.FindProperty("patrolIdleIntervalMax").floatValue = 8f;
            serializedController.FindProperty("patrolIdleDurationMin").floatValue = 2f;
            serializedController.FindProperty("patrolIdleDurationMax").floatValue = 4f;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, TargetPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Validate();
        Debug.Log($"Created and validated {TargetPath}");
    }

    public static void BuildFromCommandLine()
    {
        Build();
    }

    [MenuItem("Echo Afterlight/Enemies/Validate Ranged Enemy Triple")]
    public static void Validate()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
        GameObject triple = AssetDatabase.LoadAssetAtPath<GameObject>(TargetPath);
        if (source == null || triple == null)
        {
            throw new InvalidOperationException("Both ranged enemy prefabs must exist.");
        }

        ValidateConfiguration(source, 1, false, "RangedEnemy");
        ValidateConfiguration(triple, 3, true, "RangedEnemy_Triple");

        Type[] sourceComponents = source.GetComponents<Component>()
            .Select(component => component.GetType())
            .ToArray();
        Type[] tripleComponents = triple.GetComponents<Component>()
            .Select(component => component.GetType())
            .ToArray();
        if (!sourceComponents.SequenceEqual(tripleComponents))
        {
            throw new InvalidOperationException("Root component sets differ between prefabs.");
        }

        RangedEnemyAI sourceController = source.GetComponent<RangedEnemyAI>();
        RangedEnemyAI tripleController = triple.GetComponent<RangedEnemyAI>();
        SerializedObject sourceData = new SerializedObject(sourceController);
        SerializedObject tripleData = new SerializedObject(tripleController);
        UnityEngine.Object sourceProjectile = sourceData.FindProperty("projectileTemplate").objectReferenceValue;
        UnityEngine.Object tripleProjectile = tripleData.FindProperty("projectileTemplate").objectReferenceValue;
        if (sourceProjectile == null || sourceProjectile != tripleProjectile)
        {
            throw new InvalidOperationException("Projectile asset reference differs between prefabs.");
        }

        string[] internalReferences = { "telegraphVisual", "enemyVisual" };
        foreach (string propertyName in internalReferences)
        {
            Transform sourceReference = sourceData.FindProperty(propertyName).objectReferenceValue as Transform;
            Transform tripleReference = tripleData.FindProperty(propertyName).objectReferenceValue as Transform;
            if (sourceReference == null
                || tripleReference == null
                || !sourceReference.IsChildOf(source.transform)
                || !tripleReference.IsChildOf(triple.transform))
            {
                throw new InvalidOperationException($"Invalid internal reference: {propertyName}");
            }
        }
    }

    public static void ValidateFromCommandLine()
    {
        Validate();
        Debug.Log("Ranged enemy prefab validation passed.");
    }

    private static void ValidateConfiguration(
        GameObject prefab,
        int expectedProjectiles,
        bool expectedPatrolIdle,
        string expectedName)
    {
        if (prefab.name != expectedName)
        {
            throw new InvalidOperationException(
                $"Expected prefab name {expectedName}, got {prefab.name}.");
        }

        RangedEnemyAI controller = prefab.GetComponent<RangedEnemyAI>();
        if (controller == null)
        {
            throw new InvalidOperationException($"RangedEnemyAI missing on {expectedName}.");
        }

        SerializedObject data = new SerializedObject(controller);
        if (data.FindProperty("projectilesPerBurst").intValue != expectedProjectiles
            || data.FindProperty("enablePatrolIdle").boolValue != expectedPatrolIdle)
        {
            throw new InvalidOperationException($"Unexpected controller configuration on {expectedName}.");
        }

        if (expectedProjectiles > 1
            && (!Mathf.Approximately(data.FindProperty("burstShotInterval").floatValue, 0.35f)
                || !Mathf.Approximately(data.FindProperty("burstCooldown").floatValue, 3f)
                || !Mathf.Approximately(data.FindProperty("patrolIdleIntervalMin").floatValue, 4f)
                || !Mathf.Approximately(data.FindProperty("patrolIdleIntervalMax").floatValue, 8f)
                || !Mathf.Approximately(data.FindProperty("patrolIdleDurationMin").floatValue, 2f)
                || !Mathf.Approximately(data.FindProperty("patrolIdleDurationMax").floatValue, 4f)))
        {
            throw new InvalidOperationException($"Triple timing configuration is invalid on {expectedName}.");
        }
    }
}
