using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EchoAfterlight.EditorTools
{
    public static class BasicEnemyMeleePrefabBuilder
    {
        private const string SourcePrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy.prefab";
        private const string TargetPrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_Melee.prefab";
        private const string ControllerPath = "Assets/Art/EnemyAnimations/BasicEnemy_Melee.controller";

        [MenuItem("Echo Afterlight/Enemies/Build BasicEnemy Melee")]
        public static void Build()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
            if (source == null)
            {
                Debug.LogError($"BasicEnemy_Melee: source prefab not found at {SourcePrefabPath}.");
                return;
            }

            AnimatorController controller = BuildAnimatorController();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath) == null
                && !AssetDatabase.CopyAsset(SourcePrefabPath, TargetPrefabPath))
            {
                Debug.LogError("BasicEnemy_Melee: unable to copy the source prefab.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(TargetPrefabPath);
            try
            {
                ConfigurePrefab(root, controller);
                PrefabUtility.SaveAsPrefabAsset(root, TargetPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Validate();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath);
        }

        [MenuItem("Echo Afterlight/Enemies/Validate BasicEnemy Melee")]
        public static void Validate()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
            GameObject target = AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath);
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            bool valid = source != null
                && source.GetComponent<BasicEnemyAI>() != null
                && source.GetComponent<EnemyContactDamage>() != null
                && target != null
                && target.GetComponent<BasicEnemyAI>() == null
                && target.GetComponent<EnemyContactDamage>() == null
                && target.GetComponent<BasicEnemyMeleeAI>() != null
                && target.GetComponent<DamageableDummy>() != null
                && target.GetComponent<Rigidbody2D>() != null
                && target.GetComponent<Collider2D>() != null
                && target.GetComponentInChildren<MeleeWeaponHitbox>(true) != null
                && target.GetComponentInChildren<BasicEnemyMeleeAnimationRelay>(true) != null
                && controller != null
                && target.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController == controller;

            if (valid)
            {
                Debug.Log("BasicEnemy_Melee validation passed: independent AI/controller, sword hitbox, physics, health and reward carrier are configured; BasicEnemy retains its original AI and contact damage.");
            }
            else
            {
                Debug.LogError("BasicEnemy_Melee validation failed. Rebuild the prefab and inspect missing components.");
            }
        }

        [MenuItem("Echo Afterlight/Enemies/Spawn BasicEnemy Melee Preview", true)]
        private static bool CanSpawnPreview()
        {
            return Application.isPlaying && AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath) != null;
        }

        [MenuItem("Echo Afterlight/Enemies/Spawn BasicEnemy Melee Preview")]
        private static void SpawnPreview()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TargetPrefabPath);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (prefab == null || player == null)
            {
                Debug.LogWarning("BasicEnemy_Melee preview requires the prefab and an active Player-tagged object.");
                return;
            }

            GameObject instance = Object.Instantiate(prefab, player.transform.position + Vector3.right * 3f, Quaternion.identity);
            instance.name = "BasicEnemy_Melee (Play Mode Preview)";
            Selection.activeGameObject = instance;
        }

        private static AnimatorController BuildAnimatorController()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            string[] stateNames = { "Idle", "Walk", "Run", "Attack", "Recovery", "Hurt", "Death" };
            AnimatorState idle = null;
            foreach (string stateName in stateNames)
            {
                AnimatorState state = FindState(stateMachine, stateName) ?? stateMachine.AddState(stateName);
                if (stateName == "Idle") idle = state;
            }

            stateMachine.defaultState = idle;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorState FindState(AnimatorStateMachine stateMachine, string name)
        {
            foreach (ChildAnimatorState child in stateMachine.states)
            {
                if (child.state != null && child.state.name == name)
                {
                    return child.state;
                }
            }

            return null;
        }

        private static void ConfigurePrefab(GameObject root, AnimatorController controller)
        {
            root.name = "BasicEnemy_Melee";
            DestroyComponent<BasicEnemyAI>(root);
            DestroyComponent<EnemyContactDamage>(root);
            DestroyChild(root.transform, "Enemy Attack Visual");

            Transform visual = root.transform.Find("Visual");
            Animator animator = visual != null ? visual.GetComponent<Animator>() : null;
            SpriteRenderer renderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
            if (animator == null || renderer == null)
            {
                throw new MissingComponentException("BasicEnemy_Melee requires the inherited Visual Animator and SpriteRenderer.");
            }

            animator.runtimeAnimatorController = controller;
            visual.localPosition = new Vector3(0f, -0.5f, 0f);

            Transform hitboxTransform = root.transform.Find("Sword Hitbox");
            if (hitboxTransform == null)
            {
                GameObject hitboxObject = new GameObject("Sword Hitbox");
                hitboxTransform = hitboxObject.transform;
                hitboxTransform.SetParent(root.transform, false);
            }

            hitboxTransform.localPosition = new Vector3(0.85f, 0f, 0f);
            hitboxTransform.localRotation = Quaternion.identity;
            hitboxTransform.localScale = Vector3.one;
            hitboxTransform.gameObject.layer = root.layer;

            BoxCollider2D swordCollider = hitboxTransform.GetComponent<BoxCollider2D>();
            if (swordCollider == null) swordCollider = hitboxTransform.gameObject.AddComponent<BoxCollider2D>();
            swordCollider.isTrigger = true;
            swordCollider.size = new Vector2(1.1f, 0.8f);
            swordCollider.offset = Vector2.zero;
            swordCollider.enabled = false;

            MeleeWeaponHitbox hitbox = hitboxTransform.GetComponent<MeleeWeaponHitbox>();
            if (hitbox == null) hitbox = hitboxTransform.gameObject.AddComponent<MeleeWeaponHitbox>();
            SerializedObject hitboxSerialized = new SerializedObject(hitbox);
            hitboxSerialized.FindProperty("hitboxCollider").objectReferenceValue = swordCollider;
            hitboxSerialized.ApplyModifiedPropertiesWithoutUndo();

            BasicEnemyMeleeAI meleeAI = root.GetComponent<BasicEnemyMeleeAI>();
            if (meleeAI == null) meleeAI = root.AddComponent<BasicEnemyMeleeAI>();
            SerializedObject ai = new SerializedObject(meleeAI);
            SetFloat(ai, "patrolSpeed", 1.5f);
            SetFloat(ai, "patrolDistance", 2.5f);
            SetFloat(ai, "idleDurationMin", 2f);
            SetFloat(ai, "idleDurationMax", 4f);
            SetFloat(ai, "patrolDurationMin", 3f);
            SetFloat(ai, "patrolDurationMax", 6f);
            SetFloat(ai, "detectionRange", 5f);
            SetFloat(ai, "loseTargetRange", 7f);
            SetFloat(ai, "chaseSpeed", 3.5f);
            SetFloat(ai, "returnSpeed", 1.5f);
            SetFloat(ai, "attackRange", 1.1f);
            SetFloat(ai, "attackCooldown", 1.5f);
            SetInt(ai, "attackDamage", 1);
            SetFloat(ai, "attackWindup", 0.25f);
            SetFloat(ai, "attackActiveDuration", 1f / 12f);
            SetFloat(ai, "attackDuration", 5f / 12f);
            ai.FindProperty("weaponHitbox").objectReferenceValue = hitbox;
            ai.FindProperty("weaponHitboxTransform").objectReferenceValue = hitboxTransform;
            ai.FindProperty("animator").objectReferenceValue = animator;
            ai.FindProperty("visualRenderer").objectReferenceValue = renderer;
            ai.FindProperty("visualRoot").objectReferenceValue = visual.gameObject;
            ai.FindProperty("spriteFacesRightByDefault").boolValue = true;
            ai.ApplyModifiedPropertiesWithoutUndo();

            BasicEnemyMeleeAnimationRelay relay = visual.GetComponent<BasicEnemyMeleeAnimationRelay>();
            if (relay == null) relay = visual.gameObject.AddComponent<BasicEnemyMeleeAnimationRelay>();
            SerializedObject relaySerialized = new SerializedObject(relay);
            relaySerialized.FindProperty("owner").objectReferenceValue = meleeAI;
            relaySerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(SerializedObject target, string propertyName, float value)
        {
            target.FindProperty(propertyName).floatValue = value;
        }

        private static void SetInt(SerializedObject target, string propertyName, int value)
        {
            target.FindProperty(propertyName).intValue = value;
        }

        private static void DestroyComponent<T>(GameObject root) where T : Component
        {
            T component = root.GetComponent<T>();
            if (component != null) Object.DestroyImmediate(component);
        }

        private static void DestroyChild(Transform root, string childName)
        {
            Transform child = root.Find(childName);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
    }
}
