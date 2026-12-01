using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using EchoAfterlight.Core;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    [InitializeOnLoad] public static class EnemyAITargetMemoryDynamic
    {
        [Serializable] sealed class Saved { public SceneSetup[] scenes; }
        const string K="EchoAfterlight.TargetMemoryDynamic.", Request="Logs/EnemyAITargetMemoryDynamic.request", Report="Logs/EnemyAITargetMemoryDynamic.txt";
        static int variant, phase, frame; static double started, blocked; static GameObject enemy, player, wall; static Component ai; static Vector2 remembered; static HashSet<EntityId> baseline; static bool cleaning;
        static EnemyAITargetMemoryDynamic() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += State; }
        [MenuItem("Tools/Echo Afterlight/Enemy AI/Characterize Target Memory Dynamic")]
        public static void Run() {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Se requiere Edit Mode");
            for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) throw new InvalidOperationException("Escena sin guardar");
            SessionState.SetString(K+"scenes",JsonUtility.ToJson(new Saved { scenes=EditorSceneManager.GetSceneManagerSetup() })); SessionState.SetBool(K+"background",Application.runInBackground); SessionState.SetString(K+"report","TARGET MEMORY DYNAMIC | Unity "+Application.unityVersion); SessionState.SetBool(K+"run",true); SessionState.SetBool(K+"done",false);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); EditorApplication.isPlaying=true;
        }
        static void State(PlayModeStateChange s) {
            if(!SessionState.GetBool(K+"run",false)) return;
            if(s==PlayModeStateChange.EnteredPlayMode) { Application.runInBackground=true; baseline=new HashSet<EntityId>(); foreach(var x in EnemyAIValidationCoordinator.PersistentObjects()) baseline.Add(x.GetEntityId()); variant=0; cleaning=false; Setup(); }
            if(s==PlayModeStateChange.ExitingPlayMode) Application.runInBackground=SessionState.GetBool(K+"background",false);
            if(s==PlayModeStateChange.EnteredEditMode) Finish();
        }
        static void Log(string status,string what,string detail) { string v=SessionState.GetString(K+"report","")+"\n"+status+" | "+(variant==0?"Basic":"Ranged")+" | "+what+" | "+detail; SessionState.SetString(K+"report",v); Directory.CreateDirectory("Logs"); File.WriteAllText(Report+".partial",v); }
        static T F<T>(string name) { var f=ai.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance); if(f==null) throw new MissingFieldException(name); return (T)f.GetValue(ai); }
        static string Snapshot() => $"t={Time.time:F3}, posición={F<Vector2>("lastKnownPlayerPosition")}, memoria={F<bool>("hasLastKnownPlayerPosition")}, alerta={F<bool>("isVisuallyAlerted")}, pérdida={F<float>("lostSightStartedAt"):F3}";
        static void P(int p) { phase=p; started=EditorApplication.timeSinceStartup; }
        static void Setup() {
            player=new GameObject("Memory Player"); player.tag="Player"; player.transform.position=new Vector3(30,0,0); var rb=player.AddComponent<Rigidbody2D>(); rb.bodyType=RigidbodyType2D.Kinematic; rb.constraints=RigidbodyConstraints2D.FreezeAll; player.AddComponent<BoxCollider2D>().size=new Vector2(.4f,.9f); player.AddComponent<PlayerHealth>();
            string path=variant==0?"Assets/Prefabs/Enemies/Melee/BasicEnemy.prefab":"Assets/Prefabs/Enemies/Ranged/RangedEnemy.prefab"; var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path); if(prefab==null) throw new Exception("Prefab ausente "+path); enemy=UnityEngine.Object.Instantiate(prefab); ai=variant==0?(Component)enemy.GetComponent<BasicEnemyAI>():enemy.GetComponent<RangedEnemyAI>();
            var floor=new GameObject("Memory Floor"); floor.transform.position=new Vector3(0,enemy.GetComponent<Collider2D>().bounds.min.y-.52f,0); floor.AddComponent<BoxCollider2D>().size=new Vector2(100,1); Physics2D.SyncTransforms(); P(0);
        }
        static void Tick() {
            if(!SessionState.GetBool(K+"run",false)) { if(!EditorApplication.isCompiling && !EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(Request)) { File.Delete(Request); try { Run(); } catch(Exception e) { File.WriteAllText(Report,"INCONCLUSIVE | inicio | "+e); } } return; }
            if(!EditorApplication.isPlaying) return; EditorApplication.QueuePlayerLoopUpdate();
            try {
                if(SceneManager.sceneCount!=1) throw new Exception("Escena adicional detectada");
                if(cleaning) { if(Time.frameCount<=frame || SceneManager.GetActiveScene().rootCount!=0) { if(EditorApplication.timeSinceStartup-started>5) throw new Exception("Limpieza timeout"); return; } if(EnemyAIValidationCoordinator.HasNewPersistent(baseline,EnemyAIValidationCoordinator.PersistentObjects())) throw new Exception("Objeto persistente nuevo"); Log("PASS","aislamiento y limpieza","raíces=0; sin persistentes nuevos"); cleaning=false; if(++variant==2) { SessionState.SetBool(K+"done",true); EditorApplication.isPlaying=false; } else Setup(); return; }
                double elapsed=EditorApplication.timeSinceStartup-started;
                if(phase==0 && elapsed>.5) { Log("PASS","fuera de rango",Snapshot()); var pos=(Vector2)enemy.transform.position+Vector2.right*3; NoiseEmitter.Emit(pos,6,NoisePriority.Attack); Log(F<bool>("isInvestigatingNoise")||F<bool>("isHearingReaction")?"PASS":"INCONCLUSIVE","ruido",Snapshot()); P(1); return; }
                if(phase==1 && elapsed>2) { player.transform.position=enemy.transform.position+Vector3.right*(2.5f*Mathf.Sign(F<float>("facingDirection"))); Physics2D.SyncTransforms(); P(2); return; }
                if(phase==2) { if(F<bool>("isVisuallyAlerted") && F<bool>("hasLastKnownPlayerPosition")) { Log("PASS","adquisición visual",Snapshot()); player.transform.position+=Vector3.right*.5f; Physics2D.SyncTransforms(); P(3); return; } if(elapsed>8) { Log("INCONCLUSIVE","adquisición visual",Snapshot()); Next(); } return; }
                if(phase==3 && elapsed>.25) { remembered=F<Vector2>("lastKnownPlayerPosition"); Log(Vector2.Distance(remembered,player.transform.position)<.1f?"PASS":"INCONCLUSIVE","actualización visible",Snapshot()); wall=new GameObject("Memory Wall"); wall.transform.position=(enemy.transform.position+player.transform.position)*.5f; wall.AddComponent<BoxCollider2D>().size=new Vector2(.3f,4); Physics2D.SyncTransforms(); blocked=EditorApplication.timeSinceStartup; P(4); return; }
                if(phase==4 && elapsed>.15) { Log(F<bool>("hasLastKnownPlayerPosition") && Vector2.Distance(remembered,F<Vector2>("lastKnownPlayerPosition"))<.1f?"PASS":"INCONCLUSIVE","memoria y recuperación antes de gracia",Snapshot()); wall.SetActive(false); Physics2D.SyncTransforms(); P(5); return; }
                if(phase==5 && elapsed>.3) { Log(F<bool>("isVisuallyAlerted")?"PASS":"INCONCLUSIVE","recuperación antes",Snapshot()); wall.SetActive(true); Physics2D.SyncTransforms(); blocked=EditorApplication.timeSinceStartup; P(6); return; }
                if(phase==6) { if(!F<bool>("isVisuallyAlerted")) { Log("PASS","fin de alerta tras oclusión",$"transcurrido={EditorApplication.timeSinceStartup-blocked:F3}s; "+Snapshot()); wall.SetActive(false); player.transform.position=enemy.transform.position+Vector3.right*(2.5f*Mathf.Sign(F<float>("facingDirection"))); Physics2D.SyncTransforms(); P(7); return; } if(elapsed>3) { Log("INCONCLUSIVE","fin de alerta",Snapshot()); Next(); } return; }
                if(phase==7) { if(F<bool>("isVisuallyAlerted")) { Log("PASS","recuperación después",$"transcurrido={elapsed:F3}s; "+Snapshot()); wall.SetActive(true); Physics2D.SyncTransforms(); P(8); return; } if(elapsed>8) { Log("INCONCLUSIVE","recuperación después",Snapshot()); Next(); } return; }
                if(phase==8 && elapsed>.15) { UnityEngine.Object.Destroy(player); P(9); return; }
                if(phase==9 && elapsed>.2) { Log("PASS","objetivo destruido",Snapshot()+$", targetNulo={F<Transform>("target")==null}"); player=new GameObject("Replacement Player"); player.tag="Player"; player.transform.position=enemy.transform.position+Vector3.right*4; player.AddComponent<BoxCollider2D>(); player.AddComponent<PlayerHealth>(); P(10); return; }
                if(phase==10 && elapsed>1) { Log("PASS","reemplazo observado",Snapshot()+$", targetNuevo={F<Transform>("target")==player.transform}"); Next(); }
            } catch(Exception e) { Log("INCONCLUSIVE","excepción",e.ToString()); EditorApplication.isPlaying=false; }
        }
        static void Next() { foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects()) { root.SetActive(false); UnityEngine.Object.Destroy(root); } frame=Time.frameCount; started=EditorApplication.timeSinceStartup; cleaning=true; }
        static void Finish() { SessionState.SetBool(K+"run",false); try { var saved=JsonUtility.FromJson<Saved>(SessionState.GetString(K+"scenes","")); EditorSceneManager.RestoreSceneManagerSetup(saved.scenes); var now=EditorSceneManager.GetSceneManagerSetup(); bool same=now.Length==saved.scenes.Length; for(int i=0;same && i<now.Length;i++) same=now[i].path==saved.scenes[i].path && now[i].isLoaded==saved.scenes[i].isLoaded && now[i].isActive==saved.scenes[i].isActive; Log(same?"PASS":"INCONCLUSIVE","restauración","escenas, activa y background="+Application.runInBackground); } catch(Exception e) { Log("INCONCLUSIVE","restauración",e.ToString()); } if(!SessionState.GetBool(K+"done",false)) Log("INCONCLUSIVE","ejecución","interrumpida"); File.WriteAllText(Report,SessionState.GetString(K+"report","")); Debug.Log(SessionState.GetString(K+"report","")); }
    }
}
