using System;
using System.IO;
using System.Linq;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EchoAfterlight.EditorTools
{
    public static class PlantEnemyBuilder
    {
        private const string PlantFolder = "Assets/Art/EnemyAnimations/Forest/Plant";
        private const string AnimationsFolder = PlantFolder + "/Animations";
        private const string ControllerPath = PlantFolder + "/Plant.controller";
        private const string SourcePrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee.prefab";
        private const string TargetPrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_Plant.prefab";
        private const float PixelsPerUnit = 350f;
        private const float TargetHeight = 0.85f;
        // PIdle_0 anatomical bounds in source pixels, excluding the ornamental top branch,
        // spear and transparent padding: top edge y=150, bottom edge y=531.
        private const float AnatomicalHeightPixels = 381f;
        private const float BottomTransparentPixels = 49f;
        private const float VisualScale = TargetHeight * PixelsPerUnit / AnatomicalHeightPixels;
        private const float VisualGroundOffset = -(BottomTransparentPixels / PixelsPerUnit) * VisualScale;
        private static readonly Vector2 BodyColliderSize = new Vector2(0.48f, 0.68f);
        private static readonly Vector2 BodyColliderOffset = new Vector2(0f, 0.34f);

        private static readonly SheetDefinition[] Sheets =
        {
            new SheetDefinition("PIdle", 4),
            new SheetDefinition("PIdle2", 6),
            new SheetDefinition("PWalk", 6),
            new SheetDefinition("PRun", 6),
            new SheetDefinition("PAttack", 8)
        };

        [MenuItem("Echo Afterlight/Enemies/Build Plant Enemy")]
        public static void Build()
        {
            PrepareSourceImports();
            ValidateSourceImports();
            EnsureFolder(AnimationsFolder);

            AnimationClip idle1 = BuildUniformClip("Plant_Idle1", LoadSprites("PIdle"), 3f, true);
            AnimationClip idle2 = BuildIdle2Clip(LoadSprites("PIdle2"));
            AnimationClip walk = BuildUniformClip("Plant_Walk", LoadSprites("PWalk"), 8f, true);
            AnimationClip run = BuildUniformClip("Plant_Run", LoadSprites("PRun"), 12f, true);
            AnimationClip attack = BuildAttackClip(LoadSprites("PAttack"));
            AnimatorController controller = BuildController(idle1, idle2, walk, run, attack);
            BuildPrefab(controller, idle1);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Validate();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath);
        }

        [MenuItem("Echo Afterlight/Enemies/Validate Plant Enemy")]
        public static void Validate()
        {
            ValidateSourceImports();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath);
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (prefab == null || controller == null) throw new InvalidOperationException("Plant prefab or controller is missing.");

            BasicEnemyMeleeAI ai = prefab.GetComponent<BasicEnemyMeleeAI>();
            BoxCollider2D body = prefab.GetComponent<BoxCollider2D>();
            Animator animator = prefab.GetComponentInChildren<Animator>(true);
            MeleeWeaponHitbox hitbox = prefab.GetComponentInChildren<MeleeWeaponHitbox>(true);
            BoxCollider2D attackCollider = hitbox != null ? hitbox.GetComponent<BoxCollider2D>() : null;
            if (ai == null || body == null || animator == null || hitbox == null || attackCollider == null)
                throw new InvalidOperationException("Plant is missing inherited melee, physics, Animator, health or hitbox configuration.");
            if (animator.runtimeAnimatorController != controller)
                throw new InvalidOperationException("Plant does not reference its independent Animator Controller.");
            if (Mathf.Abs(hitbox.transform.localPosition.x) > 0.0001f || attackCollider.size.x < 2f)
                throw new InvalidOperationException("Plant's circular attack hitbox is not centered across both sides.");
            Transform visual = animator.transform;
            if (!ApproximatelyUniform(visual.localScale)
                || Mathf.Abs(visual.localScale.y - VisualScale) > 0.0001f
                || Mathf.Abs(visual.localPosition.y - VisualGroundOffset) > 0.0001f)
                throw new InvalidOperationException("Plant visual scale or ground alignment no longer matches the 0.85-unit anatomical normalization.");
            if (Vector2.Distance(body.size, BodyColliderSize) > 0.0001f || Vector2.Distance(body.offset, BodyColliderOffset) > 0.0001f)
                throw new InvalidOperationException("Plant body collider no longer matches its normalized anatomy.");

            ValidateClip("Plant_Idle1", 3f, true, 4f / 3f);
            ValidateIdle2();
            ValidateClip("Plant_Walk", 8f, true, 6f / 8f);
            ValidateClip("Plant_Run", 12f, true, 6f / 12f);
            ValidateClip("Plant_Attack", 12f, false, 8f / 12f);
            Debug.Log($"Plant validation passed: anatomical height={AnatomicalHeightPixels * VisualScale / PixelsPerUnit:F3}, visualScale={VisualScale:F6}, grounded offset={VisualGroundOffset:F6}; controller, exact 7.80 s Idle2 and centered one-hit melee hitbox are configured.");
        }

        private static void ValidateSourceImports()
        {
            foreach (SheetDefinition sheet in Sheets)
            {
                string path = SpritePath(sheet.Name);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Sprite[] sprites = LoadSprites(sheet.Name);
                if (importer == null || importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Multiple)
                    throw new InvalidOperationException($"{sheet.Name} must be imported as multiple sprites.");
                if (!importer.alphaIsTransparency || sprites.Length != sheet.FrameCount)
                    throw new InvalidOperationException($"{sheet.Name}: expected alpha transparency and {sheet.FrameCount} frames, found {sprites.Length}.");
                if (sprites.Any(sprite => Mathf.Abs(sprite.pivot.x - sprite.rect.width * 0.5f) > 0.1f || Mathf.Abs(sprite.pivot.y) > 0.1f))
                    throw new InvalidOperationException($"{sheet.Name}: all sprite pivots must be bottom-center.");
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
                    throw new InvalidOperationException($"{sheet.Name}: expected {PixelsPerUnit} pixels per unit.");
            }
        }

        private static void PrepareSourceImports()
        {
            foreach (SheetDefinition sheet in Sheets)
            {
                TextureImporter importer = AssetImporter.GetAtPath(SpritePath(sheet.Name)) as TextureImporter;
                if (importer == null) throw new InvalidOperationException($"Missing TextureImporter for {sheet.Name}.");
                if (importer.maxTextureSize >= 8192) continue;
                importer.maxTextureSize = 8192;
                importer.SaveAndReimport();
            }
        }

        private static AnimationClip BuildUniformClip(string name, Sprite[] sprites, float fps, bool loop)
        {
            AnimationClip clip = GetOrCreateClip(name);
            clip.frameRate = fps;
            SetSpriteCurve(clip, sprites.Select((sprite, index) => Key(index / fps, sprite)).ToArray());
            SetLoop(clip, loop);
            AnimationUtility.SetAnimationEvents(clip, new[] { Event(sprites.Length / fps, "AnimationEvent_ClipEnd") });
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimationClip BuildIdle2Clip(Sprite[] sprites)
        {
            AnimationClip clip = GetOrCreateClip("Plant_Idle2");
            clip.frameRate = 60f;
            int[] sequence = { 0, 1, 2, 3, 4, 3, 4, 5 };
            float[] times = { 0f, 0.2f, 0.4f, 0.6f, 2.6f, 4.1f, 6.1f, 7.6f };
            SetSpriteCurve(clip, sequence.Select((frame, index) => Key(times[index], sprites[frame])).ToArray());
            SetLoop(clip, false);
            AnimationUtility.SetAnimationEvents(clip, new[] { Event(7.8f, "AnimationEvent_CompleteSpecialIdle") });
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimationClip BuildAttackClip(Sprite[] sprites)
        {
            const float fps = 12f;
            AnimationClip clip = GetOrCreateClip("Plant_Attack");
            clip.frameRate = fps;
            SetSpriteCurve(clip, sprites.Select((sprite, index) => Key(index / fps, sprite)).ToArray());
            SetLoop(clip, false);
            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                Event(3f / fps, "AnimationEvent_OpenSwordHitbox"),
                Event(7f / fps, "AnimationEvent_CloseSwordHitbox"),
                Event(8f / fps, "AnimationEvent_CompleteSwordAttack")
            });
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController BuildController(params AnimationClip[] clips)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states.ToArray()) machine.RemoveState(child.state);

            string[] names = { "Idle1", "Idle2", "Walk", "Run", "Attack" };
            for (int index = 0; index < names.Length; index++)
            {
                AnimatorState state = machine.AddState(names[index], new Vector3(220f + (index % 3) * 240f, 40f + (index / 3) * 120f));
                state.motion = clips[index];
                if (index == 0) machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildPrefab(AnimatorController controller, AnimationClip idle1)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath) == null)
                throw new FileNotFoundException($"Deku melee template not found: {SourcePrefabPath}");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath) == null && !AssetDatabase.CopyAsset(SourcePrefabPath, TargetPrefabPath))
                throw new IOException("Unable to create BasicEnemy_Plant from BasicEnemy_Melee.");

            GameObject root = PrefabUtility.LoadPrefabContents(TargetPrefabPath);
            try
            {
                root.name = "BasicEnemy_Plant";
                root.transform.localScale = Vector3.one;
                Transform visual = root.transform.Find("Visual");
                if (visual == null) throw new MissingReferenceException("Plant requires the inherited Visual child.");
                visual.localPosition = new Vector3(0f, VisualGroundOffset, 0f);
                visual.localScale = Vector3.one * VisualScale;

                Animator animator = visual.GetComponent<Animator>();
                SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
                if (animator == null || renderer == null) throw new MissingComponentException("Plant Visual requires Animator and SpriteRenderer.");
                animator.runtimeAnimatorController = controller;
                renderer.sprite = LoadSprites("PIdle")[0];
                renderer.flipX = false;

                BoxCollider2D body = root.GetComponent<BoxCollider2D>();
                if (body == null) throw new MissingComponentException("Plant requires the inherited BoxCollider2D.");
                body.size = BodyColliderSize;
                body.offset = BodyColliderOffset;

                Transform attack = root.GetComponentInChildren<MeleeWeaponHitbox>(true)?.transform;
                if (attack == null) throw new MissingReferenceException("Plant requires the inherited melee hitbox.");
                attack.name = "Circular Attack Hitbox";
                attack.localPosition = new Vector3(0f, 0.36f, 0f);
                attack.localRotation = Quaternion.identity;
                attack.localScale = Vector3.one;
                BoxCollider2D attackCollider = attack.GetComponent<BoxCollider2D>();
                attackCollider.size = new Vector2(2.2f, 0.85f);
                attackCollider.offset = Vector2.zero;
                attackCollider.isTrigger = true;
                attackCollider.enabled = false;

                BasicEnemyMeleeAI ai = root.GetComponent<BasicEnemyMeleeAI>();
                if (ai == null) throw new MissingComponentException("Plant must reuse BasicEnemyMeleeAI.");
                SerializedObject serializedAI = new SerializedObject(ai);
                SetFloat(serializedAI, "idleDurationMin", 5f);
                SetFloat(serializedAI, "idleDurationMax", 7f);
                SetFloat(serializedAI, "attackRange", 1.1f);
                SetFloat(serializedAI, "attackWindup", 3f / 12f);
                SetFloat(serializedAI, "attackActiveDuration", 4f / 12f);
                SetFloat(serializedAI, "attackDuration", 8f / 12f);
                serializedAI.FindProperty("enableSpecialIdle").boolValue = true;
                SetFloat(serializedAI, "specialIdleDelay", 4f);
                SetFloat(serializedAI, "specialIdleDuration", 7.8f);
                SetString(serializedAI, "specialIdleState", "Idle2");
                SetString(serializedAI, "idleState", "Idle1");
                SetString(serializedAI, "walkState", "Walk");
                SetString(serializedAI, "runState", "Run");
                SetString(serializedAI, "attackState", "Attack");
                SetString(serializedAI, "recoveryState", "Idle1");
                SetString(serializedAI, "hurtState", string.Empty);
                SetString(serializedAI, "deathState", string.Empty);
                serializedAI.FindProperty("spriteFacesRightByDefault").boolValue = true;
                serializedAI.ApplyModifiedPropertiesWithoutUndo();

                Transform indicator = root.transform.Find("Basic Enemy Alert Indicator");
                if (indicator != null) indicator.localPosition = new Vector3(0f, 0.95f, 0f);
                PrefabUtility.SaveAsPrefabAsset(root, TargetPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ValidateIdle2()
        {
            AnimationClip clip = LoadClip("Plant_Idle2");
            EditorCurveBinding binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single();
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            int[] expected = { 0, 1, 2, 3, 4, 3, 4, 5 };
            float[] times = { 0f, 0.2f, 0.4f, 0.6f, 2.6f, 4.1f, 6.1f, 7.6f };
            if (keys.Length != expected.Length || !Mathf.Approximately(clip.frameRate, 60f) || IsLooping(clip))
                throw new InvalidOperationException("Plant_Idle2 must contain eight non-looping keys sampled at 60 FPS.");
            for (int index = 0; index < keys.Length; index++)
            {
                if (!Mathf.Approximately(keys[index].time, times[index]) || keys[index].value.name != $"PIdle2_{expected[index]}")
                    throw new InvalidOperationException($"Plant_Idle2 key {index + 1} does not match the required sequence/time.");
            }
            AnimationEvent end = AnimationUtility.GetAnimationEvents(clip).Single(item => item.functionName == "AnimationEvent_CompleteSpecialIdle");
            if (!Mathf.Approximately(end.time, 7.8f) || Mathf.Abs(clip.length - 7.8f) > 0.001f)
                throw new InvalidOperationException($"Plant_Idle2 duration must be exactly 7.80 s; found {clip.length:F3} s.");
        }

        private static void ValidateClip(string name, float fps, bool loop, float duration)
        {
            AnimationClip clip = LoadClip(name);
            if (!Mathf.Approximately(clip.frameRate, fps) || IsLooping(clip) != loop || Mathf.Abs(clip.length - duration) > 0.001f)
                throw new InvalidOperationException($"{name}: expected {fps} FPS, loop={loop}, duration={duration:F3}; found {clip.frameRate}, {IsLooping(clip)}, {clip.length:F3}.");
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, AnimationUtility.GetObjectReferenceCurveBindings(clip).Single());
            if (keys.Any(key => key.value == null || !key.value.name.StartsWith("P", StringComparison.Ordinal)))
                throw new InvalidOperationException($"{name} contains a missing or non-Plant sprite reference.");
        }

        private static AnimationClip GetOrCreateClip(string name)
        {
            string path = $"{AnimationsFolder}/{name}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, path);
            }
            return clip;
        }

        private static AnimationClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimationsFolder}/{name}.anim");
        private static ObjectReferenceKeyframe Key(float time, Sprite sprite) => new ObjectReferenceKeyframe { time = time, value = sprite };
        private static AnimationEvent Event(float time, string functionName) => new AnimationEvent { time = time, functionName = functionName };
        private static void SetSpriteCurve(AnimationClip clip, ObjectReferenceKeyframe[] keys) => AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { path = string.Empty, type = typeof(SpriteRenderer), propertyName = "m_Sprite" }, keys);
        private static void SetLoop(AnimationClip clip, bool loop) { AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop; settings.keepOriginalPositionY = true; AnimationUtility.SetAnimationClipSettings(clip, settings); }
        private static bool IsLooping(AnimationClip clip) => AnimationUtility.GetAnimationClipSettings(clip).loopTime;
        private static Sprite[] LoadSprites(string name) => AssetDatabase.LoadAllAssetsAtPath(SpritePath(name)).OfType<Sprite>().OrderBy(sprite => ParseFrame(sprite.name)).ToArray();
        private static int ParseFrame(string name) { int separator = name.LastIndexOf('_'); return separator >= 0 && int.TryParse(name.Substring(separator + 1), out int value) ? value : int.MaxValue; }
        private static bool ApproximatelyUniform(Vector3 scale) => Mathf.Approximately(scale.x, scale.y) && Mathf.Approximately(scale.y, scale.z);
        private static string SpritePath(string name) => $"{PlantFolder}/{name}.png";
        private static void SetFloat(SerializedObject target, string name, float value) => target.FindProperty(name).floatValue = value;
        private static void SetString(SerializedObject target, string name, string value) => target.FindProperty(name).stringValue = value;

        private static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Split('/').Skip(1))
            {
                string next = current + "/" + part;
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part);
                current = next;
            }
        }

        private readonly struct SheetDefinition
        {
            public SheetDefinition(string name, int frameCount) { Name = name; FrameCount = frameCount; }
            public string Name { get; }
            public int FrameCount { get; }
        }
    }
}
