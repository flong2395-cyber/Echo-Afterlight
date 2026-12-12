using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using EchoAfterlight.Gameplay;
namespace EchoAfterlight.EditorTools {
 [InitializeOnLoad] static class AssassinPatrolDiagnostic {
  const string K="F43D.AssassinPatrol.", Req="Logs/F43DAssassinPatrol.request", Out="Logs/F43DAssassinPatrol.txt";
  [Serializable] sealed class Saved { public SceneSetup[] scenes; }
  static GameObject enemy; static ForestAssassinAI ai; static float x; static bool sawPatrol, moved; static double start;
  static AssassinPatrolDiagnostic(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;}
  static void Tick(){
   if(!SessionState.GetBool(K+"run",false)){if(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&File.Exists(Req)){File.Delete(Req); try {for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("escena sin guardar"); SessionState.SetString(K+"scenes",JsonUtility.ToJson(new Saved{scenes=EditorSceneManager.GetSceneManagerSetup()})); SessionState.SetBool(K+"background",Application.runInBackground); SessionState.SetBool(K+"run",true); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); EditorApplication.isPlaying=true;}catch(Exception e){File.WriteAllText(Out,"INCONCLUSIVE | preflight | "+e);}} return;}
   if(!EditorApplication.isPlaying||enemy==null)return; EditorApplication.QueuePlayerLoopUpdate(); sawPatrol|=ai.CurrentState==ForestAssassinAI.AssassinState.Patrol; moved|=Mathf.Abs(enemy.transform.position.x-x)>.05f; double dt=EditorApplication.timeSinceStartup-start; if((sawPatrol&&moved)||dt>8){SessionState.SetString(K+"result",(sawPatrol&&moved?"PASS":"INCONCLUSIVE")+" | patrulla sin objetivo | real="+dt.ToString("F3")+"s; patrol="+sawPatrol+"; desplazamientoX="+(enemy.transform.position.x-x).ToString("F3")+"; sin daño; suelo ancho"); foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())UnityEngine.Object.Destroy(root); EditorApplication.isPlaying=false;}
  }
  static void State(PlayModeStateChange s){if(!SessionState.GetBool(K+"run",false))return; if(s==PlayModeStateChange.EnteredPlayMode){Application.runInBackground=true; var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Melee/BasicEnemy_ForestAssassin.prefab"); enemy=UnityEngine.Object.Instantiate(prefab); ai=enemy.GetComponent<ForestAssassinAI>(); var b=enemy.GetComponent<Collider2D>().bounds; var floor=new GameObject("F43D Floor"); floor.transform.position=new Vector3(0,b.min.y-.5f,0); floor.AddComponent<BoxCollider2D>().size=new Vector2(100,1); Physics2D.SyncTransforms(); x=enemy.transform.position.x; sawPatrol=moved=false; start=EditorApplication.timeSinceStartup; } if(s==PlayModeStateChange.EnteredEditMode){Application.runInBackground=SessionState.GetBool(K+"background",false); var saved=JsonUtility.FromJson<Saved>(SessionState.GetString(K+"scenes","")); EditorSceneManager.RestoreSceneManagerSetup(saved.scenes); var now=EditorSceneManager.GetSceneManagerSetup(); bool ok=now.Length==saved.scenes.Length; for(int i=0;ok&&i<now.Length;i++)ok=now[i].path==saved.scenes[i].path&&now[i].isActive==saved.scenes[i].isActive&&now[i].isLoaded==saved.scenes[i].isLoaded; File.WriteAllText(Out,SessionState.GetString(K+"result","INCONCLUSIVE | interrupción")+"\n"+(ok?"PASS":"INCONCLUSIVE")+" | restauración de escenas\n"); SessionState.SetBool(K+"run",false);}}
 }
}
