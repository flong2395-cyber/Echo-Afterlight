using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace EchoAfterlight.EditorTools
{
    [InitializeOnLoad]
    public static class EnemyAICompilationRequest
    {
        private const string PendingKey = "EchoAfterlight.EnemyAI.Compilation.Pending";
        private const string ErrorsKey = "EchoAfterlight.EnemyAI.Compilation.Errors";
        private const string WarningsKey = "EchoAfterlight.EnemyAI.Compilation.Warnings";

        static EnemyAICompilationRequest()
        {
            CompilationPipeline.compilationStarted += OnStarted;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyFinished;
            CompilationPipeline.compilationFinished += OnFinished;
        }

        [MenuItem("Tools/Echo Afterlight/Enemy AI/Request Script Compilation")]
        public static void Request()
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("ENEMY_AI_COMPILATION: Request rejected; Unity is compiling or entering Play Mode.");
                return;
            }

            SessionState.SetInt(ErrorsKey, 0);
            SessionState.SetInt(WarningsKey, 0);
            SessionState.SetBool(PendingKey, true);
            Debug.Log("ENEMY_AI_COMPILATION: Request submitted.");
            CompilationPipeline.RequestScriptCompilation(RequestScriptCompilationOptions.CleanBuildCache);
        }

        private static void OnStarted(object context)
        {
            if (SessionState.GetBool(PendingKey, false))
                Debug.Log("ENEMY_AI_COMPILATION: Started.");
        }

        private static void OnAssemblyFinished(string assemblyPath, CompilerMessage[] messages)
        {
            if (!SessionState.GetBool(PendingKey, false)) return;
            int errors = SessionState.GetInt(ErrorsKey, 0);
            int warnings = SessionState.GetInt(WarningsKey, 0);
            foreach (CompilerMessage message in messages)
            {
                if (message.type == CompilerMessageType.Error) errors++;
                else if (message.type == CompilerMessageType.Warning) warnings++;
                else continue;
                Debug.Log($"ENEMY_AI_COMPILATION: {message.type} {message.file}({message.line},{message.column}): {message.message}");
            }
            SessionState.SetInt(ErrorsKey, errors);
            SessionState.SetInt(WarningsKey, warnings);
            Debug.Log($"ENEMY_AI_COMPILATION: Assembly finished: {assemblyPath}; diagnostics={messages.Length}.");
        }

        private static void OnFinished(object context)
        {
            if (!SessionState.GetBool(PendingKey, false)) return;
            int errors = SessionState.GetInt(ErrorsKey, 0);
            int warnings = SessionState.GetInt(WarningsKey, 0);
            SessionState.SetBool(PendingKey, false);
            Debug.Log($"ENEMY_AI_COMPILATION: Finished. Errors={errors}; Warnings={warnings}.");
        }
    }
}
