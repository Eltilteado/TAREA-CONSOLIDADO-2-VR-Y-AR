using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace BancoAndino.Tests
{
    /// <summary>
    /// Genera capturas de control en modo Play (carpeta Capturas/ junto al proyecto):
    /// cada módulo en Ataque y en Defensa con el plan correcto, con el panel de
    /// evidencia abierto. La interfaz se dibuja en la captura pasando el lienzo
    /// a Screen Space - Camera solo durante la foto.
    /// </summary>
    public class CapturasControl
    {
        const string Preview = "Assets/BancoAndino/Escenas/Mapa_BancoAndino_Preview.unity";
        const int W = 1600, H = 900;

        static string Carpeta => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Capturas"));

        [UnityTest, Category("Capturas")]
        public IEnumerator Capturas_VistasDeControl()
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Preview, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            Directory.CreateDirectory(Carpeta);
            var pc = Object.FindAnyObjectByType<PreviewController>();
            var cam = Camera.main;
            var lienzo = IncidentDirector.Lienzo;

            for (int modo = 0; modo < 2; modo++)
            {
                SesionIncidente.Reiniciar();
                SesionIncidente.SetModo(modo == 0 ? ModoJuego.Ataque : ModoJuego.Defensa);
                if (modo == 1)
                    for (int i = 0; i < 4; i++)
                    {
                        var d = SesionIncidente.Escenario.dias[i];
                        SesionIncidente.Decidir(i, d.acciones.FindIndex(o => o.correcta), d.responsables.FindIndex(o => o.correcta), d.plazos.FindIndex(o => o.correcta));
                    }
                string sufijo = modo == 0 ? "Ataque" : "Defensa_PlanCorrecto";
                for (int i = 0; i < 4; i++)
                {
                    pc.Seleccionar(i, true);
                    yield return new WaitForSeconds(1.2f);
                    yield return Foto(cam, lienzo, $"Modulo_{i + 1}_{SesionIncidente.Escenario.dias[i].id}_{sufijo}.png");
                    ActionPicker.Instancia.Abrir(i);
                    yield return new WaitForSeconds(0.3f);
                    yield return Foto(cam, lienzo, $"Modulo_{i + 1}_{SesionIncidente.Escenario.dias[i].id}_{sufijo}_Evidencia.png");
                    ActionPicker.Instancia.Cerrar();
                }
                PlanBuilder.Instancia.Abrir();
                yield return new WaitForSeconds(0.3f);
                yield return Foto(cam, lienzo, $"Plan_{sufijo}.png");
                PlanBuilder.Instancia.Cerrar();
                pc.Seleccionar(-1, true);
                yield return new WaitForSeconds(1.2f);
                yield return Foto(cam, lienzo, $"Vista_General_{sufijo}.png");
            }
            Assert.IsTrue(Directory.GetFiles(Carpeta, "*.png").Length >= 20);
        }

        static IEnumerator Foto(Camera cam, Canvas lienzo, string nombre)
        {
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var modoOriginal = lienzo.renderMode;
            lienzo.renderMode = RenderMode.ScreenSpaceCamera;
            lienzo.worldCamera = cam;
            lienzo.planeDistance = cam.nearClipPlane + 0.01f;
            cam.targetTexture = rt;
            for (int i = 0; i < 3; i++)
            {
                yield return null;   // WaitForEndOfFrame no se ejecuta en modo batch
                cam.Render();
            }
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Carpeta, nombre), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            lienzo.renderMode = modoOriginal;
            Object.Destroy(rt);
            Object.Destroy(tex);
        }
    }
}
