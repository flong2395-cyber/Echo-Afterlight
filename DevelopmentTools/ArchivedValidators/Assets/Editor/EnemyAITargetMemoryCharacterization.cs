using System;
using System.IO;
using System.Reflection;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoAfterlight.EditorTools
{
    [InitializeOnLoad]
    public static class EnemyAITargetMemoryCharacterization
    {
        const string Request = "Logs/EnemyAITargetMemory.request";
        const string Report = "Logs/EnemyAITargetMemory.txt";
        static EnemyAITargetMemoryCharacterization() { EditorApplication.update += Poll; }
        static void Poll() { if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return; File.Delete(Request); Run(); }
        [MenuItem("Tools/Echo Afterlight/Enemy AI/Characterize Target Memory")]
        public static void Run()
        {
            var log = "TARGET MEMORY | Unity " + Application.unityVersion + "\n";
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var scene = EditorSceneManager.NewPreviewScene();
            try { Test<BasicEnemyAI>(ref log, scene); Test<RangedEnemyAI>(ref log, scene); }
            catch (Exception e) { log += "INCONCLUSIVE | excepción | " + e + "\n"; }
            finally {
                EditorSceneManager.ClosePreviewScene(scene);
                var now = EditorSceneManager.GetSceneManagerSetup(); bool same = setup.Length == now.Length;
                for (int i=0; same && i<setup.Length; i++) same = setup[i].path == now[i].path && setup[i].isLoaded == now[i].isLoaded && setup[i].isActive == now[i].isActive;
                log += (same ? "PASS" : "FAIL") + " | restauración | rutas, carga y escena activa\n";
                log += "NOT_RUN | adquisición real, visión, ruido, pérdida y expiración en física, objetivo destruido y respawn | requieren Play Mode dirigido\n";
                Directory.CreateDirectory("Logs"); File.WriteAllText(Report, log); Debug.Log(log);
            }
        }
        static void Test<T>(ref string log, UnityEngine.SceneManagement.Scene scene) where T : Component
        {
            var owner = new GameObject("TargetMemory test"); owner.SetActive(false); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(owner, scene);
            var target = new GameObject("TargetMemory target"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(target, scene);
            owner.AddComponent<BoxCollider2D>();
            var ai = owner.AddComponent<T>(); if (ai == null) throw new Exception("No se pudo crear " + typeof(T).Name); var type = typeof(T); const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo Field(string n) => type.GetField(n, flags) ?? throw new Exception(type.Name + "." + n);
            void Call(string n) => (type.GetMethod(n, flags) ?? throw new Exception(type.Name + "." + n)).Invoke(ai, null);
            Field("target").SetValue(ai, target.transform); target.transform.position = new Vector3(3.25f, 1.5f, 0);
            Call("UpdateLastKnownPlayerPosition"); var first=(Vector2)TargetMemoryValidationAccess.Read(ai, "lastKnownPlayerPosition"); bool set=(bool)TargetMemoryValidationAccess.Read(ai, "hasLastKnownPlayerPosition");
            target.transform.position = new Vector3(8, 2, 0); var persisted=(Vector2)TargetMemoryValidationAccess.Read(ai, "lastKnownPlayerPosition");
            Call("UpdateLastKnownPlayerPosition"); var second=(Vector2)TargetMemoryValidationAccess.Read(ai, "lastKnownPlayerPosition");
            Call("ClearLastKnownPlayerPosition"); bool cleared=!(bool)TargetMemoryValidationAccess.Read(ai, "hasLastKnownPlayerPosition") && (Vector2)TargetMemoryValidationAccess.Read(ai, "lastKnownPlayerPosition")==Vector2.zero;
            bool ok=set && first==new Vector2(3.25f,1.5f) && persisted==first && second==new Vector2(8,2) && cleared;
            log += (ok ? "PASS" : "FAIL") + $" | {type.Name} copia/persistencia/actualización/limpieza | primera={first}, retenida={persisted}, segunda={second}, invalidada={cleared}\n";
            UnityEngine.Object.DestroyImmediate(owner); UnityEngine.Object.DestroyImmediate(target);
            log += (scene.rootCount == 0 ? "PASS" : "FAIL") + " | limpieza " + type.Name + " | raíces=" + scene.rootCount + "\n";
        }
    }
}
