using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ForestRangedEnemyAnimationBuilder
{
    private const string ForestFolder = "Assets/Art/EnemyAnimations/Forest";
    private const string Idle1TexturePath = ForestFolder + "/ForestIdle1.png";
    private const string Idle2TexturePath = ForestFolder + "/ForestIdle2.png";
    private const string WalkTexturePath = ForestFolder + "/ForestWalk.png";
    private const string AttackTexturePath = ForestFolder + "/Forestattack.png";
    private const string Idle1ClipPath = ForestFolder + "/Forest_Idle1.anim";
    private const string Idle2ClipPath = ForestFolder + "/Forest_Idle2.anim";
    private const string WalkClipPath = ForestFolder + "/Forest_Walk.anim";
    private const string AttackClipPath = ForestFolder + "/Forest_Attack.anim";
    private const string ControllerPath = ForestFolder + "/ForestRangedEnemy.controller";
    private const string TriplePrefabPath = "Assets/Prefabs/Enemies/Ranged/RangedEnemy_Triple.prefab";
    private const float IdleFramesPerSecond = 1.5f;
    private const float WalkFramesPerSecond = 7f;
    private const float AttackFramesPerSecond = 10f;
    private const float AttackDuration = 0.8f;
    private const float AttackProjectileTime = 0.5f;
    private const float TelegraphTime = 0.4f;
    private const int ProjectilesPerBurst = 3;
    private const float BurstShotInterval = AttackDuration;
    private const float BurstCooldown = 3f;
    private const float PatrolIdleIntervalMin = 6f;
    private const float PatrolIdleIntervalMax = 10f;
    private const float PatrolIdleSequenceAChance = 0.35f;
    private const float PatrolResumeAccelerationDuration = 0.25f;
    private const float PatrolAnimationTransitionDuration = 0.20f;
    private const float CombatAnimationTransitionDuration = 0.08f;
    private static readonly Vector2[] Idle1PivotPixels =
    {
        new Vector2(186f, 1f),
        new Vector2(190f, 7f),
        new Vector2(176f, 4f),
        new Vector2(171f, 1f),
        new Vector2(151f, 1f)
    };
    private static readonly Vector2[] Idle2PivotPixels =
    {
        new Vector2(180f, 1f),
        new Vector2(165f, 0f),
        new Vector2(155f, 0f),
        new Vector2(139f, 2f),
        new Vector2(141f, 3f)
    };
    private static readonly Vector2[] AttackPivotPixels =
    {
        new Vector2(192f, 2f),
        new Vector2(197f, 3f),
        new Vector2(210f, 5f),
        new Vector2(211f, 4f),
        new Vector2(211f, 5f),
        new Vector2(209f, 4f),
        new Vector2(231f, 4f),
        new Vector2(254f, 4f)
    };

    [MenuItem("Echo Afterlight/Enemies/Build Forest Ranged Enemy Animations")]
    public static void Build()
    {
        CreateAnimationAssets();
        ConfigureTriplePrefab();
        Validate();
        AssetDatabase.SaveAssets();
        Debug.Log("Forest animations and RangedEnemy_Triple integration built successfully.");
    }

    public static void BuildFromCommandLine()
    {
        Build();
    }

    public static void CreateAnimationAssetsFromCommandLine()
    {
        CreateAnimationAssets();
        AssetDatabase.SaveAssets();
        Debug.Log("Forest animation assets built successfully.");
    }

    private static void CreateAnimationAssets()
    {
        Sprite[] idle1Sprites = LoadAndValidateSprites(
            Idle1TexturePath,
            "ForestIdle1",
            5,
            Idle1PivotPixels);
        Sprite[] idle2Sprites = LoadAndValidateSprites(
            Idle2TexturePath,
            "ForestIdle2",
            5,
            Idle2PivotPixels);
        Sprite[] walkSprites = LoadAndValidateSprites(WalkTexturePath, "ForestWalk", 8);
        Sprite[] attackSprites = LoadAndValidateSprites(
            AttackTexturePath,
            "Forestattack",
            8,
            AttackPivotPixels,
            565f,
            580f);

        AnimationClip idle1 = CreateOrUpdateClip(
            Idle1ClipPath,
            idle1Sprites,
            IdleFramesPerSecond,
            true);
        AnimationClip idle2 = CreateOrUpdateClip(
            Idle2ClipPath,
            idle2Sprites,
            IdleFramesPerSecond,
            true);
        AnimationClip walk = CreateOrUpdateClip(
            WalkClipPath,
            walkSprites,
            WalkFramesPerSecond,
            true);
        AnimationClip attack = CreateOrUpdateClip(
            AttackClipPath,
            attackSprites,
            AttackFramesPerSecond,
            false);
        CreateOrUpdateController(idle1, idle2, walk, attack);
    }

    private static Sprite[] LoadAndValidateSprites(
        string texturePath,
        string spritePrefix,
        int expectedCount,
        IReadOnlyList<Vector2> expectedPivotPixels = null,
        float expectedWidth = 368f,
        float expectedHeight = 580f)
    {
        TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer == null
            || importer.spriteImportMode != SpriteImportMode.Multiple
            || !Mathf.Approximately(importer.spritePixelsPerUnit, 350f))
        {
            throw new InvalidOperationException(
                $"{texturePath} must be Multiple with 350 Pixels Per Unit.");
        }

        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath)
            .OfType<Sprite>()
            .Where(sprite => sprite.name.StartsWith(spritePrefix + "_", StringComparison.Ordinal))
            .OrderBy(sprite => ParseFrameIndex(sprite.name))
            .ToArray();
        if (sprites.Length != expectedCount)
        {
            throw new InvalidOperationException(
                $"Expected {expectedCount} frames in {texturePath}, found {sprites.Length}.");
        }

        if (expectedPivotPixels != null && expectedPivotPixels.Count != expectedCount)
        {
            throw new InvalidOperationException(
                $"Expected {expectedCount} pivot definitions for {texturePath}.");
        }

        for (int i = 0; i < sprites.Length; i++)
        {
            Sprite sprite = sprites[i];
            Vector2 expectedPivot = expectedPivotPixels != null
                ? expectedPivotPixels[i]
                : new Vector2(expectedWidth * 0.5f, 0f);
            if (!Mathf.Approximately(sprite.rect.width, expectedWidth)
                || !Mathf.Approximately(sprite.rect.height, expectedHeight)
                || !Approximately(sprite.pivot, expectedPivot))
            {
                throw new InvalidOperationException(
                    $"Invalid crop or pivot on {sprite.name}: rect={sprite.rect}, "
                    + $"pivot={sprite.pivot}, expected={expectedPivot}.");
            }
        }

        return sprites;
    }

    private static int ParseFrameIndex(string spriteName)
    {
        int separator = spriteName.LastIndexOf('_');
        return separator >= 0 && int.TryParse(spriteName.Substring(separator + 1), out int index)
            ? index
            : int.MaxValue;
    }

    private static bool Approximately(Vector2 a, Vector2 b)
    {
        return Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y);
    }

    private static AnimationClip CreateOrUpdateClip(
        string path,
        IReadOnlyList<Sprite> sprites,
        float framesPerSecond,
        bool loop)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
        {
            AnimationUtility.SetEditorCurve(clip, binding, null);
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            AnimationUtility.SetObjectReferenceCurve(clip, binding, null);
        }

        clip.name = System.IO.Path.GetFileNameWithoutExtension(path);
        clip.frameRate = framesPerSecond;
        clip.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / framesPerSecond,
                value = sprites[i]
            };
        }

        EditorCurveBinding spriteBinding = new EditorCurveBinding
        {
            path = string.Empty,
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);
        SerializedObject clipData = new SerializedObject(clip);
        clipData.FindProperty("m_AnimationClipSettings.m_LoopTime").boolValue = loop;
        clipData.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void CreateOrUpdateController(
        AnimationClip idle1,
        AnimationClip idle2,
        AnimationClip walk,
        AnimationClip attack)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        string[] expectedStates = { "Idle1", "Idle2", "Walk", "Attack" };
        foreach (ChildAnimatorState child in stateMachine.states.ToArray())
        {
            if (!expectedStates.Contains(child.state.name))
            {
                stateMachine.RemoveState(child.state);
            }
        }

        AnimatorState idle1State = GetOrCreateState(
            stateMachine,
            "Idle1",
            new Vector3(250f, 20f));
        AnimatorState idle2State = GetOrCreateState(
            stateMachine,
            "Idle2",
            new Vector3(250f, 100f));
        AnimatorState walkState = GetOrCreateState(
            stateMachine,
            "Walk",
            new Vector3(250f, 180f));
        AnimatorState attackState = GetOrCreateState(
            stateMachine,
            "Attack",
            new Vector3(250f, 260f));
        idle1State.motion = idle1;
        idle2State.motion = idle2;
        walkState.motion = walk;
        attackState.motion = attack;
        stateMachine.defaultState = idle1State;

        foreach (ChildAnimatorState child in stateMachine.states)
        {
            foreach (AnimatorStateTransition transition in child.state.transitions.ToArray())
            {
                child.state.RemoveTransition(transition);
            }
        }

        foreach (AnimatorStateTransition transition in stateMachine.anyStateTransitions.ToArray())
        {
            stateMachine.RemoveAnyStateTransition(transition);
        }

        foreach (AnimatorTransition transition in stateMachine.entryTransitions.ToArray())
        {
            stateMachine.RemoveEntryTransition(transition);
        }

        EditorUtility.SetDirty(controller);
    }

    private static AnimatorState GetOrCreateState(
        AnimatorStateMachine stateMachine,
        string stateName,
        Vector3 position)
    {
        AnimatorState existing = stateMachine.states
            .Select(child => child.state)
            .FirstOrDefault(state => state.name == stateName);
        return existing != null ? existing : stateMachine.AddState(stateName, position);
    }

    private static void ConfigureTriplePrefab()
    {
        RuntimeAnimatorController animatorController =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        Sprite firstIdleSprite = AssetDatabase.LoadAllAssetsAtPath(Idle1TexturePath)
            .OfType<Sprite>()
            .OrderBy(sprite => ParseFrameIndex(sprite.name))
            .First();
        GameObject root = PrefabUtility.LoadPrefabContents(TriplePrefabPath);
        try
        {
            Transform visual = root.transform.Find("Ranged Enemy Visual");
            if (visual == null)
            {
                throw new InvalidOperationException("Ranged Enemy Visual is missing.");
            }

            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            Animator animator = visual.GetComponent<Animator>();
            if (animator == null)
            {
                animator = visual.gameObject.AddComponent<Animator>();
            }

            renderer.sprite = firstIdleSprite;
            renderer.color = Color.white;
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;

            MonoBehaviour ai = root.GetComponents<MonoBehaviour>()
                .FirstOrDefault(component => component != null
                    && component.GetType().Name == "RangedEnemyAI");
            if (ai == null)
            {
                throw new InvalidOperationException("RangedEnemyAI is missing.");
            }

            SerializedObject aiData = new SerializedObject(ai);
            aiData.FindProperty("visualAnimator").objectReferenceValue = animator;
            aiData.FindProperty("visualRenderer").objectReferenceValue = renderer;
            aiData.FindProperty("telegraphTime").floatValue = TelegraphTime;
            aiData.FindProperty("projectilesPerBurst").intValue = ProjectilesPerBurst;
            aiData.FindProperty("burstShotInterval").floatValue = BurstShotInterval;
            aiData.FindProperty("burstCooldown").floatValue = BurstCooldown;
            aiData.FindProperty("synchronizeBurstAnimationToShots").boolValue = true;
            aiData.FindProperty("burstProjectileAnimationTime").floatValue =
                AttackProjectileTime;
            aiData.FindProperty("patrolIdleIntervalMin").floatValue = PatrolIdleIntervalMin;
            aiData.FindProperty("patrolIdleIntervalMax").floatValue = PatrolIdleIntervalMax;
            aiData.FindProperty("patrolIdleDurationMin").floatValue = 0f;
            aiData.FindProperty("patrolIdleDurationMax").floatValue = 0f;
            aiData.FindProperty("enablePatrolIdleSequence").boolValue = true;
            aiData.FindProperty("patrolIdleSequenceAChance").floatValue =
                PatrolIdleSequenceAChance;
            aiData.FindProperty("patrolResumeAccelerationDuration").floatValue =
                PatrolResumeAccelerationDuration;
            aiData.FindProperty("patrolAnimationTransitionDuration").floatValue =
                PatrolAnimationTransitionDuration;
            aiData.FindProperty("combatAnimationTransitionDuration").floatValue =
                CombatAnimationTransitionDuration;
            aiData.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, TriplePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Echo Afterlight/Enemies/Validate Forest Ranged Enemy Animations")]
    public static void Validate()
    {
        AnimationClip idle1 = AssetDatabase.LoadAssetAtPath<AnimationClip>(Idle1ClipPath);
        AnimationClip idle2 = AssetDatabase.LoadAssetAtPath<AnimationClip>(Idle2ClipPath);
        AnimationClip walk = AssetDatabase.LoadAssetAtPath<AnimationClip>(WalkClipPath);
        AnimationClip attack = AssetDatabase.LoadAssetAtPath<AnimationClip>(AttackClipPath);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (idle1 == null
            || idle2 == null
            || walk == null
            || attack == null
            || controller == null)
        {
            throw new InvalidOperationException("One or more Forest animation assets are missing.");
        }

        ValidateClip(idle1, IdleFramesPerSecond, 5, true);
        ValidateClip(idle2, IdleFramesPerSecond, 5, true);
        ValidateClip(walk, WalkFramesPerSecond, 8, true);
        ValidateClip(attack, AttackFramesPerSecond, 8, false);

        LoadAndValidateSprites(
            AttackTexturePath,
            "Forestattack",
            8,
            AttackPivotPixels,
            565f,
            580f);

        string[] expectedStates = { "Idle1", "Idle2", "Walk", "Attack" };
        string[] actualStates = controller.layers[0].stateMachine.states
            .Select(child => child.state.name)
            .OrderBy(name => name)
            .ToArray();
        if (!expectedStates.OrderBy(name => name).SequenceEqual(actualStates))
        {
            throw new InvalidOperationException("Forest controller states are invalid.");
        }

        if (controller.layers[0].stateMachine.anyStateTransitions.Length != 0
            || controller.layers[0].stateMachine.entryTransitions.Length != 0
            || controller.layers[0].stateMachine.states
                .Any(child => child.state.transitions.Length != 0))
        {
            throw new InvalidOperationException("Forest controller has unwanted automatic transitions.");
        }

        AnimatorState attackState = controller.layers[0].stateMachine.states
            .Select(child => child.state)
            .First(state => state.name == "Attack");
        if (attackState.motion != attack)
        {
            throw new InvalidOperationException("Forest Attack state must use Forest_Attack.anim.");
        }

        ValidateTriplePrefabSettings();
    }

    private static void ValidateClip(
        AnimationClip clip,
        float expectedFrameRate,
        int expectedFrames,
        bool expectedLoop)
    {
        if (!Mathf.Approximately(clip.frameRate, expectedFrameRate))
        {
            throw new InvalidOperationException(
                $"{clip.name} must use {expectedFrameRate} FPS, found {clip.frameRate}.");
        }

        EditorCurveBinding[] objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        EditorCurveBinding spriteBinding = objectBindings.FirstOrDefault(
            binding => binding.path == string.Empty
                && binding.type == typeof(SpriteRenderer)
                && binding.propertyName == "m_Sprite");
        ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(
            clip,
            spriteBinding);
        if (objectBindings.Length != 1
            || AnimationUtility.GetCurveBindings(clip).Length != 0
            || frames == null
            || frames.Length != expectedFrames)
        {
            throw new InvalidOperationException(
                $"{clip.name} must animate only SpriteRenderer.m_Sprite "
                + $"with {expectedFrames} frames.");
        }

        float expectedDuration = expectedFrames / expectedFrameRate;
        if (!Mathf.Approximately(clip.length, expectedDuration))
        {
            throw new InvalidOperationException(
                $"{clip.name} must last {expectedDuration} seconds, found {clip.length}.");
        }

        SerializedObject clipData = new SerializedObject(clip);
        bool actualLoop = clipData.FindProperty("m_AnimationClipSettings.m_LoopTime").boolValue;
        if (actualLoop != expectedLoop)
        {
            throw new InvalidOperationException(
                $"{clip.name} loop must be {expectedLoop}, found {actualLoop}.");
        }
    }

    private static void ValidateTriplePrefabSettings()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(TriplePrefabPath);
        try
        {
            MonoBehaviour ai = root.GetComponents<MonoBehaviour>()
                .FirstOrDefault(component => component != null
                    && component.GetType().Name == "RangedEnemyAI");
            if (ai == null)
            {
                throw new InvalidOperationException("RangedEnemyAI is missing.");
            }

            SerializedObject aiData = new SerializedObject(ai);
            ValidateFloat(aiData, "telegraphTime", TelegraphTime);
            if (TelegraphTime > AttackProjectileTime)
            {
                throw new InvalidOperationException(
                    "The telegraph must finish before the synchronized projectile frame.");
            }

            SerializedProperty projectileCount = aiData.FindProperty("projectilesPerBurst");
            if (projectileCount == null || projectileCount.intValue != ProjectilesPerBurst)
            {
                throw new InvalidOperationException(
                    $"RangedEnemy_Triple must fire exactly {ProjectilesPerBurst} projectiles.");
            }

            ValidateFloat(aiData, "burstShotInterval", BurstShotInterval);
            ValidateFloat(aiData, "burstCooldown", BurstCooldown);
            SerializedProperty synchronizeBurst = aiData.FindProperty(
                "synchronizeBurstAnimationToShots");
            if (synchronizeBurst == null || !synchronizeBurst.boolValue)
            {
                throw new InvalidOperationException(
                    "RangedEnemy_Triple must synchronize its burst animation to shots.");
            }

            ValidateFloat(
                aiData,
                "burstProjectileAnimationTime",
                AttackProjectileTime);
            ValidateFloat(aiData, "patrolIdleIntervalMin", PatrolIdleIntervalMin);
            ValidateFloat(aiData, "patrolIdleIntervalMax", PatrolIdleIntervalMax);
            ValidateFloat(aiData, "patrolIdleDurationMin", 0f);
            ValidateFloat(aiData, "patrolIdleDurationMax", 0f);
            if (!aiData.FindProperty("enablePatrolIdleSequence").boolValue)
            {
                throw new InvalidOperationException(
                    "RangedEnemy_Triple must use the three-cycle patrol idle sequence.");
            }

            ValidateFloat(
                aiData,
                "patrolIdleSequenceAChance",
                PatrolIdleSequenceAChance);
            ValidateFloat(
                aiData,
                "patrolResumeAccelerationDuration",
                PatrolResumeAccelerationDuration);
            ValidateFloat(
                aiData,
                "patrolAnimationTransitionDuration",
                PatrolAnimationTransitionDuration);
            ValidateFloat(
                aiData,
                "combatAnimationTransitionDuration",
                CombatAnimationTransitionDuration);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ValidateFloat(
        SerializedObject serializedObject,
        string propertyName,
        float expectedValue)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null || !Mathf.Approximately(property.floatValue, expectedValue))
        {
            throw new InvalidOperationException(
                $"RangedEnemy_Triple {propertyName} must be {expectedValue}.");
        }
    }
}
