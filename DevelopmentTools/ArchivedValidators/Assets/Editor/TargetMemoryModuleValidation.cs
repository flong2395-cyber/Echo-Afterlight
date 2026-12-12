using System;
using System.IO;
using System.Reflection;
using System.Text;
using EchoAfterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoAfterlight.EditorTools
{
    internal static class TargetMemoryValidationAccess
    {
        internal static object Read(Component ai, string name)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            if ((ai is BasicEnemyAI || ai is RangedEnemyAI) && (name == "lastKnownPlayerPosition" || name == "hasLastKnownPlayerPosition"))
            {
                var field = ai.GetType().GetField("targetMemory", flags) ?? throw new MissingFieldException("targetMemory");
                var memory = (TargetMemory)field.GetValue(ai);
                return name == "lastKnownPlayerPosition" ? (object)memory.Position : memory.HasPosition;
            }
            var original = ai.GetType().GetField(name, flags) ?? throw new MissingFieldException(name);
            return original.GetValue(ai);
        }
    }
    [InitializeOnLoad]
    public static class TargetMemoryModuleValidation
    {
        const string Request = "Logs/F41TargetMemory.request";
        const string Report = "Logs/F41TargetMemory.txt";
        static StringBuilder log;
        static bool failed;

        static TargetMemoryModuleValidation() { EditorApplication.update += Poll; }
        static void Poll()
        {
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            Run();
        }

        static void Check(string name, bool pass, string detail)
        {
            if (!pass) failed = true;
            log.AppendLine((pass ? "PASS" : "FAIL") + " | " + name + " | " + detail);
        }

        [MenuItem("Tools/Echo Afterlight/Enemy AI/Validate Target Memory Module")]
        public static void Run()
        {
            log = new StringBuilder("F4.1-A TARGET MEMORY | Unity " + Application.unityVersion + "\n");
            failed = false;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            Scene scene = default;
            try
            {
                var a = new TargetMemory(); var b = new TargetMemory();
                Check("estado inicial", !a.HasPosition && a.Position == Vector2.zero, "presente=" + a.HasPosition + "; posición=" + a.Position);
                var first = new Vector2(3.25f, 1.5f); var second = new Vector2(8f, 2f);
                a.Remember(first);
                Check("escritura", a.HasPosition, "presente=" + a.HasPosition);
                Check("lectura", a.Position == first, "posición=" + a.Position);
                Check("retención", a.HasPosition && a.Position == first, "posición=" + a.Position);
                a.Remember(second);
                Check("actualización consecutiva", a.HasPosition && a.Position == second, "posición=" + a.Position);
                Check("instancias independientes", !b.HasPosition && b.Position == Vector2.zero, "segunda=" + b.Position + "; presente=" + b.HasPosition);
                b.Remember(first); a.Clear();
                Check("limpieza", !a.HasPosition && a.Position == Vector2.zero, "presente=" + a.HasPosition + "; posición=" + a.Position);
                Check("aislamiento al limpiar", b.HasPosition && b.Position == first, "segunda=" + b.Position + "; presente=" + b.HasPosition);
                a.Remember(Vector2.zero);
                Check("nueva escritura tras limpieza", a.HasPosition && a.Position == Vector2.zero, "cero es valor válido; presente=" + a.HasPosition);
                scene = EditorSceneManager.NewPreviewScene();
                Compare<BasicEnemyAI>(scene);
                Compare<RangedEnemyAI>(scene);
            }
            catch (Exception e) { failed = true; log.AppendLine("INCONCLUSIVE | excepción | " + e); }
            finally
            {
                if (scene.IsValid())
                {
                    var roots = scene.rootCount;
                    Check("limpieza de escena temporal", roots == 0, "raíces=" + roots);
                    EditorSceneManager.ClosePreviewScene(scene);
                }
                var now = EditorSceneManager.GetSceneManagerSetup(); bool same = setup.Length == now.Length;
                for (int i = 0; same && i < setup.Length; i++) same = setup[i].path == now[i].path && setup[i].isLoaded == now[i].isLoaded && setup[i].isActive == now[i].isActive;
                Check("restauración de escenas", same, "rutas, carga y escena activa");
                log.AppendLine((failed ? "INCONCLUSIVE" : "PASS") + " | resultado global | prueba aislada Editor; sin integración ni Play Mode");
                Directory.CreateDirectory("Logs"); File.WriteAllText(Report, log.ToString()); Debug.Log(log.ToString());
            }
        }

        static void Compare<T>(Scene scene) where T : Component
        {
            var owner = new GameObject("TargetMemory module comparison"); owner.SetActive(false);
            var target = new GameObject("TargetMemory module target");
            SceneManager.MoveGameObjectToScene(owner, scene); SceneManager.MoveGameObjectToScene(target, scene);
            try
            {
                owner.AddComponent<BoxCollider2D>(); var ai = owner.AddComponent<T>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(T);
                FieldInfo Field(string name) => type.GetField(name, flags) ?? throw new MissingFieldException(type.Name, name);
                void Call(string name) => (type.GetMethod(name, flags) ?? throw new MissingMethodException(type.Name, name)).Invoke(ai, null);
                bool Same(TargetMemory m) => m.HasPosition == (bool)TargetMemoryValidationAccess.Read(ai, "hasLastKnownPlayerPosition") && m.Position == (Vector2)TargetMemoryValidationAccess.Read(ai, "lastKnownPlayerPosition");
                var memory = new TargetMemory();
                Check(type.Name + " inicial", Same(memory), "bandera y posición");
                Field("target").SetValue(ai, target.transform);
                target.transform.position = new Vector3(3.25f, 1.5f, 0);
                var reference = type.GetMethod("GetTargetReferencePosition", flags) ?? throw new MissingMethodException(type.Name, "GetTargetReferencePosition");
                Check(type.Name + " fallback sin memoria", (Vector2)reference.Invoke(ai, null) == (Vector2)target.transform.position, "posición del objetivo");
                Call("UpdateLastKnownPlayerPosition"); memory.Remember(target.transform.position);
                Check(type.Name + " primera escritura", Same(memory), "posición=" + memory.Position);
                target.transform.position = new Vector3(8, 2, 0);
                Check(type.Name + " retención", Same(memory), "posición=" + memory.Position);
                Check(type.Name + " lectura con memoria", (Vector2)reference.Invoke(ai, null) == memory.Position, "posición recordada=" + memory.Position);
                Call("UpdateLastKnownPlayerPosition"); memory.Remember(target.transform.position);
                Check(type.Name + " actualización", Same(memory), "posición=" + memory.Position);
                Call("ClearLastKnownPlayerPosition"); memory.Clear();
                Check(type.Name + " limpieza", Same(memory), "posición=" + memory.Position + "; presente=" + memory.HasPosition);
                Check(type.Name + " fallback tras limpieza", (Vector2)reference.Invoke(ai, null) == (Vector2)target.transform.position, "posición del objetivo=" + target.transform.position);
                Call("UpdateLastKnownPlayerPosition"); memory.Remember(target.transform.position);
                Check(type.Name + " escritura posterior", Same(memory), "posición=" + memory.Position);
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); UnityEngine.Object.DestroyImmediate(target); }
        }
    }
}
