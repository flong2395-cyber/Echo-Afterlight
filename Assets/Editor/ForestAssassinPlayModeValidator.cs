using System;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    public sealed class ForestAssassinValidationFacing : MonoBehaviour
    {
        public float FacingDirection { get; set; } = 1f;
    }

    [InitializeOnLoad]
    public static class ForestAssassinPlayModeValidator
    {
        private const string PrefabPath = "Assets/Prefabs/Enemies/Melee/BasicEnemy_ForestAssassin.prefab";
        private const string ReferencePrefabPath = "Assets/Prefabs/Enemies/Ranged/RangedEnemy_Triple.prefab";
        private const string HeightResultKey = "EchoAfterlight.ForestAssassinValidation.Height";
        private const string RunningKey = "EchoAfterlight.ForestAssassinValidation.Running";
        private const string ResultKey = "EchoAfterlight.ForestAssassinValidation.Result";
        private const string OriginalSceneKey = "EchoAfterlight.ForestAssassinValidation.OriginalScene";

        private static double startedAt;
        private static Vector2 chaseStart;
        private static Vector2 blinkStart;
        private static int damageEvents;
        private static int damageAtAttackStart;
        private static bool sawIdle;
        private static bool sawPatrol;
        private static bool sawWalk;
        private static bool targetReleased;
        private static bool sawChase;
        private static bool sawRun;
        private static bool sawBlink;
        private static bool changedFacingDuringBlink;
        private static bool sawTeleportBehindUpdatedFacing;
        private static bool sawAttack;
        private static bool sawHitbox;
        private static bool firstAttackCompleted;
        private static bool movedToEdge;
        private static bool sawRejectedEdgeBlink;
        private static bool requestedDeath;
        private static bool sawDeath;
        private static bool sawHiddenVisual;
        private static ForestAssassinAI.AssassinState previousState;

        static ForestAssassinPlayModeValidator()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= UpdateValidation;
            EditorApplication.update += UpdateValidation;
        }

        [MenuItem("Echo Afterlight/Enemies/Run Forest Assassin Play Mode Validation")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Forest Assassin validation cannot start while Play Mode is changing.");
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException($"Forest Assassin prefab is missing: {PrefabPath}");
            GameObject referencePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReferencePrefabPath);
            SpriteRenderer referenceVisual = referencePrefab != null ? referencePrefab.GetComponentInChildren<Animator>()?.GetComponent<SpriteRenderer>() : null;
            if (referenceVisual == null || referenceVisual.sprite == null)
                throw new InvalidOperationException("RangedEnemy_Triple is missing its first Idle sprite.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save or discard scene changes before validation.");
            }

            string originalScene = SceneManager.GetActiveScene().path;
            if (string.IsNullOrEmpty(originalScene)) originalScene = "Assets/Scenes/Boot.unity";
            SessionState.SetString(OriginalSceneKey, originalScene);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject floor = new GameObject("Validation Floor");
            SceneManager.MoveGameObjectToScene(floor, scene);
            const float floorTop = -0.44f;
            floor.transform.position = new Vector3(0f, floorTop - 0.5f, 0f);
            BoxCollider2D floorCollider = floor.AddComponent<BoxCollider2D>();
            floorCollider.size = new Vector2(40f, 1f);

            GameObject assassin = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            assassin.name = "Validation Forest Assassin";
            assassin.transform.position = new Vector3(0f, 0f, 0f);
            CheckIdleHeights(assassin, referenceVisual, floorTop);

            GameObject player = new GameObject("Validation Player");
            SceneManager.MoveGameObjectToScene(player, scene);
            player.tag = "Player";
            player.transform.position = new Vector3(30f, 0f, 0f);
            Rigidbody2D playerBody = player.AddComponent<Rigidbody2D>();
            playerBody.bodyType = RigidbodyType2D.Kinematic;
            playerBody.gravityScale = 0f;
            playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();
            playerCollider.size = new Vector2(0.4f, 0.9f);
            player.AddComponent<PlayerHealth>();
            player.AddComponent<ForestAssassinValidationFacing>();

            SessionState.SetBool(RunningKey, true);
            SessionState.SetString(ResultKey, string.Empty);
            EditorApplication.isPlaying = true;
        }

        private static void CheckIdleHeights(GameObject assassin, SpriteRenderer referenceVisual, float floorTop)
        {
            // Measured source rows in each 580 px rect, from the crown to the foot tip.
            SpriteRenderer assassinVisual = assassin.GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>();
            SpriteRenderer reference = new GameObject("RangedEnemy_Triple Idle Reference").AddComponent<SpriteRenderer>();
            reference.sprite = referenceVisual.sprite;
            reference.sharedMaterial = referenceVisual.sharedMaterial;
            reference.transform.localScale = referenceVisual.transform.lossyScale;
            float referenceFoot = SpritePointY(reference, 49f);
            reference.transform.position = new Vector3(-2f, floorTop - referenceFoot, 0f);
            float foot = SpritePointY(assassinVisual, 57f);
            float referenceHeight = SpritePointY(reference, 459f) - floorTop;
            float assassinHeight = SpritePointY(assassinVisual, 461f) - foot;
            const float tolerance = 0.00001f;
            bool aligned = Mathf.Abs(foot - floorTop) <= tolerance;
            bool equal = Mathf.Abs(assassinHeight - referenceHeight) <= tolerance;
            string result = $"Idle anatomy on shared floor: RangedEnemy_Triple={referenceHeight:F6}, ForestAssassin={assassinHeight:F6}, footDelta={foot - floorTop:F6}.";
            SessionState.SetString(HeightResultKey, result);
            SessionState.SetBool(HeightResultKey + ".Matches", aligned && equal);
        }

        private static float SpritePointY(SpriteRenderer renderer, float pixelsFromBottom)
        {
            Sprite sprite = renderer.sprite;
            float localY = (pixelsFromBottom - sprite.pivot.y) / sprite.pixelsPerUnit;
            return renderer.transform.TransformPoint(0f, localY, 0f).y;
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(RunningKey, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode) BeginChecks();
            else if (change == PlayModeStateChange.EnteredEditMode) FinishAndCleanUp();
        }

        private static void BeginChecks()
        {
            startedAt = EditorApplication.timeSinceStartup;
            damageEvents = 0;
            sawIdle = sawPatrol = sawWalk = targetReleased = sawChase = sawRun = false;
            sawBlink = changedFacingDuringBlink = sawTeleportBehindUpdatedFacing = false;
            sawAttack = sawHitbox = firstAttackCompleted = movedToEdge = sawRejectedEdgeBlink = false;
            requestedDeath = sawDeath = sawHiddenVisual = false;
            previousState = ForestAssassinAI.AssassinState.Idle;
            GameObject player = GameObject.Find("Validation Player");
            if (player == null) { Fail("Validation player did not enter Play Mode."); return; }
            player.GetComponent<PlayerHealth>().Damaged += CountDamage;
        }

        private static void UpdateValidation()
        {
            if (!SessionState.GetBool(RunningKey, false) || !EditorApplication.isPlaying) return;
            GameObject assassin = GameObject.Find("Validation Forest Assassin");
            GameObject player = GameObject.Find("Validation Player");
            if (assassin == null || player == null) { Fail("Validation rig disappeared."); return; }

            ForestAssassinAI ai = assassin.GetComponent<ForestAssassinAI>();
            DamageableDummy damageable = assassin.GetComponent<DamageableDummy>();
            Animator animator = assassin.GetComponentInChildren<Animator>(true);
            ForestAssassinValidationFacing facing = player.GetComponent<ForestAssassinValidationFacing>();
            Transform visual = assassin.transform.Find("ForestAssassin Visual");
            if (ai == null || damageable == null || animator == null || facing == null || visual == null)
            {
                Fail("A required Forest Assassin runtime component is missing.");
                return;
            }

            AnimatorStateInfo animation = animator.GetCurrentAnimatorStateInfo(0);
            sawIdle |= ai.CurrentState == ForestAssassinAI.AssassinState.Idle && animation.IsName("Idle");
            if (ai.CurrentState == ForestAssassinAI.AssassinState.Patrol)
            {
                sawPatrol = true;
                sawWalk |= animation.IsName("Walk");
                if (!targetReleased && sawIdle && sawWalk)
                {
                    player.transform.position = new Vector3(15f, 0f, 0f);
                    chaseStart = assassin.transform.position;
                    targetReleased = true;
                }
            }

            if (ai.CurrentState == ForestAssassinAI.AssassinState.Chase)
            {
                sawChase = true;
                sawRun |= animation.IsName("Run");
            }

            if (ai.CurrentState == ForestAssassinAI.AssassinState.Blink)
            {
                if (!sawBlink)
                {
                    if (Vector2.Distance(chaseStart, assassin.transform.position) < 0.5f)
                    {
                        Fail("Blink began before a physical chase.");
                        return;
                    }
                    sawBlink = true;
                    blinkStart = assassin.transform.position;
                }

                if (!changedFacingDuringBlink)
                {
                    facing.FacingDirection = -1f;
                    player.transform.position += Vector3.right * 0.2f;
                    changedFacingDuringBlink = true;
                }
            }

            if (ai.CurrentState == ForestAssassinAI.AssassinState.Attack)
            {
                if (!sawAttack)
                {
                    // Rigidbody2D.position can lead Transform synchronization by one editor callback.
                    sawTeleportBehindUpdatedFacing = ai.LastBlinkTargetFacing < 0f
                        && ai.LastBlinkDestination.x > player.transform.position.x;
                    damageAtAttackStart = damageEvents;
                }
                sawAttack = true;
                sawHitbox |= ai.IsAttackHitboxActive;
            }

            if (previousState == ForestAssassinAI.AssassinState.Attack && ai.CurrentState == ForestAssassinAI.AssassinState.Recovery && !firstAttackCompleted)
            {
                firstAttackCompleted = true;
                int hits = damageEvents - damageAtAttackStart;
                if (hits != 1) { Fail($"First attack produced {hits} damage events instead of one."); return; }
                player.transform.position = new Vector3(19.7f, 0f, 0f);
                facing.FacingDirection = -1f;
                movedToEdge = true;
            }

            if (movedToEdge && ai.CurrentState == ForestAssassinAI.AssassinState.Blink && previousState != ForestAssassinAI.AssassinState.Blink)
            {
                blinkStart = assassin.transform.position;
                changedFacingDuringBlink = true;
            }

            if (movedToEdge && previousState == ForestAssassinAI.AssassinState.Blink && ai.CurrentState == ForestAssassinAI.AssassinState.Chase)
            {
                sawRejectedEdgeBlink |= Vector2.Distance(assassin.transform.position, blinkStart) < 0.25f;
            }

            if (sawRejectedEdgeBlink && !requestedDeath)
            {
                requestedDeath = damageable.TakeDamage(new DamageInfo(1000, Vector2.left, 0f, 0f, player.transform));
            }
            if (requestedDeath && ai.CurrentState == ForestAssassinAI.AssassinState.Death) sawDeath = true;
            if (sawDeath && !visual.gameObject.activeSelf) sawHiddenVisual = true;

            if (sawHiddenVisual && !damageable.IsDead && ai.CurrentState == ForestAssassinAI.AssassinState.Idle)
            {
                if (!sawIdle || !sawPatrol || !sawWalk || !sawChase || !sawRun || !sawBlink || !sawTeleportBehindUpdatedFacing || !sawAttack || !sawHitbox)
                {
                    Fail($"Missing observation. Idle={sawIdle}, Patrol={sawPatrol}, Walk={sawWalk}, Chase={sawChase}, Run={sawRun}, Blink={sawBlink}, Behind={sawTeleportBehindUpdatedFacing}, Attack={sawAttack}, Hitbox={sawHitbox}, FacingValue={facing.FacingDirection:F1}, UsedFacing={ai.LastBlinkTargetFacing:F1}, DestinationX={ai.LastBlinkDestination.x:F2}, PlayerX={player.transform.position.x:F2}.");
                    return;
                }
                Pass();
                return;
            }

            previousState = ai.CurrentState;
            if (EditorApplication.timeSinceStartup - startedAt > 25d)
            {
                Fail($"Timed out. Idle={sawIdle}, Patrol={sawPatrol}, Walk={sawWalk}, Chase={sawChase}, Run={sawRun}, Blink={sawBlink}, Behind={sawTeleportBehindUpdatedFacing}, Attack={sawAttack}, Hitbox={sawHitbox}, EdgeRejected={sawRejectedEdgeBlink}, Death={sawDeath}.");
            }
        }

        private static void CountDamage() => damageEvents++;

        private static void Pass()
        {
            if (!SessionState.GetBool(HeightResultKey + ".Matches", false))
            {
                Fail(SessionState.GetString(HeightResultKey, "Missing Idle height comparison."));
                return;
            }
            SessionState.SetString(ResultKey, "FOREST_ASSASSIN_PLAYMODE_VALIDATION_PASSED: stable Idle/Patrol, Run chase before Blink, updated-facing behind teleport, one-hit attack window, cooldown edge rejection, death cancellation and respawn verified. " + SessionState.GetString(HeightResultKey, string.Empty));
            EditorApplication.isPlaying = false;
        }

        private static void Fail(string reason)
        {
            SessionState.SetString(ResultKey, "FOREST_ASSASSIN_PLAYMODE_VALIDATION_FAILED: " + reason);
            EditorApplication.isPlaying = false;
        }

        private static void FinishAndCleanUp()
        {
            SessionState.SetBool(RunningKey, false);
            string result = SessionState.GetString(ResultKey, "FOREST_ASSASSIN_PLAYMODE_VALIDATION_FAILED: no result recorded.");
            string originalScene = SessionState.GetString(OriginalSceneKey, "Assets/Scenes/Boot.unity");
            if (!string.IsNullOrEmpty(originalScene) && System.IO.File.Exists(originalScene)) EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
            if (result.StartsWith("FOREST_ASSASSIN_PLAYMODE_VALIDATION_PASSED", StringComparison.Ordinal)) Debug.Log(result);
            else Debug.LogError(result);
        }
    }
}
