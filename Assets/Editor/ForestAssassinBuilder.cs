using System;
using System.Collections.Generic;
using System.Linq;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ForestAssassinBuilder
{
    private const string SourceFolder = "Assets/Art/EnemyAnimations/Forest/ForestAssesing";
    private const string AnimationFolder = SourceFolder + "/Animations";
    private const string ControllerPath = AnimationFolder + "/ForestAssassin.controller";
    private const string PrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_ForestAssassin.prefab";
    // First Idle: 404 px from crown to foot. RangedEnemy_Triple: 410 px,
    // with a world Y scale of 1.5 * 0.5292096. Both sprites are 350 PPU.
    private const float VisualScale = 410f * 1.5f * 0.5292096f / 404f;
    private const float SizeRatio = VisualScale / 0.76f;
    private const float GroundY = -0.44f;
    private const float IdleFootY = 57f / 350f;

    [MenuItem("Echo Afterlight/Enemies/Build Forest Assassin")]
    public static void Build()
    {
        EnsureFolder(AnimationFolder);

        Sprite[] idleSprites = LoadSprites("ForestAssIdle");
        Sprite[] walkSprites = LoadSprites("ForestAssWalk");
        Sprite[] runSprites = LoadSprites("ForestAssRun");
        Sprite[] attackSprites = LoadSprites("ForestAssAttack");
        RequireFrameCount(idleSprites, 8, "Idle");
        RequireFrameCount(walkSprites, 8, "Walk");
        RequireFrameCount(runSprites, 8, "Run");
        RequireFrameCount(attackSprites, 12, "Attack");

        AnimationClip idle = CreateSpriteClip("ForestAssassin_Idle", idleSprites, 6f, true);
        AnimationClip walk = CreateSpriteClip("ForestAssassin_Walk", walkSprites, 8f, true);
        AnimationClip run = CreateSpriteClip("ForestAssassin_Run", runSprites, 14f, true);
        AnimationClip attack = CreateSpriteClip("ForestAssassin_Attack", attackSprites, 20f, false);
        SetAttackEvents(attack, attackSprites.Length, 20f);
        AnimatorController controller = CreateController(idle, walk, run, attack);
        CreatePrefab(controller, idleSprites[0]);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"FOREST_ASSASSIN_BUILD_OK Idle={idleSprites.Length} Walk={walkSprites.Length} Run={runSprites.Length} Attack={attackSprites.Length} Prefab={PrefabPath}");
    }

    private static Sprite[] LoadSprites(string textureName)
    {
        string path = $"{SourceFolder}/{textureName}.png";
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(sprite => ParseFrameIndex(sprite.name))
            .ToArray();
    }

    private static int ParseFrameIndex(string name)
    {
        int separator = name.LastIndexOf('_');
        return separator >= 0 && int.TryParse(name.Substring(separator + 1), out int index)
            ? index
            : int.MaxValue;
    }

    private static void RequireFrameCount(Sprite[] sprites, int expected, string label)
    {
        if (sprites.Length != expected)
        {
            throw new InvalidOperationException($"Forest Assassin {label}: expected {expected} sprites but found {sprites.Length}.");
        }
    }

    private static AnimationClip CreateSpriteClip(string clipName, IReadOnlyList<Sprite> sprites, float fps, bool loop)
    {
        string path = $"{AnimationFolder}/{clipName}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = clipName };
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.frameRate = fps;
        EditorCurveBinding binding = new EditorCurveBinding
        {
            path = string.Empty,
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        settings.stopTime = sprites.Count / fps;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (!loop)
        {
            AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
        }

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void SetAttackEvents(AnimationClip clip, int frameCount, float fps)
    {
        // Frames 3-9 contain the committed katana sweep; anticipation and settle frames stay harmless.
        float duration = frameCount / fps;
        AnimationEvent[] events =
        {
            new AnimationEvent { time = 3f / fps, functionName = "AnimationEvent_OpenAttackHitbox" },
            new AnimationEvent { time = 10f / fps, functionName = "AnimationEvent_CloseAttackHitbox" },
            new AnimationEvent { time = duration - 0.001f, functionName = "AnimationEvent_CompleteAttack" }
        };
        AnimationUtility.SetAnimationEvents(clip, events);
        EditorUtility.SetDirty(clip);
    }

    private static AnimatorController CreateController(AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip attack)
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        machine.entryPosition = new Vector3(25f, 25f);
        machine.AddState("Idle", new Vector3(220f, 20f)).motion = idle;
        machine.AddState("Walk", new Vector3(220f, 90f)).motion = walk;
        machine.AddState("Run", new Vector3(220f, 160f)).motion = run;
        machine.AddState("Attack", new Vector3(220f, 230f)).motion = attack;
        machine.defaultState = machine.states.First(state => state.state.name == "Idle").state;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void CreatePrefab(RuntimeAnimatorController controller, Sprite idleSprite)
    {
        GameObject root = new GameObject("BasicEnemy_ForestAssassin");
        try
        {
            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            PhysicsMaterial2D noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Settings/PlayerNoFriction.physicsMaterial2D");
            body.sharedMaterial = noFriction;

            BoxCollider2D bodyCollider = root.AddComponent<BoxCollider2D>();
            bodyCollider.size = new Vector2(0.38f, 0.82f) * SizeRatio;
            bodyCollider.offset = new Vector2(0f, GroundY + bodyCollider.size.y * 0.5f);

            DamageableDummy damageable = root.AddComponent<DamageableDummy>();
            SerializedObject damageableObject = new SerializedObject(damageable);
            damageableObject.FindProperty("maxHealth").intValue = 50;
            damageableObject.FindProperty("deactivateOnDeath").boolValue = false;
            damageableObject.FindProperty("essenceReward").floatValue = 1f;
            damageableObject.ApplyModifiedPropertiesWithoutUndo();

            GameObject visual = new GameObject("ForestAssassin Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, GroundY - IdleFootY * VisualScale, 0f);
            visual.transform.localScale = new Vector3(VisualScale, VisualScale, 1f);
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = idleSprite;
            renderer.sortingOrder = 3;
            GameObject blinkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Melee/BlinkMelee.prefab");
            SpriteRenderer blinkRenderer = blinkPrefab != null ? blinkPrefab.GetComponentInChildren<SpriteRenderer>() : null;
            if (blinkRenderer != null) renderer.sharedMaterial = blinkRenderer.sharedMaterial;
            Animator animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            GameObject hitboxObject = new GameObject("ForestAssassin Attack Hitbox");
            hitboxObject.transform.SetParent(root.transform, false);
            hitboxObject.transform.localPosition = new Vector3(0.56f * SizeRatio, GroundY + 0.42f * SizeRatio, 0f);
            BoxCollider2D hitboxCollider = hitboxObject.AddComponent<BoxCollider2D>();
            hitboxCollider.isTrigger = true;
            hitboxCollider.size = new Vector2(1.15f, 0.72f) * SizeRatio;
            hitboxCollider.enabled = false;
            MeleeWeaponHitbox weaponHitbox = hitboxObject.AddComponent<MeleeWeaponHitbox>();

            ForestAssassinAI ai = root.AddComponent<ForestAssassinAI>();
            ForestAssassinAnimationRelay relay = visual.AddComponent<ForestAssassinAnimationRelay>();
            SetObjectReference(ai, "weaponHitbox", weaponHitbox);
            SetObjectReference(ai, "weaponHitboxTransform", hitboxObject.transform);
            SetObjectReference(ai, "animator", animator);
            SetObjectReference(ai, "visualRenderer", renderer);
            SetObjectReference(ai, "visualRoot", visual);
            SerializedObject aiObject = new SerializedObject(ai);
            aiObject.FindProperty("detectionRange").floatValue = 20f;
            aiObject.FindProperty("loseTargetRange").floatValue = 26f;
            aiObject.FindProperty("patrolSpeed").floatValue = 1.5f;
            aiObject.FindProperty("chaseSpeed").floatValue = 9f;
            aiObject.FindProperty("blinkActivationRange").floatValue = 4f;
            aiObject.FindProperty("blinkBehindOffset").floatValue = 0.85f;
            aiObject.FindProperty("blinkDuration").floatValue = 0.1f;
            aiObject.FindProperty("blinkCooldown").floatValue = 2.5f;
            aiObject.FindProperty("attackRange").floatValue = 1.15f;
            aiObject.FindProperty("attackWindup").floatValue = 0.15f;
            aiObject.FindProperty("attackActiveDuration").floatValue = 0.35f;
            aiObject.FindProperty("attackDuration").floatValue = 0.6f;
            aiObject.FindProperty("attackCooldown").floatValue = 0.8f;
            aiObject.FindProperty("attackDamage").intValue = 1;
            aiObject.ApplyModifiedPropertiesWithoutUndo();
            SetObjectReference(relay, "owner", ai);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void SetObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null) throw new InvalidOperationException($"Missing serialized property {target.GetType().Name}.{propertyName}");
        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
