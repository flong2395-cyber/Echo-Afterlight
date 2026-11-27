using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EchoAfterlight.EditorTools
{
    public static class ChampesEnemyBuilder
    {
        private const string ChampesRoot = "Assets/Art/EnemyAnimations/Forest/Champes";
        private const string SpritesFolder = ChampesRoot + "/Sprites";
        private const string AnimationsFolder = ChampesRoot + "/Animations";
        private const string AnimatorFolder = ChampesRoot + "/Animator";
        private const string ControllerPath = AnimatorFolder + "/Champes.controller";
        private const string SourcePrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee.prefab";
        private const string TargetPrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee_Champes.prefab";

        private static readonly SpriteSheetDefinition[] SpriteSheets =
        {
            new SpriteSheetDefinition("ChampIdle1", 4),
            new SpriteSheetDefinition("ChampIdle2", 6),
            new SpriteSheetDefinition("ChampWalk", 6),
            new SpriteSheetDefinition("ChampRun", 6),
            new SpriteSheetDefinition("ChampAttack", 6)
        };

        [MenuItem("Echo Afterlight/Enemies/Build Champes")]
        public static void Build()
        {
            EnsureFolders();
            MoveSpriteSheets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            AnimationClip idle1 = BuildClip("ChampIdle1", "Champes_Idle1", 3f, true);
            AnimationClip idle2 = BuildClip("ChampIdle2", "Champes_Idle2", 4f, true);
            AnimationClip walk = BuildClip("ChampWalk", "Champes_Walk", 6f, true);
            AnimationClip run = BuildClip("ChampRun", "Champes_Run", 10f, true);
            AnimationClip attack = BuildClip("ChampAttack", "Champes_Attack", 12f, false, true);
            AnimatorController controller = BuildController(idle1, idle2, walk, run, attack);
            BuildPrefab(controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Validate();
        }

        [MenuItem("Echo Afterlight/Enemies/Validate Champes")]
        public static void Validate()
        {
            var errors = new List<string>();
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
            GameObject target = AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath);
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

            if (source == null) errors.Add("Deku source prefab is missing.");
            if (target == null) errors.Add("Champes prefab is missing.");
            if (controller == null) errors.Add("Champes controller is missing.");

            foreach (SpriteSheetDefinition sheet in SpriteSheets)
            {
                string path = SpritePath(sheet.Name);
                Sprite[] sprites = LoadSprites(path);
                if (sprites.Length != sheet.FrameCount)
                {
                    errors.Add($"{sheet.Name} has {sprites.Length} frames; expected {sheet.FrameCount}.");
                }

                if (sprites.Any(sprite => !Mathf.Approximately(sprite.pixelsPerUnit, 350f)))
                {
                    errors.Add($"{sheet.Name} does not consistently use 350 PPU.");
                }
            }

            if (target != null)
            {
                BasicEnemyMeleeAI ai = target.GetComponent<BasicEnemyMeleeAI>();
                Animator animator = target.GetComponentInChildren<Animator>(true);
                SpriteRenderer renderer = target.GetComponentInChildren<SpriteRenderer>(true);
                BoxCollider2D bodyCollider = target.GetComponent<BoxCollider2D>();
                MeleeWeaponHitbox hitbox = target.GetComponentInChildren<MeleeWeaponHitbox>(true);

                if (ai == null) errors.Add("Champes does not reuse BasicEnemyMeleeAI.");
                if (animator == null || animator.runtimeAnimatorController != controller) errors.Add("Champes Animator is not independent.");
                if (renderer == null || renderer.sprite == null || !AssetDatabase.GetAssetPath(renderer.sprite).StartsWith(SpritesFolder, StringComparison.Ordinal)) errors.Add("Champes has a non-Champes visual reference.");
                if (bodyCollider == null || bodyCollider.size != new Vector2(0.62f, 0.92f)) errors.Add("Champes body collider differs from the reviewed dimensions.");
                if (hitbox == null || hitbox.name != "Spear Hitbox") errors.Add("Champes spear hitbox is missing.");
                if (!ApproximatelyUniform(target.transform.Find("Visual")?.localScale ?? Vector3.zero)) errors.Add("Champes visual scale is not uniform.");
            }

            if (controller != null)
            {
                AnimatorStateMachine machine = controller.layers[0].stateMachine;
                string[] expectedStates = { "Idle1", "Idle2", "Walk", "Run", "Attack" };
                foreach (string stateName in expectedStates)
                {
                    if (FindState(machine, stateName) == null) errors.Add($"Animator state {stateName} is missing.");
                }

                if (machine.defaultState == null || machine.defaultState.name != "Idle1") errors.Add("Idle1 is not the default state.");
            }

            string[] champesAssets = AssetDatabase.FindAssets(string.Empty, new[] { ChampesRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => !AssetDatabase.IsValidFolder(path))
                .ToArray();
            foreach (string path in champesAssets.Where(path => path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".controller", StringComparison.OrdinalIgnoreCase)))
            {
                string yaml = File.ReadAllText(path);
                if (yaml.IndexOf("Deku", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errors.Add($"Accidental Deku text reference in {path}.");
                }
            }

            if (errors.Count == 0)
            {
                Debug.Log("CHAMPES_VALIDATION_PASSED: independent prefab/controller, five native clips, idle cycle, body collider, spear hitbox and Deku-reference audit passed.");
            }
            else
            {
                throw new InvalidOperationException("CHAMPES_VALIDATION_FAILED:\n- " + string.Join("\n- ", errors));
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder(ChampesRoot, "Sprites");
            EnsureFolder(ChampesRoot, "Animations");
            EnsureFolder(ChampesRoot, "Animator");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void MoveSpriteSheets()
        {
            foreach (SpriteSheetDefinition sheet in SpriteSheets)
            {
                string source = ChampesRoot + "/" + sheet.Name + ".png";
                string target = SpritePath(sheet.Name);
                if (AssetDatabase.LoadMainAssetAtPath(target) != null) continue;
                if (AssetDatabase.LoadMainAssetAtPath(source) == null)
                {
                    throw new FileNotFoundException($"Champes sprite sheet not found: {source}");
                }

                string error = AssetDatabase.MoveAsset(source, target);
                if (!string.IsNullOrEmpty(error))
                {
                    throw new IOException($"Unable to move {source} to {target}: {error}");
                }
            }
        }

        private static AnimationClip BuildClip(string spriteSheet, string clipName, float fps, bool loop, bool addAttackEvents = false)
        {
            Sprite[] sprites = LoadSprites(SpritePath(spriteSheet));
            SpriteSheetDefinition definition = SpriteSheets.First(item => item.Name == spriteSheet);
            if (sprites.Length != definition.FrameCount)
            {
                throw new InvalidOperationException($"{spriteSheet} has {sprites.Length} sprites; expected {definition.FrameCount}.");
            }

            string clipPath = AnimationsFolder + "/" + clipName + ".anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = clipName };
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.frameRate = fps;
            var binding = new EditorCurveBinding
            {
                path = string.Empty,
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };
            ObjectReferenceKeyframe[] frames = sprites
                .Select((sprite, index) => new ObjectReferenceKeyframe { time = index / fps, value = sprite })
                .ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.keepOriginalPositionY = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (addAttackEvents)
            {
                AnimationUtility.SetAnimationEvents(clip, new[]
                {
                    CreateEvent(4f / fps, "AnimationEvent_OpenSwordHitbox"),
                    CreateEvent(5f / fps, "AnimationEvent_CloseSwordHitbox"),
                    CreateEvent((sprites.Length / fps) - 0.001f, "AnimationEvent_CompleteSwordAttack")
                });
            }
            else
            {
                AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
            }

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimationEvent CreateEvent(float time, string functionName)
        {
            return new AnimationEvent { time = time, functionName = functionName };
        }

        private static AnimatorController BuildController(AnimationClip idle1, AnimationClip idle2, AnimationClip walk, AnimationClip run, AnimationClip attack)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states.ToArray())
            {
                machine.RemoveState(child.state);
            }

            AnimatorState idle1State = machine.AddState("Idle1", new Vector3(220f, 40f));
            AnimatorState idle2State = machine.AddState("Idle2", new Vector3(470f, 40f));
            AnimatorState walkState = machine.AddState("Walk", new Vector3(220f, 140f));
            AnimatorState runState = machine.AddState("Run", new Vector3(470f, 140f));
            AnimatorState attackState = machine.AddState("Attack", new Vector3(720f, 140f));
            idle1State.motion = idle1;
            idle2State.motion = idle2;
            walkState.motion = walk;
            runState.motion = run;
            attackState.motion = attack;
            machine.defaultState = idle1State;

            AnimatorStateTransition toIdle2 = idle1State.AddTransition(idle2State);
            toIdle2.hasExitTime = true;
            toIdle2.exitTime = 2f;
            toIdle2.hasFixedDuration = true;
            toIdle2.duration = 0.08f;
            toIdle2.canTransitionToSelf = false;

            AnimatorStateTransition toIdle1 = idle2State.AddTransition(idle1State);
            toIdle1.hasExitTime = true;
            toIdle1.exitTime = 1f;
            toIdle1.hasFixedDuration = true;
            toIdle1.duration = 0.08f;
            toIdle1.canTransitionToSelf = false;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildPrefab(AnimatorController controller)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath) == null)
            {
                throw new FileNotFoundException($"Source prefab not found: {SourcePrefabPath}");
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath) == null && !AssetDatabase.CopyAsset(SourcePrefabPath, TargetPrefabPath))
            {
                throw new IOException("Unable to duplicate BasicEnemy_Melee for Champes.");
            }

            GameObject root = PrefabUtility.LoadPrefabContents(TargetPrefabPath);
            try
            {
                root.name = "BasicEnemy_Melee_Champes";
                root.transform.localScale = Vector3.one;

                Transform visual = root.transform.Find("Visual");
                if (visual == null) throw new MissingReferenceException("Champes requires the inherited Visual child.");
                visual.localPosition = new Vector3(0f, -0.5f, 0f);
                visual.localScale = Vector3.one * 0.75f;

                Animator animator = visual.GetComponent<Animator>();
                SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
                if (animator == null || renderer == null) throw new MissingComponentException("Champes Visual requires Animator and SpriteRenderer.");
                animator.runtimeAnimatorController = controller;
                renderer.sprite = LoadSprites(SpritePath("ChampIdle1"))[0];
                renderer.flipX = false;

                BoxCollider2D bodyCollider = root.GetComponent<BoxCollider2D>();
                if (bodyCollider == null) throw new MissingComponentException("Champes requires the inherited BoxCollider2D.");
                bodyCollider.size = new Vector2(0.62f, 0.92f);
                bodyCollider.offset = new Vector2(0f, -0.04f);

                Transform hitboxTransform = root.transform.Find("Sword Hitbox") ?? root.GetComponentInChildren<MeleeWeaponHitbox>(true)?.transform;
                if (hitboxTransform == null) throw new MissingReferenceException("Champes requires the inherited melee hitbox.");
                hitboxTransform.name = "Spear Hitbox";
                hitboxTransform.localPosition = new Vector3(0.72f, 0.05f, 0f);
                hitboxTransform.localRotation = Quaternion.identity;
                hitboxTransform.localScale = Vector3.one;
                BoxCollider2D spearCollider = hitboxTransform.GetComponent<BoxCollider2D>();
                if (spearCollider == null) throw new MissingComponentException("Champes spear requires a BoxCollider2D.");
                spearCollider.size = new Vector2(0.95f, 0.55f);
                spearCollider.offset = Vector2.zero;
                spearCollider.isTrigger = true;
                spearCollider.enabled = false;

                BasicEnemyMeleeAI ai = root.GetComponent<BasicEnemyMeleeAI>();
                if (ai == null) throw new MissingComponentException("Champes must reuse BasicEnemyMeleeAI.");
                var serializedAI = new SerializedObject(ai);
                serializedAI.FindProperty("idleDurationMin").floatValue = 5f;
                serializedAI.FindProperty("idleDurationMax").floatValue = 7f;
                serializedAI.FindProperty("attackRange").floatValue = 1.15f;
                serializedAI.FindProperty("attackWindup").floatValue = 4f / 12f;
                serializedAI.FindProperty("attackActiveDuration").floatValue = 1f / 12f;
                serializedAI.FindProperty("attackDuration").floatValue = 6f / 12f;
                serializedAI.FindProperty("idleState").stringValue = "Idle1";
                serializedAI.FindProperty("walkState").stringValue = "Walk";
                serializedAI.FindProperty("runState").stringValue = "Run";
                serializedAI.FindProperty("attackState").stringValue = "Attack";
                serializedAI.FindProperty("recoveryState").stringValue = "Idle1";
                serializedAI.FindProperty("hurtState").stringValue = string.Empty;
                serializedAI.FindProperty("deathState").stringValue = string.Empty;
                serializedAI.FindProperty("spriteFacesRightByDefault").boolValue = true;
                serializedAI.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, TargetPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Sprite[] LoadSprites(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(sprite => ParseFrameIndex(sprite.name))
                .ToArray();
        }

        private static int ParseFrameIndex(string name)
        {
            int separator = name.LastIndexOf('_');
            return separator >= 0 && int.TryParse(name.Substring(separator + 1), out int index) ? index : int.MaxValue;
        }

        private static AnimatorState FindState(AnimatorStateMachine machine, string name)
        {
            return machine.states.Select(child => child.state).FirstOrDefault(state => state != null && state.name == name);
        }

        private static bool ApproximatelyUniform(Vector3 scale)
        {
            return Mathf.Approximately(scale.x, scale.y) && Mathf.Approximately(scale.y, scale.z);
        }

        private static string SpritePath(string name)
        {
            return SpritesFolder + "/" + name + ".png";
        }

        private readonly struct SpriteSheetDefinition
        {
            public SpriteSheetDefinition(string name, int frameCount)
            {
                Name = name;
                FrameCount = frameCount;
            }

            public string Name { get; }
            public int FrameCount { get; }
        }
    }
}
