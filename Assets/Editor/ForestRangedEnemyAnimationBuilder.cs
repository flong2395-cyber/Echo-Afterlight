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
    private const string Idle1ClipPath = ForestFolder + "/Forest_Idle1.anim";
    private const string Idle2ClipPath = ForestFolder + "/Forest_Idle2.anim";
    private const string WalkClipPath = ForestFolder + "/Forest_Walk.anim";
    private const string ControllerPath = ForestFolder + "/ForestRangedEnemy.controller";
    private const string TriplePrefabPath = "Assets/Prefabs/Enemies/Ranged/RangedEnemy_Triple.prefab";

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
        Sprite[] idle1Sprites = LoadAndValidateSprites(Idle1TexturePath, "ForestIdle1", 5);
        Sprite[] idle2Sprites = LoadAndValidateSprites(Idle2TexturePath, "ForestIdle2", 5);
        Sprite[] walkSprites = LoadAndValidateSprites(WalkTexturePath, "ForestWalk", 8);

        AnimationClip idle1 = CreateOrReplaceClip(Idle1ClipPath, idle1Sprites, 6f);
        AnimationClip idle2 = CreateOrReplaceClip(Idle2ClipPath, idle2Sprites, 6f);
        AnimationClip walk = CreateOrReplaceClip(WalkClipPath, walkSprites, 8f);
        CreateOrReplaceController(idle1, idle2, walk);
    }

    private static Sprite[] LoadAndValidateSprites(
        string texturePath,
        string spritePrefix,
        int expectedCount)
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

        foreach (Sprite sprite in sprites)
        {
            if (!Mathf.Approximately(sprite.rect.width, 368f)
                || !Mathf.Approximately(sprite.rect.height, 580f)
                || !Approximately(sprite.pivot, new Vector2(184f, 0f)))
            {
                throw new InvalidOperationException(
                    $"Invalid crop or pivot on {sprite.name}: rect={sprite.rect}, pivot={sprite.pivot}.");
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

    private static AnimationClip CreateOrReplaceClip(
        string path,
        IReadOnlyList<Sprite> sprites,
        float framesPerSecond)
    {
        AssetDatabase.DeleteAsset(path);
        AnimationClip clip = new AnimationClip
        {
            name = System.IO.Path.GetFileNameWithoutExtension(path),
            frameRate = framesPerSecond,
            wrapMode = WrapMode.Loop
        };
        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / framesPerSecond,
                value = sprites[i]
            };
        }

        EditorCurveBinding binding = new EditorCurveBinding
        {
            path = string.Empty,
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
        SerializedObject clipData = new SerializedObject(clip);
        clipData.FindProperty("m_AnimationClipSettings.m_LoopTime").boolValue = true;
        clipData.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static void CreateOrReplaceController(
        AnimationClip idle1,
        AnimationClip idle2,
        AnimationClip walk)
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState idle1State = stateMachine.AddState("Idle1", new Vector3(250f, 20f));
        AnimatorState idle2State = stateMachine.AddState("Idle2", new Vector3(250f, 100f));
        AnimatorState walkState = stateMachine.AddState("Walk", new Vector3(250f, 180f));
        AnimatorState attackState = stateMachine.AddState("Attack", new Vector3(250f, 260f));
        idle1State.motion = idle1;
        idle2State.motion = idle2;
        walkState.motion = walk;
        attackState.motion = idle1;
        stateMachine.defaultState = idle1State;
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
            visual.localPosition = Vector3.zero;
            visual.localScale = new Vector3(1f, 0.6f, 1f);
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
            aiData.FindProperty("patrolIdle2Chance").floatValue = 0.35f;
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
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (idle1 == null || idle2 == null || walk == null || controller == null)
        {
            throw new InvalidOperationException("One or more Forest animation assets are missing.");
        }

        if (!Mathf.Approximately(idle1.frameRate, 6f)
            || !Mathf.Approximately(idle2.frameRate, 6f)
            || !Mathf.Approximately(walk.frameRate, 8f))
        {
            throw new InvalidOperationException("Forest clip frame rates are invalid.");
        }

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
            || controller.layers[0].stateMachine.entryTransitions.Length != 0)
        {
            throw new InvalidOperationException("Forest controller has unwanted automatic transitions.");
        }
    }
}
