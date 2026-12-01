using System;
using System.IO;
using System.Linq;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoAfterlight.EditorTools {
 [InitializeOnLoad] public static class EnemyAISpatialSceneInventory {
  const string Request="Logs/EnemyAISpatialScenes.request", Report="Logs/EnemyAISpatialScenes.txt";
  static EnemyAISpatialSceneInventory(){EditorApplication.update+=Poll;}
  static void Poll(){if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||!File.Exists(Request))return;File.Delete(Request);Run();}
  [MenuItem("Tools/Echo Afterlight/Enemy AI/Spatial Scene Inventory")]
  public static void Run(){var saved=EditorSceneManager.GetSceneManagerSetup();string report="SPATIAL SCENES | Unity "+Application.unityVersion+"\n";try{foreach(string path in new[]{"Assets/Scenes/Boot.unity","Assets/Scenes/GameplayPersistent.unity","Assets/Scenes/Prologue.unity","Assets/Scenes/Zone01_ImpactSite.unity","Assets/Settings/Scenes/URP2DSceneTemplate.unity"}){var scene=EditorSceneManager.OpenPreviewScene(path);try{var roots=scene.GetRootGameObjects();var cols=roots.SelectMany(r=>r.GetComponentsInChildren<Collider2D>(true)).Where(c=>c.enabled&&c.gameObject.activeInHierarchy).ToArray();var ens=roots.SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Where(x=>x!=null&&(x is BasicEnemyAI||x is BasicEnemyMeleeAI||x is RangedEnemyAI||x is ForestAssassinAI||x is ForestArcherAI||x is BlinkMeleeAI||x is BugCrawlerAI||x is FlyingEnemyAI||x is BurstTurretAI)).ToArray();report+=$"SCENE | {path} | enemigos={ens.Length}; collidersActivos={cols.Length}; triggers={cols.Count(c=>c.isTrigger)}\n";foreach(var e in ens){report+=$"ENEMY | {e.GetType().Name}; pos={e.transform.position}; activos={e.gameObject.activeInHierarchy}; propios={e.GetComponentsInChildren<Collider2D>(true).Length}\n";foreach(var c in cols.Where(c=>c.bounds.SqrDistance(e.transform.position)<=64f))report+=$"CANDIDATE | {c.name}; tipo={c.GetType().Name}; capa={c.gameObject.layer}; trigger={c.isTrigger}; propio={c.transform.IsChildOf(e.transform)}; centro={c.bounds.center}; tamaño={c.bounds.size}; distanciaAABB≤8, no hit\n";}}finally{EditorSceneManager.ClosePreviewScene(scene);}}}catch(Exception e){report+="INCONCLUSIVE | excepción | "+e+"\n";}var now=EditorSceneManager.GetSceneManagerSetup();bool same=now.Length==saved.Length;for(int i=0;same&&i<now.Length;i++)same=now[i].path==saved[i].path&&now[i].isLoaded==saved[i].isLoaded&&now[i].isActive==saved[i].isActive;report+=(same?"PASS":"INCONCLUSIVE")+" | restauración de escenas abiertas y activa\n";Directory.CreateDirectory("Logs");File.WriteAllText(Report,report);Debug.Log(report);}
 }
}
