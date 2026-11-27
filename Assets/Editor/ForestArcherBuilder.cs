using System;
using System.Linq;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ForestArcherBuilder
{
    private const string Source = "Assets/Art/EnemyAnimations/Forest/ForestArcher";
    private const string AnimationFolder = Source + "/Animations";
    private const string ControllerPath = AnimationFolder + "/ForestArcher.controller";
    private const string PrefabPath = "Assets/Prefabs/Enemies/Ranged/BasicEnemy_ForestArcher.prefab";
    private const string ProjectilePath = "Assets/Prefabs/Enemies/Ranged/ForestArcherProjectile.prefab";
    // First Idle, frame 0: crown under hood at source row 457 from bottom and pointed feet at row 47;
    // anatomical height = 410 px. Antennae, bow, quiver and the opaque background are excluded.
    private const float AnatomyPixels = 410f;
    private const float TargetAnatomyHeight = .929897f;
    private const float VisualScale = TargetAnatomyHeight * 350f / AnatomyPixels;
    private const float GroundY = -.44f;
    private const float IdleFootPixels = 47f;

    [MenuItem("Echo Afterlight/Enemies/Build Forest Archer")]
    public static void Build()
    {
        EnsureFolder(AnimationFolder);
        Sprite[] idle = Sprites("ForestArcherIdle"); Sprite[] attack = Sprites("ForestArcherAttack"); Sprite[] jump = Sprites("ForestArcherJumpBack");
        Require(idle, 8, "Idle"); Require(attack, 10, "Attack"); Require(jump, 8, "JumpBack");
        AnimationClip idleClip = Clip("ForestArcher_Idle", idle, 6f, true);
        AnimationClip attackClip = Clip("ForestArcher_Attack", attack, 24f, false);
        AnimationClip jumpClip = Clip("ForestArcher_BackJump", jump, 13.333333f, false);
        AnimationClip recovery = Clip("ForestArcher_Recovery", new[] { idle[0] }, 6f, true);
        AnimationClip hurt = Clip("ForestArcher_Hurt", new[] { idle[0] }, 6f, false);
        AnimationClip death = Clip("ForestArcher_Death", new[] { idle[0] }, 6f, false);
        AnimationUtility.SetAnimationEvents(attackClip, new[] { new AnimationEvent { time = 6f / 24f, functionName = "AnimationEvent_FireProjectile" } });
        AnimatorController controller = Controller(idleClip, attackClip, jumpClip, recovery, hurt, death);
        EnemyProjectile projectile = BuildProjectile();
        BuildPrefab(controller, idle[0], projectile);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log($"FOREST_ARCHER_BUILD_OK Idle={idle.Length}@6 Attack={attack.Length}@24 Jump={jump.Length}@13.333 Scale={VisualScale:F9} Height={TargetAnatomyHeight:F6}");
    }

    private static Sprite[] Sprites(string texture) => AssetDatabase.LoadAllAssetsAtPath(Source + "/" + texture + ".png").OfType<Sprite>().OrderBy(s => Index(s.name)).ToArray();
    private static int Index(string name) { int i = name.LastIndexOf('_'); return i >= 0 && int.TryParse(name.Substring(i + 1), out int result) ? result : int.MaxValue; }
    private static void Require(Sprite[] sprites, int expected, string name) { if (sprites.Length != expected) throw new InvalidOperationException($"Forest Archer {name}: expected {expected}, got {sprites.Length}."); }
    private static AnimationClip Clip(string name, Sprite[] sprites, float fps, bool loop)
    {
        string path = AnimationFolder + "/" + name + ".anim"; AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip { name = name }; AssetDatabase.CreateAsset(clip, path); }
        clip.frameRate = fps;
        EditorCurveBinding binding = new EditorCurveBinding { path = string.Empty, type = typeof(SpriteRenderer), propertyName = "m_Sprite" };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, sprites.Select((s, i) => new ObjectReferenceKeyframe { time = i / fps, value = s }).ToArray());
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop; settings.stopTime = sprites.Length / fps; AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip); return clip;
    }
    private static AnimatorController Controller(params AnimationClip[] clips)
    {
        AssetDatabase.DeleteAsset(ControllerPath); AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        string[] names = { "Idle", "Attack", "BackJump", "Recovery", "Hurt", "Death" };
        for (int i = 0; i < names.Length; i++) { AnimatorState state = sm.AddState(names[i], new Vector3(220, 35 + i * 70)); state.motion = clips[i]; if (i == 0) sm.defaultState = state; }
        return controller;
    }
    private static EnemyProjectile BuildProjectile()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath) == null) AssetDatabase.CopyAsset("Assets/Prefabs/Enemies/Ranged/ForestProjectile.prefab", ProjectilePath);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath); EnemyProjectile projectile = prefab.GetComponent<EnemyProjectile>();
        SerializedObject so = new SerializedObject(projectile); so.FindProperty("speed").floatValue = 14f; so.FindProperty("damage").intValue = 1; so.FindProperty("orientToTravelDirection").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
        BoxCollider2D collider = prefab.GetComponent<BoxCollider2D>(); if (collider != null) collider.size = new Vector2(.9f, .22f);
        EditorUtility.SetDirty(prefab); return projectile;
    }
    private static void BuildPrefab(RuntimeAnimatorController controller, Sprite idleSprite, EnemyProjectile projectile)
    {
        GameObject root = new GameObject("BasicEnemy_ForestArcher");
        try
        {
            Rigidbody2D rb = root.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>(); collider.size = new Vector2(.42f, .87f); collider.offset = new Vector2(0, GroundY + collider.size.y * .5f);
            DamageableDummy health = root.AddComponent<DamageableDummy>(); Set(health, "maxHealth", 30); Set(health, "essenceReward", 1f); Set(health, "deactivateOnDeath", false);
            GameObject visual = new GameObject("ForestArcher Visual"); visual.transform.SetParent(root.transform, false); visual.transform.localPosition = new Vector3(0, GroundY - IdleFootPixels / 350f * VisualScale, 0); visual.transform.localScale = Vector3.one * VisualScale;
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>(); renderer.sprite = idleSprite; renderer.sortingOrder = 3;
            Animator animator = visual.AddComponent<Animator>(); animator.runtimeAnimatorController = controller;
            GameObject muzzle = new GameObject("Projectile Spawn"); muzzle.transform.SetParent(root.transform, false); muzzle.transform.localPosition = new Vector3(.43f, .22f, 0);
            ForestArcherAI ai = root.AddComponent<ForestArcherAI>(); ForestArcherAnimationRelay relay = visual.AddComponent<ForestArcherAnimationRelay>();
            Set(ai, "animator", animator); Set(ai, "visualRenderer", renderer); Set(ai, "projectileTemplate", projectile); Set(ai, "projectileSpawnPoint", muzzle.transform);
            Set(ai, "detectionRange", 25f); Set(ai, "minAttackRange", 4f); Set(ai, "maxAttackRange", 20f); Set(ai, "attackCooldown", .15f); Set(ai, "attackDuration", 10f / 24f); Set(ai, "backJumpDistance", 3.5f); Set(ai, "backJumpHeight", .8f); Set(ai, "backJumpDuration", .6f); Set(ai, "backJumpCooldown", .8f); Set(ai, "recoveryDuration", .15f);
            Set(relay, "owner", ai); PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    private static void Set(UnityEngine.Object target, string property, object value) { SerializedObject so = new SerializedObject(target); SerializedProperty p = so.FindProperty(property); if (value is UnityEngine.Object o) p.objectReferenceValue = o; else if (value is float f) p.floatValue = f; else if (value is int i) p.intValue = i; else if (value is bool b) p.boolValue = b; else throw new ArgumentException(property); so.ApplyModifiedPropertiesWithoutUndo(); }
    private static void EnsureFolder(string folder) { string[] pieces = folder.Split('/'); string current = pieces[0]; for (int i = 1; i < pieces.Length; i++) { string next = current + "/" + pieces[i]; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, pieces[i]); current = next; } }
}
