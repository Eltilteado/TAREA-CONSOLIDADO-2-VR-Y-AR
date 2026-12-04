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
    /// Compila el APK de Android (no AAB). Requiere el módulo «Android Build Support»
    /// (con OpenJDK y Android SDK & NDK Tools) instalado en Unity 6000.3.23f1.
    /// Menú: Banco Andino > 3. Compilar APK Android.
    /// Batch: Unity.exe -batchmode -projectPath . -buildTarget Android
    ///        -executeMethod BancoAndino.EditorTools.CompilacionAndroid.CompilarBatch -logFile build_android.log
    /// Salida: Builds/Android/BancoAndino_Contrarreloj.apk (junto a Assets/).
    /// </summary>
    public static class CompilacionAndroid
    {
        public const string Salida = "Builds/Android/BancoAndino_Contrarreloj.apk";

        public static bool ModuloAndroidInstalado()
        {
            var ruta = BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None, false);
            return !string.IsNullOrEmpty(ruta) && Directory.Exists(ruta);
        }

        [MenuItem("Banco Andino/3. Compilar APK Android", priority = 3)]
        public static void Compilar()
        {
            if (!ModuloAndroidInstalado())
                throw new BuildFailedException("Falta el módulo Android Build Support para Unity " + Application.unityVersion +
                    ". Instálalo en Unity Hub → Installs → (engranaje) → Add modules → Android Build Support + OpenJDK + Android SDK & NDK Tools.");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            EditorUserBuildSettings.buildAppBundle = false;   // APK, no AAB
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;

            var escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(Salida));
            var opciones = new BuildPlayerOptions
            {
                scenes = escenas,
                locationPathName = Salida,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var informe = BuildPipeline.BuildPlayer(opciones);
            var r = informe.summary;
            Debug.Log($"[BancoAndino] Compilación Android: {r.result} · {r.totalErrors} errores · {r.totalWarnings} avisos · {r.totalSize / (1024f * 1024f):0.0} MB · {Path.GetFullPath(Salida)}");
            if (r.result != BuildResult.Succeeded) throw new BuildFailedException("La compilación del APK falló: " + r.result);
        }

        public static void CompilarBatch()
        {
            try { Compilar(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("[BancoAndino] " + e.Message); EditorApplication.Exit(1); }
        }
    }
}
