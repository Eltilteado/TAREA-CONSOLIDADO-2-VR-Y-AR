using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Partida de demostración para grabar el video de exposición con gameplay real.
    /// Solo se activa si el ejecutable se abre con «-demo» (no afecta al juego normal).
    /// Juega en tiempo real usando los mismos caminos que un jugador: botones de la
    /// interfaz, toques en pantalla (CameraController.Tocar), giros de cámara y gestos.
    /// Escribe un registro de eventos y de las líneas del narrador con su hora
    /// («-demolog ruta») y exporta la música generada («-demomusica ruta.wav»)
    /// para montar el audio del video.
    /// </summary>
    public class DemoAutomatica : MonoBehaviour
    {
        static string _log, _musica;
        float _t0;
        readonly StringBuilder _sb = new StringBuilder();
        string _vozPrevia;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Arrancar()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("-demo")) return;
            string Valor(string k) { int i = Array.IndexOf(args, k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            _log = Valor("-demolog") ?? Path.Combine(Application.persistentDataPath, "demo_eventos.txt");
            _musica = Valor("-demomusica");
            var go = new GameObject("DemoAutomatica");
            DontDestroyOnLoad(go);
            go.AddComponent<DemoAutomatica>();
        }

        void Evento(string e)
        {
            _sb.AppendLine($"{Time.realtimeSinceStartup - _t0:0.000}\t{e}");
            try { File.WriteAllText(_log, _sb.ToString()); } catch { }
        }

        void Update()
        {
            var v = Narrador.Actual;
            if (v != _vozPrevia) { if (v != null) Evento("voz\t" + v); _vozPrevia = v; }
        }

        static IEnumerator S(float s) { yield return new WaitForSecondsRealtime(s); }

        static Button BotonPorTexto(string inicio) =>
            FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.isActiveAndEnabled && b.GetComponentInChildren<Text>() is Text t && t.text.StartsWith(inicio));

        static Button BotonPorNombre(string nombre) =>
            FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.isActiveAndEnabled && b.name == nombre);

        static IEnumerator Pulsar(Button b, float despues = 0.6f)
        {
            if (b == null) yield break;
            b.onClick.Invoke();
            yield return S(despues);
        }

        static CameraController Cam => CameraController.Instancia;
        static HotspotNavigation Nav => HotspotNavigation.Instancia;
        static UIManager UI => UIManager.Instancia;

        /// <summary>Gira la cámara suavemente hasta mirar un punto (como un arrastre lento).</summary>
        static IEnumerator Mirar(Vector3 punto, float dur = 0.9f)
        {
            var dir = punto - Cam.transform.position;
            float yaw = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)).eulerAngles.y;
            float pitch = Mathf.Clamp(-Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg, -40f, 40f);
            float dy = Mathf.DeltaAngle(Cam.Yaw, yaw), dp = pitch - Cam.Pitch;
            int pasos = Mathf.Max(1, Mathf.RoundToInt(dur * 30));
            for (int i = 0; i < pasos; i++) { Cam.Girar(dy / pasos, dp / pasos); yield return S(dur / pasos); }
            yield return S(0.35f);
        }

        static IEnumerator EsperarModalLibre(float max = 15f)
        {
            float lim = Time.realtimeSinceStartup + max;
            while ((UI.HayModal || Nav.EnTransicion) && Time.realtimeSinceStartup < lim) yield return null;
        }

        IEnumerator Ir(string id)
        {
            var destino = Nav.Buscar(id);
            int g = 0;
            while (Nav.Actual != destino && g++ < 10)
            {
                var ruta = Nav.Ruta(Nav.Actual, destino);
                if (ruta == null || ruta.Count < 2) yield break;
                var sig = ruta[1];
                var p = sig.zonaToque != null ? sig.zonaToque.bounds.center : sig.transform.position;
                yield return Mirar(p, 0.7f);
                var pant = Cam.Camara.WorldToScreenPoint(p);
                if (!Cam.Tocar(pant)) Nav.MoverA(sig);
                float lim = Time.realtimeSinceStartup + 6f;
                while (Nav.EnTransicion && Time.realtimeSinceStartup < lim) yield return null;
                yield return S(0.5f);
            }
        }

        IEnumerator Tocar(string id, float pausa = 0.4f)
        {
            var o = InteractableObject.Todos.FirstOrDefault(x => x.id == id && x.Disponible);
            if (o == null) { Evento("falta\t" + id); yield break; }
            var c = o.GetComponent<Collider>().bounds.center;
            yield return Mirar(c, 0.8f);
            yield return S(pausa);
            Evento("toque\t" + id);
            if (!Cam.Tocar(Cam.Camara.WorldToScreenPoint(c))) o.Interactuar();
            yield return S(0.3f);
        }

        IEnumerator Dialogo(float porLinea = 3.2f)
        {
            bool pregunto = false;
            while (DialogueManager.Instancia != null && DialogueManager.Instancia.Activo)
            {
                yield return S(porLinea);
                var opcion = BotonPorNombre("Opcion_0");
                if (opcion != null && !pregunto) { pregunto = true; yield return Pulsar(opcion, porLinea); yield return Pulsar(BotonPorNombre("Continuar"), porLinea); continue; }
                yield return Pulsar(BotonPorNombre("Continuar"), 0.2f);
            }
            yield return S(0.8f);
        }

        IEnumerator Inspeccionar(float tiempo = 3.5f, bool orbitar = false)
        {
            yield return S(1.2f);
            if (orbitar)
            {
                for (int i = 0; i < 45; i++) { Cam.SimularGesto(new Vector2(800, 500), new Vector2(812, 501), 0.05f); yield return S(1f / 30f); }
                for (int i = 0; i < 4; i++) { Cam.ZoomInspeccion(0.12f); yield return S(0.25f); }
            }
            yield return S(tiempo);
            UI.CerrarInspeccion();
            yield return S(0.8f);
        }

        IEnumerator Decidir(int dia, bool correcta = true)
        {
            yield return S(1.8f);
            var d = SesionIncidente.Escenario.dias[dia];
            UI.SeleccionarOpcion(0, d.acciones.FindIndex(o => o.correcta == correcta)); yield return S(1.1f);
            UI.SeleccionarOpcion(1, d.responsables.FindIndex(o => o.correcta)); yield return S(1.1f);
            UI.SeleccionarOpcion(2, d.plazos.FindIndex(o => o.correcta)); yield return S(1.1f);
            Evento("decision\t" + dia);
            UI.ConfirmarDecision();
            yield return S(7.8f);
            UI.TerminarDecision();
            yield return S(1f);
        }

        /// <summary>Recorre las siete fases; falla una a propósito para mostrar la respuesta.</summary>
        IEnumerator ModoAtaque()
        {
            if (!UI.AtaqueAbierto) { Evento("falta\tataque"); yield break; }
            Evento("ataque");
            yield return S(9f);
            for (int i = 0; i < CadenaAtaque.Fases.Count; i++)
            {
                int ok = CadenaAtaque.Fases[i].correcto;
                Evento("fase\t" + i);
                yield return S(2.5f);
                UI.ElegirControl(i == 1 ? (ok + 1) % 3 : ok);
                yield return S(5.0f);
                UI.SiguienteFase();
            }
            Evento("ataque_fin");
            yield return S(9f);
            UI.TerminarAtaque();
            yield return S(0.5f);
        }

        IEnumerator EsperarCapitulo(int c)
        {
            float lim = Time.realtimeSinceStartup + 15f;
            while (GameManager.Progreso.capituloActual != c && Time.realtimeSinceStartup < lim) yield return null;
            while (Nav.EnTransicion) yield return null;
            Evento("capitulo\t" + c);
            yield return S(5.5f);   // tarjeta de título y presentación narrada del día
        }

        void ExportarMusica()
        {
            var clip = AudioManager.ClipMusica;
            if (clip == null || string.IsNullOrEmpty(_musica)) return;
            var datos = new float[clip.samples * clip.channels];
            clip.GetData(datos, 0);
            using (var f = new BinaryWriter(File.Create(_musica)))
            {
                int bytes = datos.Length * 2;
                f.Write(Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + bytes); f.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                f.Write(16); f.Write((short)1); f.Write((short)clip.channels); f.Write(clip.frequency);
                f.Write(clip.frequency * clip.channels * 2); f.Write((short)(clip.channels * 2)); f.Write((short)16);
                f.Write(Encoding.ASCII.GetBytes("data")); f.Write(bytes);
                foreach (var x in datos) f.Write((short)Mathf.Clamp(Mathf.RoundToInt(x * 32767f), -32768, 32767));
            }
        }

        IEnumerator Start()
        {
            _t0 = Time.realtimeSinceStartup;
            Evento("inicio	" + DateTime.Now.ToString("HH:mm:ss.fff"));
            GameManager.BorrarProgresoGuardado();
            Ajustes.GuiaNarrada = true;
            Ajustes.SubtitulosNarracion = true;
            yield return S(0.5f);
            ExportarMusica();
            if (SceneManager.GetActiveScene().name != GameManager.EscenaMenu) { GameManager.CargarEscena(GameManager.EscenaMenu); yield return S(1f); }
            Evento("menu");
            yield return S(4f);
            yield return Pulsar(BotonPorTexto("Jugar"), 1f);

            // Cinemática completa (en el montaje se recorta)
            float carga = Time.realtimeSinceStartup + 20f;
            while ((CinematicaIntro.Instancia == null || !CinematicaIntro.Instancia.Reproduciendo) && Time.realtimeSinceStartup < carga) yield return null;
            Evento("cinematica");
            while (CinematicaIntro.Instancia != null && CinematicaIntro.Instancia.Reproduciendo) yield return null;
            Evento("tutorial");

            // Tutorial narrado: mirar → mover → hablar → inspeccionar
            var guia = GuiaNarrada.Instancia;
            float lim = Time.realtimeSinceStartup + 6f;
            while (guia.PasoTutorial != GuiaNarrada.Paso.Mirar && Time.realtimeSinceStartup < lim) yield return null;
            yield return S(4.5f);
            Evento("arrastre");
            for (int i = 0; i < 70; i++) { Cam.SimularGesto(new Vector2(900, 540), new Vector2(888, 541), 0.05f); yield return S(1f / 30f); }
            for (int i = 0; i < 70; i++) { Cam.SimularGesto(new Vector2(900, 540), new Vector2(912, 539), 0.05f); yield return S(1f / 30f); }
            yield return S(4.5f);
            Evento("hotspot");
            yield return Ir("recepcion");
            yield return S(4.5f);
            yield return Tocar("npc_carmen");
            yield return Dialogo();
            yield return S(3.5f);
            yield return Tocar("expediente");
            yield return Inspeccionar(5f, true);
            yield return ModoAtaque();
            yield return S(4f);
            yield return Ir("pasillo_sur");
            yield return Ir("ops_escritorios");

            // Capítulo 1 · viernes
            yield return EsperarCapitulo(1);
            yield return Tocar("npc_hugo");
            yield return Dialogo(2.8f);
            yield return S(1.5f);
            yield return Ir("ops_impresora");
            yield return Tocar("impresora");
            yield return Inspeccionar(3f, true);
            yield return Tocar("registro");
            yield return Inspeccionar(2.5f);
            yield return Ir("ops_escritorios");
            yield return Tocar("formulario");
            yield return Decidir(0);

            // Capítulo 2 · sábado
            yield return EsperarCapitulo(2);
            yield return Ir("mon_entrada");
            yield return Ir("mon_terminal");
            yield return Tocar("terminal_swift");
            yield return Inspeccionar(3f);
            yield return Tocar("npc_raul");
            yield return Dialogo(2.6f);
            yield return Tocar("carpeta");
            yield return Inspeccionar(2.2f);
            yield return Ir("mon_entrada");
            yield return Tocar("panel_responsables");
            yield return S(2f);
            Evento("minijuego");
            UI.ColocarTarjeta(2); yield return S(2.2f);   // un error a propósito: muestra la retroalimentación
            for (int i = 0; i < 4; i++) { UI.ColocarTarjeta(i); yield return S(1.1f); }
            yield return S(2.5f);
            UI.TerminarMinijuego();
            yield return S(1f);
            yield return Ir("mon_terminal");
            yield return Tocar("consola_incidentes");
            yield return Decidir(1);

            // Capítulo 3 · lunes
            yield return EsperarCapitulo(3);
            yield return Ir("crisis_entrada");
            yield return Tocar("npc_andres");
            yield return Dialogo(2.6f);
            yield return Ir("crisis_mesa");
            yield return Tocar("solicitud"); yield return Inspeccionar(2f);
            yield return Tocar("calendario"); yield return Inspeccionar(2.5f);
            yield return Tocar("telefono"); yield return Inspeccionar(2f);
            yield return Ir("crisis_entrada");
            yield return Tocar("pizarra");
            yield return S(1.5f);
            var mj = Guion.Minijuegos["asignacion"];
            for (int i = 0; i < mj.ordenCorrecto.Count; i++) { UI.AsignarResponsable(i, mj.responsableCorrecto[i]); yield return S(0.7f); }
            UI.ComprobarAsignacion(); yield return S(2f);
            for (int i = 0; i < 4; i++) { UI.ColocarTarjeta(i); yield return S(0.8f); }
            yield return S(2f);
            UI.TerminarMinijuego();
            yield return S(1f);
            yield return Ir("crisis_mesa");
            yield return Tocar("laptop_escalamiento");
            yield return Decidir(2);

            // Capítulo 4 · martes
            yield return EsperarCapitulo(4);
            yield return Ir("mon_terminal");
            yield return Tocar("reloj"); yield return Inspeccionar(2.5f);
            yield return Tocar("orden"); yield return Inspeccionar(2f);
            yield return Tocar("monitor_recepcion");
            yield return Decidir(3);
            yield return Ir("mon_entrada");
            yield return S(2f);
            yield return Tocar("muro_cronologia");
            Evento("resultados");
            yield return S(14f);
            Evento("marco");
            var scroll = FindObjectsByType<ScrollRect>(FindObjectsSortMode.None).FirstOrDefault(s => s.isActiveAndEnabled && s.GetComponentsInParent<Transform>().Any(t => t.name == "Panel_Resultados"));
            if (scroll != null) for (int i = 0; i <= 240; i++) { scroll.verticalNormalizedPosition = 1f - i / 240f; yield return S(1f / 30f); }
            yield return S(3f);

            // AR dentro de la historia (modo simulado sin Vuforia)
            UI.CerrarResultados();
            yield return S(1f);
            Evento("ar");
            GameManager.CargarEscena(GameManager.EscenaAR);
            float cargaAR = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != GameManager.EscenaAR && Time.realtimeSinceStartup < cargaAR) yield return null;
            yield return S(3f);
            var viernes = DayTarget.Activos.FirstOrDefault(t => t.indiceDia == 0 && t.GetComponentInParent<ARTargetBinder>() != null);
            if (viernes != null) viernes.SetRastreado(true);
            yield return S(7f);
            Evento("fin");
            yield return S(1f);
            Application.Quit();
        }
    }
}
