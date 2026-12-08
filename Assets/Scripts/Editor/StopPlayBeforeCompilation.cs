using UnityEditor;
using UnityEditor.Compilation;

namespace MotionCommotion.Editor
{
    [InitializeOnLoad]
    internal static class StopPlayBeforeCompilation
    {
        static StopPlayBeforeCompilation() => CompilationPipeline.compilationStarted += StopPlaying;

        private static void StopPlaying(object context)
        {
            if (EditorApplication.isPlaying)
                EditorApplication.ExitPlaymode();
        }
    }
}
