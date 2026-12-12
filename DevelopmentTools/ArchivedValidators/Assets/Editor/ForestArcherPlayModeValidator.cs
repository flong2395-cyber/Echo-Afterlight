using System;
using System.Collections.Generic;
using System.Reflection;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    // Runs in a temporary scene so it exercises animation events and physics in actual Play Mode.
    [InitializeOnLoad]
    public static class ForestArcherPlayModeValidator
    {
        private const string PrefabPath = "Assets/Prefabs/Enemies/Ranged/BasicEnemy_ForestArcher.prefab";
        private const string RunningKey = "EchoAfterlight.ForestArcherValidation.Running";
        private const string OriginalSceneKey = "EchoAfterlight.ForestArcherValidation.OriginalScene";
        private const string ResultKey = "EchoAfterlight.ForestArcherValidation.Result";
        private const string BackJumpOnlyKey = "EchoAfterlight.ForestArcherValidation.BackJumpOnly";
        private const string SceneSetupKey = "EchoAfterlight.ForestArcherValidation.SceneSetup";
        [Serializable] private sealed class SavedScenes { public SceneSetup[] scenes; }
        private static readonly string[] Names = { "2u BackJump", "5u Cadencia", "10u Cadencia", "15u Cadencia", "21u Idle", "Post Recovery", "Dos lados", "Cancelación mínima", "10 segundos" };
        private static readonly List<string> outcomes = new List<string>();
        private static readonly HashSet<EntityId> seenProjectiles = new HashSet<EntityId>();
        private static readonly List<float> shots = new List<float>();
        private static int test; private static float begun; private static bool action; private static bool exitOnCompletion; private static GameObject archer; private static GameObject player;
        private static float nextTrace;
        private static readonly List<string> trace = new List<string>();
        private static bool sawJump, sawRecovery;
        private static float jumpStartX, recoveryEndsAt;
        private static bool cleaning, leftPhase, sideRightPassed, sideCaptured, sideDirectionCaptured;
        private static float cleanupFrame;
        private static double cleanupStarted;
        private static bool sideOriginCorrect;
        private static string sideTrace;
        private static readonly List<string> cancelTrace = new List<string>();
        private static ForestArcherAI.ArcherState previousCancelState;
        private static bool cancellationObserved, cancelledShotObserved, postRecoveryShotObserved;
        private static float cancelEnteredAt, cancelRecoveryEndsAt;

        static ForestArcherPlayModeValidator() { EditorApplication.playModeStateChanged -= OnState; EditorApplication.playModeStateChanged += OnState; EditorApplication.update -= Tick; EditorApplication.update += Tick; }

        [MenuItem("Echo Afterlight/Enemies/Run Forest Archer Play Mode Validation")]
        public static void Run()
        {
            StartRun(false);
        }

        [MenuItem("Echo Afterlight/Enemies/Diagnose Forest Archer BackJump 2u")]
        public static void RunBackJumpOnly()
        {
            StartRun(true);
        }

        private static void StartRun(bool backJumpOnly)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Forest Archer validation requires Edit Mode."); return; }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) throw new InvalidOperationException("Forest Archer prefab is missing.");
            for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) throw new InvalidOperationException("Save all open scenes before validation.");
            SessionState.SetString(SceneSetupKey, JsonUtility.ToJson(new SavedScenes { scenes = EditorSceneManager.GetSceneManagerSetup() }));
            SessionState.SetBool(BackJumpOnlyKey, backJumpOnly);
            string scene = SceneManager.GetActiveScene().path; SessionState.SetString(OriginalSceneKey, string.IsNullOrEmpty(scene) ? "Assets/Scenes/Boot.unity" : scene);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); SessionState.SetBool(RunningKey, true); SessionState.SetString(ResultKey, string.Empty); EditorApplication.isPlaying = true;
        }

        // Entry point for CI/batch execution.  It exits only after the asynchronous Play Mode run finishes.
        public static void RunBatch() { exitOnCompletion = true; Run(); }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) { test = 0; outcomes.Clear(); cleaning = false; leftPhase = false; try { Setup(); } catch (Exception e) { Fail("error de preparación: " + e); } }
            else if (state == PlayModeStateChange.EnteredEditMode) Finish();
        }

        private static void Setup()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            foreach (EnemyProjectile projectile in UnityEngine.Object.FindObjectsByType<EnemyProjectile>()) UnityEngine.Object.DestroyImmediate(projectile.gameObject);
            archer = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)); archer.name = "FA Test Archer";
            player = new GameObject("FA Test Player"); player.tag = "Player"; Rigidbody2D rb = player.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.constraints = RigidbodyConstraints2D.FreezeAll; player.AddComponent<BoxCollider2D>().size = new Vector2(.4f, .9f); player.AddComponent<PlayerHealth>();
            Box("FA Test Floor", new Vector2(0f, -.94f), new Vector2(80f, 1f));
            float distance = test == 0 || test == 5 ? 2f : test == 4 ? 21f : test == 1 ? 5f : test == 2 || test == 8 ? 10f : 15f;
            player.transform.position = new Vector3(distance, 0f, 0f); begun = Time.time; action = false; seenProjectiles.Clear(); shots.Clear();
            sawJump = false; sawRecovery = false; jumpStartX = archer.transform.position.x; recoveryEndsAt = 0f;
            if (test == 6 || test == 7) InstallSpawnProbe();
            if (test == 7) { cancelTrace.Clear(); previousCancelState = aiState(); cancellationObserved = false; cancelledShotObserved = false; postRecoveryShotObserved = false; }
            if (SessionState.GetBool(BackJumpOnlyKey, false)) { trace.Clear(); nextTrace = 0f; Physics2D.SyncTransforms(); TraceSetup(); }
        }

        private static void Tick()
        {
            try { TickCore(); }
            catch (Exception e)
            {
                if (SessionState.GetBool(RunningKey, false) && EditorApplication.isPlaying)
                {
                    cleaning = false;
                    outcomes.Add("INCONCLUSIVE " + Names[Mathf.Min(test, Names.Length - 1)] + " — excepción: " + e);
                    Advance();
                }
            }
        }

        private static void TickCore()
        {
            if (!SessionState.GetBool(RunningKey, false) || !EditorApplication.isPlaying) return;
            if (cleaning)
            {
                if (Time.frameCount <= cleanupFrame || SceneManager.GetActiveScene().rootCount != 0)
                {
                    if (EditorApplication.timeSinceStartup - cleanupStarted > 5.0)
                    {
                        outcomes.Add("INCONCLUSIVE aislamiento: no terminó la limpieza de la escena temporal");
                        SessionState.SetString(ResultKey, "FOREST_ARCHER_PLAYMODE_VALIDATION_INCONCLUSIVE\n" + string.Join("\n", outcomes));
                        EditorApplication.isPlaying = false;
                    }
                    return;
                }
                cleaning = false;
                try { Setup(); if (test == 6 && leftPhase) player.transform.position = new Vector3(-15f, 0f); }
                catch (Exception e) { Fail("error de preparación: " + e); }
                return;
            }
            if (archer == null || player == null) { Fail("escena temporal desapareció"); return; }
            ForestArcherAI ai = archer.GetComponent<ForestArcherAI>(); float elapsed = Time.time - begun; RecordShots();
            if (SessionState.GetBool(BackJumpOnlyKey, false) && elapsed >= nextTrace) { TraceSample(ai, elapsed); nextTrace = elapsed + .1f; }
            if (elapsed > (test == 8 ? 12f : 5f))
            {
                if (test == 7 && !action)
                {
                    outcomes.Add("INCONCLUSIVE Cancelación mínima — no se observó Attack antes del evento de disparo\n" + string.Join("\n", cancelTrace));
                    Advance(); return;
                }
                if (test == 6 && sideCaptured && !sideDirectionCaptured)
                {
                    outcomes.Add("INCONCLUSIVE Dos lados — origen observado pero dirección no capturada: " + sideTrace);
                    Advance();
                }
                else Fail("tiempo agotado" + (test == 6 ? (leftPhase ? " esperando disparo izquierdo" : " esperando disparo derecho") : test == 7 ? "\n" + string.Join("\n", cancelTrace) : string.Empty));
                return;
            }
            switch (test)
            {
                case 0:
                    if (ai.State == ForestArcherAI.ArcherState.BackJump)
                    {
                        sawJump = true;
                        if (sawRecovery || shots.Count != 0) { Fail("disparo o salto repetido durante BackJump"); return; }
                    }
                    else if (ai.State == ForestArcherAI.ArcherState.Recovery)
                    {
                        if (!sawJump || archer.transform.position.x >= jumpStartX - .1f || shots.Count != 0) { Fail("BackJump no terminó con retroceso limpio"); return; }
                        if (!sawRecovery) { sawRecovery = true; recoveryEndsAt = (float)Field(ai, "stateEndsAt"); }
                    }
                    else if (sawRecovery)
                    {
                        if (Time.time + .001f < recoveryEndsAt) { Fail("Recovery terminó antes del plazo configurado"); return; }
                        if (ai.State == ForestArcherAI.ArcherState.Attack && shots.Count > 0) Pass();
                    }
                    else if (sawJump) { Fail("BackJump terminó sin observar Recovery"); return; }
                    break;
                case 1: case 2: case 3: if (elapsed > 3.2f) Check(ConstantShots(4), $"a {(test == 1 ? 5 : test == 2 ? 10 : 15)}u no mantuvo ataques constantes: {ShotReport()}"); break;
                case 4: if (elapsed > 1f) Check(ai.State == ForestArcherAI.ArcherState.Idle && shots.Count == 0, "a 21u no permaneció Idle"); break;
                case 5:
                    if (!action && elapsed > .9f) { player.transform.position = archer.transform.position + Vector3.right * 10f; action = true; }
                    if (action && elapsed > 2f) Check(shots.Count > 0, "no atacó al terminar BackJump y Recovery");
                    break;
                case 6:
                    if (sideCaptured && sideDirectionCaptured)
                    {
                        outcomes.Add((sideOriginCorrect ? "PASS " : "FAIL ") + (leftPhase ? "disparo izquierdo " : "disparo derecho ") + sideTrace);
                        if (!leftPhase) { sideRightPassed = sideOriginCorrect; leftPhase = true; BeginCleanup(); }
                        else if (sideRightPassed && sideOriginCorrect) Pass();
                        else Fail("origen o dirección incorrectos; ver trazas por lado");
                    }
                    break;
                case 7:
                    UpdateCancellation(ai, elapsed);
                    break;
                case 8: if (elapsed > 10.2f) Check(ConstantShots(15), "diez segundos con eventos perdidos o bloqueo: " + ShotReport()); break;
            }
        }

        private static void RecordShots() { foreach (EnemyProjectile projectile in UnityEngine.Object.FindObjectsByType<EnemyProjectile>()) if (seenProjectiles.Add(projectile.GetEntityId())) shots.Add(Time.time - begun); }
        private static bool ConstantShots(int minimum) { if (shots.Count < minimum) return false; for (int i = 1; i < shots.Count; i++) if (shots[i] - shots[i - 1] < .52f || shots[i] - shots[i - 1] > .66f) return false; return true; }
        private static string ShotReport() { var intervals = new List<string>(); for (int i = 1; i < shots.Count; i++) intervals.Add((shots[i] - shots[i - 1]).ToString("F3")); return $"disparos={shots.Count}; intervalos=[{string.Join(", ", intervals)}]"; }
        private static bool CheckOrigin(bool right) { foreach (EnemyProjectile p in UnityEngine.Object.FindObjectsByType<EnemyProjectile>()) if (right ? p.transform.position.x <= archer.transform.position.x : p.transform.position.x >= archer.transform.position.x) return false; return true; }
        private static void Box(string name, Vector2 pos, Vector2 size) { GameObject go = new GameObject(name); go.transform.position = pos; go.AddComponent<BoxCollider2D>().size = size; }
        private static void Check(bool ok, string reason) { if (ok) Pass(); else Fail(reason); }
        private static void Pass() { outcomes.Add("PASS " + Names[test] + (shots.Count > 0 ? " — " + ShotReport() : string.Empty)); Advance(); }
        private static void Fail(string reason) { outcomes.Add("FAIL " + Names[Mathf.Min(test, Names.Length - 1)] + " — " + reason); Advance(); }
        private static void Advance()
        {
            test++; leftPhase = false;
            if (SessionState.GetBool(BackJumpOnlyKey, false) || test == Names.Length)
            {
                bool failed = outcomes.Exists(x => x.StartsWith("FAIL ", StringComparison.Ordinal));
                bool inconclusive = outcomes.Exists(x => x.StartsWith("INCONCLUSIVE ", StringComparison.Ordinal));
                SessionState.SetString(ResultKey, "FOREST_ARCHER_PLAYMODE_VALIDATION_" + (failed ? "FAILED" : inconclusive ? "INCONCLUSIVE" : "PASSED") + "\n" + string.Join("\n", outcomes) + TraceResult());
                EditorApplication.isPlaying = false;
            }
            else BeginCleanup();
        }
        private static void BeginCleanup()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) UnityEngine.Object.Destroy(root);
            foreach (EnemyProjectile projectile in UnityEngine.Object.FindObjectsByType<EnemyProjectile>()) UnityEngine.Object.Destroy(projectile.gameObject);
            archer = null; player = null; seenProjectiles.Clear(); shots.Clear(); sideCaptured = false; sideDirectionCaptured = false;
            cleanupFrame = Time.frameCount; cleanupStarted = EditorApplication.timeSinceStartup; cleaning = true;
        }

        private static void InstallSpawnProbe()
        {
            ForestArcherAI owner = archer.GetComponent<ForestArcherAI>();
            EnemyProjectile source = (EnemyProjectile)Field(owner, "projectileTemplate");
            GameObject template = UnityEngine.Object.Instantiate(source.gameObject);
            template.name = "FA Test Projectile Template"; template.SetActive(false);
            template.AddComponent<ForestArcherSpawnProbe>();
            typeof(ForestArcherAI).GetField("projectileTemplate", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, template.GetComponent<EnemyProjectile>());
            sideCaptured = false; sideDirectionCaptured = false; sideTrace = string.Empty;
        }

        internal static void CaptureSpawn(EnemyProjectile projectile)
        {
            if (!SessionState.GetBool(RunningKey, false) || cleaning || archer == null) return;
            if (test == 7)
            {
                ForestArcherAI current = archer.GetComponent<ForestArcherAI>();
                cancelTrace.Add($"evento creación proyectil t={Time.time - begun:F3} estado={current.State} posición={projectile.transform.position} recoveryObservado={sawRecovery}");
                if (action && (!sawRecovery || Time.time < cancelRecoveryEndsAt || current.State != ForestArcherAI.ArcherState.Attack)) cancelledShotObserved = true;
                else if (action) postRecoveryShotObserved = true;
                return;
            }
            if (test != 6 || sideCaptured) return;
            ForestArcherAI owner = archer.GetComponent<ForestArcherAI>();
            Transform spawn = (Transform)Field(owner, "projectileSpawnPoint");
            SpriteRenderer visual = (SpriteRenderer)Field(owner, "visualRenderer");
            Vector3 local = archer.transform.InverseTransformPoint(spawn.position);
            Vector3 actual = projectile.transform.position;
            bool right = !leftPhase;
            sideOriginCorrect = right ? actual.x > archer.transform.position.x : actual.x < archer.transform.position.x;
            sideTrace = $"spawn={actual} archer={archer.transform.position} facing={owner.FacingDirection} flipX={visual.flipX} scale={archer.transform.lossyScale} muzzleLocal={local} muzzleGlobal={spawn.position}";
            sideCaptured = true;
        }

        internal static void CaptureDirection(EnemyProjectile projectile)
        {
            if (!sideCaptured || sideDirectionCaptured || archer == null || test != 6 || cleaning) return;
            Vector2 direction = (Vector2)typeof(EnemyProjectile).GetField("travelDirection", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(projectile);
            sideTrace += $" direction={direction}";
            sideOriginCorrect &= leftPhase ? direction.x < 0f : direction.x > 0f;
            sideDirectionCaptured = true;
        }

        private static ForestArcherAI.ArcherState aiState() => archer.GetComponent<ForestArcherAI>().State;

        private static void UpdateCancellation(ForestArcherAI ai, float elapsed)
        {
            Animator animator = (Animator)Field(ai, "animator");
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (ai.State != previousCancelState)
            {
                cancelTrace.Add($"transición t={elapsed:F3} {previousCancelState}→{ai.State} animator={stateInfo.shortNameHash} normalized={stateInfo.normalizedTime:F3} disparos={shots.Count}");
                previousCancelState = ai.State;
            }
            if (!action)
            {
                if (shots.Count > 0 || sideCaptured) { outcomes.Add("INCONCLUSIVE Cancelación mínima — disparo anterior a la entrada en rango\n" + string.Join("\n", cancelTrace)); Advance(); return; }
                if (ai.State != ForestArcherAI.ArcherState.Attack || !stateInfo.IsName("Attack")) return;
                AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
                if (clips.Length == 0) return;
                AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clips[0].clip);
                float release = float.PositiveInfinity;
                foreach (AnimationEvent animationEvent in events) if (animationEvent.functionName == "AnimationEvent_FireProjectile") release = Mathf.Min(release, animationEvent.time);
                float clipTime = stateInfo.normalizedTime * clips[0].clip.length;
                if (float.IsPositiveInfinity(release) || clipTime >= release) return;
                player.transform.position = archer.transform.position + Vector3.right * 2f;
                Physics2D.SyncTransforms(); action = true; cancelEnteredAt = Time.time;
                cancelTrace.Add($"entrada rango t={elapsed:F3} distancia={Mathf.Abs(player.transform.position.x - archer.transform.position.x):F3} clip={clips[0].clip.name} tiempoClip={clipTime:F3} eventoFire={release:F3} disparos={shots.Count}");
                return;
            }
            if (!cancellationObserved && ai.State != ForestArcherAI.ArcherState.Attack)
            {
                cancellationObserved = true;
                cancelTrace.Add($"cancelación observada t={elapsed:F3} trasEntrada={Time.time - cancelEnteredAt:F3} estado={ai.State}");
            }
            if (ai.State == ForestArcherAI.ArcherState.BackJump) sawJump = true;
            if (ai.State == ForestArcherAI.ArcherState.Recovery && !sawRecovery)
            {
                sawRecovery = true; cancelRecoveryEndsAt = (float)Field(ai, "stateEndsAt");
            }
            if (cancelledShotObserved) { Fail("proyectil generado antes de finalizar BackJump/Recovery\n" + string.Join("\n", cancelTrace)); return; }
            if (sawRecovery && ai.State != ForestArcherAI.ArcherState.Recovery && Time.time + .001f < cancelRecoveryEndsAt)
            { Fail("Recovery terminó antes de su plazo\n" + string.Join("\n", cancelTrace)); return; }
            if (cancellationObserved && sawJump && sawRecovery && postRecoveryShotObserved && Time.time >= cancelRecoveryEndsAt)
            { outcomes.Add("TRACE Cancelación mínima\n" + string.Join("\n", cancelTrace)); Pass(); }
        }
        private static string TraceResult() => SessionState.GetBool(BackJumpOnlyKey, false) ? "\nFOREST_ARCHER_BACKJUMP_DIAGNOSTIC\n" + string.Join("\n", trace) : string.Empty;

        private static object Field(ForestArcherAI ai, string name) => typeof(ForestArcherAI).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ai);
        private static bool Probe(ForestArcherAI ai, string name, Vector2 point) => (bool)typeof(ForestArcherAI).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ai, new object[] { point });

        private static void TraceSetup()
        {
            ForestArcherAI ai = archer.GetComponent<ForestArcherAI>(); Rigidbody2D rb = archer.GetComponent<Rigidbody2D>(); Collider2D collider = archer.GetComponent<Collider2D>();
            trace.Add($"setup archer={rb.position} player={player.transform.position} horizontalDistance={Mathf.Abs(player.transform.position.x - rb.position.x):F3} time={Time.time:F3} fixedDelta={Time.fixedDeltaTime:F3} gravity={Physics2D.gravity} layer={archer.layer} mask={((LayerMask)Field(ai, "obstructionMask")).value} colliderBounds={collider.bounds} detection={Field(ai, "detectionRange")} minRange={Field(ai, "minAttackRange")} jumpDistance={Field(ai, "backJumpDistance")} jumpHeight={Field(ai, "backJumpHeight")} jumpDuration={Field(ai, "backJumpDuration")} jumpCooldown={Field(ai, "backJumpCooldown")} minJump={Field(ai, "minimumJumpDistance")} clearance={Field(ai, "jumpClearance")} floorTop=-0.44");
            int players = GameObject.FindGameObjectsWithTag("Player").Length;
            trace.Add($"setup taggedPlayers={players} projectiles={UnityEngine.Object.FindObjectsByType<EnemyProjectile>().Length} roots={SceneManager.GetActiveScene().rootCount}");
            BoxCollider2D archerBox = collider as BoxCollider2D;
            trace.Add($"physics queryStartsInside={Physics2D.queriesStartInColliders} defaultContactOffset={Physics2D.defaultContactOffset:F6} archerScale={archer.transform.lossyScale} localOffset=({collider.offset.x:F6},{collider.offset.y:F6}) localSize=({archerBox.size.x:F6},{archerBox.size.y:F6}) edgeRadius={archerBox.edgeRadius:F6} boundsMin=({collider.bounds.min.x:F6},{collider.bounds.min.y:F6}) boundsMax=({collider.bounds.max.x:F6},{collider.bounds.max.y:F6})");
            float distance = (float)Field(ai, "backJumpDistance"); float minimum = (float)Field(ai, "minimumJumpDistance");
            for (; distance >= minimum; distance -= .5f)
            {
                Vector2 candidate = rb.position + Vector2.left * distance;
                trace.Add($"candidate x={candidate.x:F3} arc={Probe(ai, "IsSafeArc", candidate)} ground={Probe(ai, "HasGroundAt", candidate)} free={Probe(ai, "IsDestinationFree", candidate)}");
                Vector2 size = (Vector2)collider.bounds.size - Vector2.one * (float)Field(ai, "jumpClearance");
                Vector2 center = candidate + collider.offset;
                Collider2D[] overlaps = Physics2D.OverlapBoxAll(center, size, 0f, (LayerMask)Field(ai, "obstructionMask"));
                GameObject probeObject = new GameObject("FA Diagnostic Query Shape");
                probeObject.transform.position = center;
                BoxCollider2D probeCollider = probeObject.AddComponent<BoxCollider2D>();
                probeCollider.size = size;
                Physics2D.SyncTransforms();
                foreach (Collider2D hit in overlaps)
                {
                    ColliderDistance2D separation = Physics2D.Distance(probeCollider, hit);
                    trace.Add($"  overlap center=({center.x:F6},{center.y:F6}) size=({size.x:F6},{size.y:F6}) queryBottom={center.y - size.y * .5f:F6} hit={hit.name} layer={hit.gameObject.layer} trigger={hit.isTrigger} self={hit.transform.IsChildOf(archer.transform)} scale={hit.transform.lossyScale} hitTop={hit.bounds.max.y:F6} boundsGap={center.y - size.y * .5f - hit.bounds.max.y:F6} shapeDistance={separation.distance:F6} overlapped={separation.isOverlapped} valid={separation.isValid}");
                }
                UnityEngine.Object.DestroyImmediate(probeObject);
            }
        }

        private static void TraceSample(ForestArcherAI ai, float elapsed)
        {
            Rigidbody2D rb = archer.GetComponent<Rigidbody2D>(); Transform target = (Transform)Field(ai, "target");
            trace.Add($"t={elapsed:F3} state={ai.State} pos={rb.position} velocity={rb.linearVelocity} body={rb.bodyType} gravityScale={rb.gravityScale:F3} facing={ai.FacingDirection:F1} target={(target != null ? target.name : "null")} player={player.transform.position} dx={Mathf.Abs(player.transform.position.x - rb.position.x):F3} nextJump={Field(ai, "nextJump")} planned={Field(ai, "plannedJumpDestination")} shots={shots.Count}");
        }
        private static void Finish()
        {
            SessionState.SetBool(RunningKey, false);
            string result = SessionState.GetString(ResultKey, string.Empty);
            if (string.IsNullOrEmpty(result)) result = "FOREST_ARCHER_PLAYMODE_VALIDATION_INCONCLUSIVE: ejecución interrumpida\n" + string.Join("\n", outcomes);
            try
            {
                SavedScenes saved = JsonUtility.FromJson<SavedScenes>(SessionState.GetString(SceneSetupKey, string.Empty));
                if (saved == null || saved.scenes == null || saved.scenes.Length == 0) throw new InvalidOperationException("Configuración original no disponible.");
                EditorSceneManager.RestoreSceneManagerSetup(saved.scenes);
                SceneSetup[] restored = EditorSceneManager.GetSceneManagerSetup();
                bool same = restored.Length == saved.scenes.Length;
                if (same) for (int i = 0; i < restored.Length; i++)
                    if (restored[i].path != saved.scenes[i].path || restored[i].isLoaded != saved.scenes[i].isLoaded || restored[i].isActive != saved.scenes[i].isActive) { same = false; break; }
                result += "\n" + (same ? "PASS" : "INCONCLUSIVE") + " configuración de escenas antes/después: rutas, carga y activa " + (same ? "coinciden" : "no coinciden");
            }
            catch (Exception e) { result += "\nINCONCLUSIVE restauración de escenas: " + e; }
            if (result.StartsWith("FOREST_ARCHER_PLAYMODE_VALIDATION_PASSED", StringComparison.Ordinal) && !result.Contains("INCONCLUSIVE")) Debug.Log(result); else Debug.LogError(result);
            if (exitOnCompletion) EditorApplication.Exit(result.StartsWith("FOREST_ARCHER_PLAYMODE_VALIDATION_PASSED", StringComparison.Ordinal) && !result.Contains("INCONCLUSIVE") ? 0 : 1);
        }
    }

    // Attached only to an inactive, runtime-only template clone in the isolated test scene.
    public sealed class ForestArcherSpawnProbe : MonoBehaviour
    {
        private EnemyProjectile projectile;
        private void OnEnable() { projectile = GetComponent<EnemyProjectile>(); ForestArcherPlayModeValidator.CaptureSpawn(projectile); }
        private void LateUpdate() { ForestArcherPlayModeValidator.CaptureDirection(projectile); }
    }
}
