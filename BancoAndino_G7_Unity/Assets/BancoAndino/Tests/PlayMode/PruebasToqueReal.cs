using System.Collections;
using System.Collections.Generic;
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
    /// Recorre la historia completa como lo haría un jugador: orienta la cámara,
    /// proyecta cada punto del suelo y cada objeto a la pantalla y llama a
    /// CameraController.Tocar (el mismo camino que un clic o un toque real).
    /// Detecta objetos tapados por otros colliders, demasiado lejos del punto
    /// de navegación o puntos del suelo que no se pueden tocar.
    /// </summary>
    public class PruebasToqueReal
    {
        const string Exploracion = "Assets/BancoAndino/Escenas/Banco_Exploracion3D.unity";

        readonly List<string> _problemas = new List<string>();

        [SetUp]
        public void Preparar()
        {
            GameManager.ReiniciarEnMemoria();
            GameManager.Progreso.tutorialVisto = true;
            GameManager.Progreso.introVista = true;
            Time.timeScale = 1f;
            _problemas.Clear();
        }

        static HotspotNavigation Nav => HotspotNavigation.Instancia;
        static UIManager UI => UIManager.Instancia;
        static CameraController Cam => CameraController.Instancia;

        static IEnumerator Cargar()
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Exploracion, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(Exploracion));
#endif
            for (int i = 0; i < 4; i++) yield return null;
        }

        /// <summary>Gira la cámara hasta mirar un punto y espera a que se estabilice.</summary>
        static IEnumerator MirarA(Vector3 punto)
        {
            var dir = punto - Cam.transform.position;
            float yaw = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)).eulerAngles.y;
            float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
            Cam.Girar(Mathf.DeltaAngle(Cam.Yaw, yaw), pitch - Cam.Pitch);
            float limite = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < limite && Quaternion.Angle(Cam.transform.rotation, Quaternion.Euler(Cam.Pitch, Cam.Yaw, 0)) > 0.3f) yield return null;
            yield return null;
        }

        string QueTapa(Vector3 punto)
        {
            var pantalla = Cam.Camara.WorldToScreenPoint(punto);
            var ray = Cam.Camara.ScreenPointToRay(pantalla);
            return Physics.Raycast(ray, out var hit, 60f, Capas.MascaraToque, QueryTriggerInteraction.Collide) ? hit.collider.name : "nada";
        }

        static bool AlgoAbierto => UI.HayModal || DialogueManager.Instancia.Activo;

        /// <summary>Camina hasta un nodo tocando cada punto intermedio en pantalla.</summary>
        IEnumerator IrA(string id)
        {
            var destino = Nav.Buscar(id);
            Assert.IsNotNull(destino, "No existe el nodo " + id);
            int guarda = 0;
            while (Nav.Actual != destino && guarda++ < 12)
            {
                var ruta = Nav.Ruta(Nav.Actual, destino);
                if (ruta == null || ruta.Count < 2) { _problemas.Add($"Sin ruta desbloqueada de {Nav.Actual.id} a {id} (capítulo {GameManager.Progreso.capituloActual})"); yield break; }
                var sig = ruta[1];
                var col = sig.zonaToque;
                Vector3 punto = col != null ? col.bounds.center : sig.transform.position;
                yield return MirarA(punto);
                var pantalla = Cam.Camara.WorldToScreenPoint(punto);
                bool ok = pantalla.z > 0 && Cam.Tocar(pantalla);
                if (!ok)
                {
                    _problemas.Add($"No se puede tocar el punto «{sig.id}» desde «{Nav.Actual.id}»: el rayo choca con «{QueTapa(punto)}»");
                    Nav.MoverA(sig);
                }
                float limite = Time.realtimeSinceStartup + 6f;
                while (Nav.EnTransicion && Time.realtimeSinceStartup < limite) yield return null;
                yield return null;
            }
        }

        /// <summary>Toca un objeto en pantalla; si falla, lo anota y fuerza la interacción para seguir.</summary>
        IEnumerator TocarObjeto(InteractableObject o)
        {
            var col = o.GetComponent<Collider>();
            Vector3 punto = col.bounds.center;
            yield return MirarA(punto);
            var pantalla = Cam.Camara.WorldToScreenPoint(punto);
            float dist = Vector3.Distance(Nav.Actual.PosicionOjos(Nav.alturaOjos), o.Centro);
            bool ok = pantalla.z > 0 && Cam.Tocar(pantalla);
            yield return null;
            if (!ok || !AlgoAbierto)
            {
                _problemas.Add($"No se puede tocar «{o.id}» desde «{Nav.Actual.id}» (dist {dist:0.0} m / máx {o.distanciaMaxima}): el rayo choca con «{QueTapa(punto)}»");
                if (!AlgoAbierto) { o.Interactuar(); yield return null; }
            }
        }

        IEnumerator Resolver(InteractableObject o)
        {
            for (int i = 0; i < 3; i++) yield return null;
            if (DialogueManager.Instancia.Activo) DialogueManager.Instancia.Saltar();
            if (UI.InspeccionAbierta) UI.CerrarInspeccion();
            while (UI.AtaqueAbierto)
            {
                if (UI.FaseAtaqueActual >= CadenaAtaque.Fases.Count) { UI.TerminarAtaque(); break; }
                UI.ElegirControl(CadenaAtaque.Fases[UI.FaseAtaqueActual].correcto);
                UI.SiguienteFase();
            }
            if (UI.DecisionAbierta)
            {
                var d = SesionIncidente.Escenario.dias[o.dia];
                UI.SeleccionarOpcion(0, d.acciones.FindIndex(x => x.correcta));
                UI.SeleccionarOpcion(1, d.responsables.FindIndex(x => x.correcta));
                UI.SeleccionarOpcion(2, d.plazos.FindIndex(x => x.correcta));
                UI.ConfirmarDecision();
                yield return null;
                UI.TerminarDecision();
            }
            if (UI.MinijuegoAbierto)
            {
                var mj = Guion.Minijuegos[o.contenidoId];
                for (int i = 0; i < mj.responsables.Count; i++) UI.AsignarResponsable(i, mj.responsableCorrecto[i]);
                if (mj.responsables.Count > 0) UI.ComprobarAsignacion();
                for (int i = 0; i < mj.ordenCorrecto.Count; i++) UI.ColocarTarjeta(i);
                UI.TerminarMinijuego();
            }
            yield return null;
            if (DialogueManager.Instancia.Activo) DialogueManager.Instancia.Saltar();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Historia_ConToquesReales_SinBloqueos()
        {
            yield return Cargar();
            for (int c = 0; c <= 4; c++)
            {
                float esperar = Time.realtimeSinceStartup + 12f;
                while ((GameManager.Progreso.capituloActual != c || Nav.EnTransicion) && Time.realtimeSinceStartup < esperar) yield return null;
                Assert.AreEqual(c, GameManager.Progreso.capituloActual, "No se avanzó al capítulo " + c + ". Problemas: " + string.Join(" | ", _problemas));
                yield return new WaitForSecondsRealtime(1f);
                var cap = Guion.Capitulo(c);
                // Los opcionales primero: al cumplir el último obligatorio el capítulo avanza solo.
                foreach (var obj in cap.objetivos.Where(x => x.opcional).Concat(cap.objetivos.Where(x => !x.opcional)))
                {
                    if (GameManager.Progreso.capituloActual != c) break;    // el capítulo ya terminó (los opcionales se quedan)
                    if (StoryManager.Instancia.Completado(obj.id)) continue;
                    yield return IrA(obj.nodo);
                    if (obj.id.StartsWith("ir_")) continue;
                    var o = InteractableObject.Todos.FirstOrDefault(x => x.objetivoId == obj.id && x.Disponible);
                    if (o == null) { _problemas.Add($"No hay objeto disponible para el objetivo «{obj.id}» en el capítulo {c}"); continue; }
                    yield return TocarObjeto(o);
                    yield return Resolver(o);
                    if (!StoryManager.Instancia.Completado(obj.id)) _problemas.Add($"El objetivo «{obj.id}» no se completó tras interactuar con «{o.id}»");
                }
            }
            yield return null;
            Assert.IsTrue(GameManager.Progreso.juegoTerminado, "La partida no terminó. Problemas: " + string.Join(" | ", _problemas));
            Assert.IsEmpty(_problemas, "Bloqueos con toques reales:\n" + string.Join("\n", _problemas));
        }
    }
}
