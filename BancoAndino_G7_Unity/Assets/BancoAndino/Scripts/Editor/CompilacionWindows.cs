using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BancoAndino.EditorTools
{
    /// <summary>
    /// Compila un ejecutable de Windows para grabar el video de exposición con gameplay
    /// real (se abre con «-demo» para la partida automática; sin «-demo» es el juego normal).
    /// Batch: Unity.exe -batchmode -projectPath . -executeMethod BancoAndino.EditorTools.CompilacionWindows.CompilarBatch
    /// Salida: Builds/Windows/BancoAndino_Contrarreloj.exe (no forma parte de la entrega).
    /// </summary>
    public static class CompilacionWindows
    {
        public const string Salida = "Builds/Windows/BancoAndino_Contrarreloj.exe";

        public static void Compilar()
        {
            var escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(Salida));
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = true;   // la demo no se pausa si la ventana pierde el foco
            var informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = escenas,
                locationPathName = Salida,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });
            var r = informe.summary;
            Debug.Log($"[BancoAndino] Compilación Windows: {r.result} · {r.totalErrors} errores · {Path.GetFullPath(Salida)}");
            if (r.result != BuildResult.Succeeded) throw new BuildFailedException("La compilación de Windows falló: " + r.result);
        }

        public static void CompilarBatch()
        {
            try { Compilar(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("[BancoAndino] " + e.Message); EditorApplication.Exit(1); }
        }
    }
}
