using UnityEditor;
using UnityEditor.SceneManagement;

namespace BancoAndino.EditorTools
{
    /// <summary>
    /// Para el video de exposición: abre la escena MainMenu en el editor, entra en
    /// modo Play, lo mantiene unos segundos y cierra Unity. La fase se guarda en
    /// SessionState porque entrar en Play recarga el dominio de scripts.
    /// Uso (con interfaz, sin -batchmode):
    /// Unity.exe -projectPath . -executeMethod BancoAndino.EditorTools.DemoEditor.AbrirYJugar
    /// </summary>
    [InitializeOnLoad]
    public static class DemoEditor
    {
        const string KFase = "BA_DemoEditor_Fase", KT = "BA_DemoEditor_T";

        static DemoEditor()
        {
            if (SessionState.GetInt(KFase, 0) > 0) EditorApplication.update += Paso;
        }

        public static void AbrirYJugar()
        {
            EditorSceneManager.OpenScene(BancoExploracionBuilder.EscenaMenu);
            Fase(1);
            EditorApplication.update -= Paso;
            EditorApplication.update += Paso;
        }

        static void Fase(int f)
        {
            SessionState.SetInt(KFase, f);
            SessionState.SetFloat(KT, (float)EditorApplication.timeSinceStartup);
        }

        static void Paso()
        {
            int f = SessionState.GetInt(KFase, 0);
            double dt = EditorApplication.timeSinceStartup - SessionState.GetFloat(KT, 0f);
            if (f == 1 && dt > 5) { Fase(2); EditorApplication.EnterPlaymode(); }
            else if (f == 2 && EditorApplication.isPlaying && dt > 18) { Fase(3); EditorApplication.ExitPlaymode(); }
            else if (f == 3 && !EditorApplication.isPlaying && dt > 3) { Fase(0); EditorApplication.update -= Paso; EditorApplication.Exit(0); }
        }
    }
}
