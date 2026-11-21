using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EchoAfterlight.Visuals;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class HitImpactVFXAssetBuilder
{
    private const float FrameRate = 24f;
    private const float ClipDuration = 0.25f;
    private const int FrameCount = 6;
    private const int SortingOrder = 40;
    private const string SourceFolder =
        "Assets/Art/PlayerAnimations/BasicAttack/HitImpact";
    private const string AnimationFolder = SourceFolder + "/Animations";
    private const string PrefabFolder = "Assets/Resources/CombatVFX";

    [InitializeOnLoadMethod]
    private static void RebuildMissingAssetsAfterReload()
    {
        EditorApplication.delayCall += () =>
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    $"{AnimationFolder}/HitImpact_A1.anim") == null)
            {
                Rebuild();
            }
        };
    }

    [MenuItem("Echo Afterlight/VFX/Rebuild Basic Hit Impacts _F8")]
    public static void Rebuild()
    {
        Directory.CreateDirectory(AnimationFolder);
        Directory.CreateDirectory(PrefabFolder);

        for (int attack = 1; attack <= 3; attack++)
        {
            BuildAttack(attack);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("HitImpact A1, A2 and A3 assets rebuilt successfully.");
    }

    private static void BuildAttack(int attack)
    {
        string assetName = $"HitImpact_A{attack}";
        string texturePath = $"{SourceFolder}/{assetName}.png";
        List<Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath)
            .OfType<Sprite>()
            .OrderBy(sprite => ParseFrameIndex(sprite.name))
            .ToList();

        if (sprites.Count != FrameCount)
        {
            throw new InvalidOperationException(
                $"{texturePath} must contain exactly {FrameCount} sprites; found {sprites.Count}.");
        }

        AnimationClip clip = BuildClip(assetName, sprites);
        RuntimeAnimatorController controller = BuildController(assetName, clip);
        BuildPrefab(attack, assetName, sprites[0], controller);
    }

    private static AnimationClip BuildClip(string assetName, IReadOnlyList<Sprite> sprites)
    {
        string clipPath = $"{AnimationFolder}/{assetName}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        clip.name = assetName;
        clip.frameRate = FrameRate;
        EditorCurveBinding binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = string.Empty,
            propertyName = "m_Sprite"
        };
        ObjectReferenceKeyframe[] frames = new ObjectReferenceKeyframe[FrameCount];
        for (int i = 0; i < FrameCount; i++)
        {
            frames[i] = new ObjectReferenceKeyframe
            {
                time = i / FrameRate,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        settings.startTime = 0f;
        settings.stopTime = ClipDuration;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static RuntimeAnimatorController BuildController(
        string assetName,
        Motion clip)
    {
        string controllerPath = $"{AnimationFolder}/{assetName}.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        for (int i = stateMachine.states.Length - 1; i >= 0; i--)
        {
            stateMachine.RemoveState(stateMachine.states[i].state);
        }

        AnimatorState state = stateMachine.AddState(assetName);
        state.motion = clip;
        stateMachine.defaultState = state;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void BuildPrefab(
        int attack,
        string assetName,
        Sprite firstFrame,
        RuntimeAnimatorController controller)
    {
        GameObject root = new GameObject(assetName);
        try
        {
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = firstFrame;
            renderer.sortingLayerName = "Default";
            renderer.sortingOrder = SortingOrder;

            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            HitImpactVFX effect = root.AddComponent<HitImpactVFX>();
            SerializedObject serializedEffect = new SerializedObject(effect);
            serializedEffect.FindProperty("impactType").enumValueIndex = attack - 1;
            serializedEffect.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serializedEffect.FindProperty("animator").objectReferenceValue = animator;
            serializedEffect.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{assetName}.prefab");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static int ParseFrameIndex(string spriteName)
    {
        int separator = spriteName.LastIndexOf('_');
        return separator >= 0 && int.TryParse(spriteName.Substring(separator + 1), out int index)
            ? index
            : int.MaxValue;
    }
}
