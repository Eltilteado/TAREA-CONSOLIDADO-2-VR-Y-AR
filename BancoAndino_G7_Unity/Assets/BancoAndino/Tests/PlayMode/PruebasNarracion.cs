using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace BancoAndino.Tests
{
    /// <summary>
    /// Narrador, guía narrada, cinemática, cierre de paneles y AR dentro de la historia.
    /// </summary>
    public class PruebasNarracion
    {
        const string Exploracion = "Assets/BancoAndino/Escenas/Banco_Exploracion3D.unity";
        const string AR = "Assets/BancoAndino/Escenas/Respuesta_AR.unity";

        [SetUp]
        public void Preparar()
        {
            GameManager.ReiniciarEnMemoria();
            GameManager.Progreso.tutorialVisto = true;
            GameManager.Progreso.introVista = true;
            GameManager.Progreso.ataqueVisto = true;
            Time.timeScale = 1f;
            Narrador.Detener();
        }

        [TearDown]
        public void Limpiar() { Time.timeScale = 1f; Narrador.Detener(); }

        static IEnumerator Cargar(string ruta)
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ruta, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(ruta));
#endif
            for (int i = 0; i < 3; i++) yield return null;
        }

        static IEnumerator Esperar(System.Func<bool> condicion, float segundos)
        {
            float limite = Time.realtimeSinceStartup + segundos;
            while (!condicion() && Time.realtimeSinceStartup < limite) yield return null;
        }

        static InteractableObject Obj(string id) => InteractableObject.Todos.First(x => x.id == id);

        // ------------------------------------------------------------------
        [Test]
        public void Narracion_CadaObjetivoTieneVozYSubtitulosSincronizados()
        {
            foreach (var cap in Guion.Capitulos)
                foreach (var o in cap.objetivos.Where(x => !x.opcional))
                {
                    var id = GuiaNarrada.LineaPara(o.id);
                    Assert.IsNotNull(id, "Sin narración para el objetivo " + o.id);
                }
            foreach (var l in NarracionGuion.Lineas.Values)
            {
                var clip = Narrador.Clip(l.id);
                Assert.IsNotNull(clip, "Falta el audio Resources/Narracion/" + l.id);
                Assert.AreEqual(l.duracion, clip.length, 0.15f, "La duración del audio no coincide con el guion: " + l.id);
                Assert.IsNotEmpty(l.cues, "Sin subtítulos: " + l.id);
                float previo = -1f;
                foreach (var c in l.cues)
                {
                    Assert.GreaterOrEqual(c.inicio, previo - 0.01f, "Subtítulos desordenados: " + l.id);
                    Assert.LessOrEqual(c.fin, l.duracion + 0.05f, "Subtítulo fuera del audio: " + l.id);
                    Assert.LessOrEqual(c.texto.Length, 95, "Subtítulo demasiado largo para leer: " + l.id);
                    previo = c.fin;
                }
                Assert.AreEqual(l.texto.Replace(" ", ""), string.Concat(l.cues.Select(c => c.texto)).Replace(" ", ""), "Los subtítulos no cubren todo el texto: " + l.id);
            }
        }

        [UnityTest]
        public IEnumerator Cinematica_SeReproduceConNarracionYSePuedeOmitir()
        {
            GameManager.Progreso.introVista = false;
            yield return Cargar(Exploracion);
            yield return Esperar(() => CinematicaIntro.Instancia != null && CinematicaIntro.Instancia.Reproduciendo, 3f);
            var cine = CinematicaIntro.Instancia;
            Assert.IsTrue(cine.Reproduciendo, "La partida nueva empieza con la cinemática");
            Assert.IsFalse(CameraController.Instancia.enabled, "Durante la cinemática el jugador no mueve la cámara");
            Assert.IsFalse(UIManager.Instancia.HUDVisible, "El HUD se oculta durante la cinemática");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual("intro_1", Narrador.Actual, "La cinemática está narrada");
            Assert.IsNotEmpty(Narrador.SubtituloVisible, "Se ve el subtítulo de la narración");
            StringAssert.Contains(Narrador.SubtituloVisible, Narrador.Buscar("intro_1").texto, "El subtítulo corresponde a la línea que suena");
            Assert.Less(AudioManager.Instancia.FactorMusica, 0.6f, "La música baja mientras habla el narrador");
            var pos0 = Camera.main.transform.position;
            yield return new WaitForSecondsRealtime(1.0f);
            Assert.Greater(Vector3.Distance(pos0, Camera.main.transform.position), 0.05f, "La cámara se mueve suavemente en el plano");

            cine.Omitir();
            yield return Esperar(() => !cine.Reproduciendo, 4f);
            Assert.IsFalse(cine.Reproduciendo, "«Omitir» termina la cinemática");
            Assert.IsTrue(cine.Omitida);
            Assert.IsTrue(CameraController.Instancia.enabled, "El jugador recupera la cámara");
            Assert.IsTrue(UIManager.Instancia.HUDVisible);
            Assert.AreEqual("entrada", HotspotNavigation.Instancia.Actual.id, "Vuelve al punto inicial del prólogo");
            Assert.IsTrue(GameManager.Progreso.introVista);
            Assert.AreNotEqual("intro_1", Narrador.Actual, "Al omitir se corta la narración de la cinemática");
            Assert.AreEqual(0, GameManager.Progreso.capituloActual);
        }

        [UnityTest]
        public IEnumerator Tutorial_GuiaNarradaAvanzaSoloConLaAccionDelJugador()
        {
            GameManager.Progreso.tutorialVisto = false;
            yield return Cargar(Exploracion);
            var guia = GuiaNarrada.Instancia;
            Assert.IsNotNull(guia, "La escena tiene guía narrada");
            yield return Esperar(() => guia.PasoTutorial == GuiaNarrada.Paso.Mirar, 4f);
            Assert.AreEqual(GuiaNarrada.Paso.Mirar, guia.PasoTutorial, "El tutorial empieza enseñando a mirar");
            Assert.AreEqual("tut_mirar", Narrador.Actual);
            var hud = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Select(t => t.text).ToList();
            Assert.IsTrue(hud.Any(t => t.Contains("Arrastra")), "El objetivo visible coincide con la instrucción");

            // Sin girar no avanza.
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(GuiaNarrada.Paso.Mirar, guia.PasoTutorial);
            CameraController.Instancia.Girar(50f, 0f);
            yield return Esperar(() => guia.PasoTutorial == GuiaNarrada.Paso.Ninguno, 2f);
            Assert.AreEqual("tut_mover", Narrador.Actual, "Confirmado el giro, pide moverse al punto iluminado");
            Assert.AreEqual(1, Narrador.Instancia.GetComponents<AudioSource>().Length, "Una sola voz: nunca hay dos narraciones superpuestas");

            Assert.IsTrue(HotspotNavigation.Instancia.MoverA(HotspotNavigation.Instancia.Buscar("recepcion")));
            yield return Esperar(() => Narrador.Actual == "tut_hablar", 6f);
            Assert.AreEqual("tut_hablar", Narrador.Actual, "Al llegar, pide hablar con Carmen");

            Obj("npc_carmen").Interactuar();
            yield return null;
            Assert.IsTrue(DialogueManager.Instancia.Activo);
            Assert.IsFalse(Narrador.Hablando, "El narrador calla durante el diálogo");
            DialogueManager.Instancia.Saltar();
            yield return Esperar(() => Narrador.Actual == "tut_expediente", 3f);
            Assert.AreEqual("tut_expediente", Narrador.Actual, "Después pide inspeccionar el expediente");

            Narrador.Detener();
            guia.Repetir();
            Assert.AreEqual("tut_expediente", Narrador.Actual, "«Repetir instrucción» vuelve a decir el objetivo actual");

            Obj("expediente").Interactuar();
            yield return null;
            Assert.AreEqual("tut_inspeccion", Narrador.Actual, "La primera inspección explica cómo girar, acercar y salir");
            UIManager.Instancia.CerrarInspeccion();
            yield return Esperar(() => Narrador.Actual == "obj_ir_operaciones", 3f);
            Assert.AreEqual("obj_ir_operaciones", Narrador.Actual);
            Assert.IsTrue(GameManager.Progreso.tutorialVisto, "El tutorial queda completado");
        }

        [UnityTest]
        public IEnumerator Decision_CerrarTrasConfirmarTambienCompletaElObjetivo()
        {
            GameManager.Progreso.capituloActual = 1;
            GameManager.Progreso.capituloMaximo = 1;
            GameManager.Progreso.objetivos.AddRange(new[] { "hablar_hugo", "inspeccionar_impresora", "revisar_registro" });
            yield return Cargar(Exploracion);
            Obj("formulario").Interactuar();
            yield return null;
            var ui = UIManager.Instancia;
            Assert.IsTrue(ui.DecisionAbierta);
            var d = SesionIncidente.Escenario.dias[0];
            ui.SeleccionarOpcion(0, d.acciones.FindIndex(o => o.correcta));
            ui.SeleccionarOpcion(1, d.responsables.FindIndex(o => o.correcta));
            ui.SeleccionarOpcion(2, d.plazos.FindIndex(o => o.correcta));
            ui.ConfirmarDecision();
            Assert.AreEqual("dec_ok_0", Narrador.Actual, "El narrador reacciona a la decisión de ese día");
            ui.Escape();   // equivale al botón «Cerrar» / atrás de Android
            yield return null;
            Assert.IsFalse(ui.DecisionAbierta);
            Assert.IsTrue(StoryManager.Instancia.Completado("decidir_viernes"), "Cerrar una decisión ya confirmada no pierde el objetivo");
        }

        [UnityTest]
        public IEnumerator ModoAtaque_SeAbreConElExpedienteYTerminaEnDefensa()
        {
            GameManager.Progreso.ataqueVisto = false;
            GameManager.Progreso.objetivos.AddRange(new[] { "ir_recepcion", "hablar_carmen" });
            yield return Cargar(Exploracion);
            Obj("expediente").Interactuar();
            yield return null;
            var ui = UIManager.Instancia;
            ui.CerrarInspeccion();
            yield return null;
            Assert.IsTrue(ui.AtaqueAbierto, "Al cerrar el expediente empieza el modo ataque");
            Assert.AreEqual(ModoJuego.Ataque, SesionIncidente.Modo);
            Assert.AreEqual("atk_intro", Narrador.Actual);
            Assert.AreEqual(7, CadenaAtaque.Fases.Count, "La Kill Chain tiene siete fases");
            for (int i = 0; i < 7; i++)
            {
                var f = CadenaAtaque.Fases[i];
                Assert.AreEqual(i, ui.FaseAtaqueActual);
                ui.SiguienteFase();
                Assert.AreEqual(i, ui.FaseAtaqueActual, "Sin responder no se avanza de fase");
                bool acierta = i != 2;
                Assert.AreEqual(acierta, ui.ElegirControl(acierta ? f.correcto : (f.correcto + 1) % f.controles.Length));
                Assert.AreEqual(acierta ? "atk_ok" : "atk_mal", Narrador.Actual, "El narrador reacciona a la respuesta");
                Assert.IsFalse(ui.ElegirControl(f.correcto), "Solo se responde una vez por fase");
                ui.SiguienteFase();
            }
            Assert.AreEqual(6, ui.AciertosAtaque);
            Assert.AreEqual("atk_fin", Narrador.Actual);
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.name == "IrADefensa").onClick.Invoke();
            yield return null;
            Assert.IsFalse(ui.AtaqueAbierto);
            Assert.AreEqual(ModoJuego.Defensa, SesionIncidente.Modo, "Después se juega en modo defensa");
            Assert.IsTrue(GameManager.Progreso.ataqueVisto);
            Assert.IsTrue(StoryManager.Instancia.Completado("revisar_expediente"), "El objetivo queda cumplido");
            ui.AbrirAtaque();
            ui.Escape();
            Assert.IsFalse(ui.AtaqueAbierto, "Se puede omitir");
            Assert.AreEqual(ModoJuego.Defensa, SesionIncidente.Modo);
        }

        [UnityTest]
        public IEnumerator Resultados_MuestranKillChainNistYPermitenReiniciar()
        {
            GameManager.Progreso.capituloActual = 5;
            GameManager.Progreso.capituloMaximo = 5;
            GameManager.Progreso.evidencias.Add("ev_expediente");
            yield return Cargar(Exploracion);
            var ui = UIManager.Instancia;
            Assert.IsTrue(ui.ResultadosAbiertos);
            var texto = ui.TextoResultados();
            StringAssert.Contains("Kill Chain", texto);
            StringAssert.Contains("NIST CSF 2.0", texto);
            StringAssert.Contains("MODO ATAQUE", texto);
            StringAssert.Contains("MODO DEFENSA", texto);
            var b = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(x => x.name == "Reiniciar");
            b.onClick.Invoke();
            yield return null;
            Assert.AreEqual(5, GameManager.Progreso.capituloActual, "El primer toque solo pide confirmación");
            b.onClick.Invoke();
            yield return Esperar(() => CinematicaIntro.Instancia != null && CinematicaIntro.Instancia.Reproduciendo, 6f);
            Assert.AreEqual(0, GameManager.Progreso.capituloActual);
            Assert.IsEmpty(GameManager.Progreso.evidencias);
            Assert.IsTrue(CinematicaIntro.Instancia.Reproduciendo, "La partida reiniciada empieza de nuevo con la cinemática");
            CinematicaIntro.Instancia.Omitir();
            yield return Esperar(() => !CinematicaIntro.Instancia.Reproduciendo, 4f);
        }

        [UnityTest]
        public IEnumerator AR_LaTabletaAbreLasTarjetasYVolverRegresaAlMismoPunto()
        {
            yield return Cargar(Exploracion);
            Assert.IsTrue(HotspotNavigation.Instancia.MoverA(HotspotNavigation.Instancia.Buscar("recepcion")));
            yield return Esperar(() => !HotspotNavigation.Instancia.EnTransicion, 5f);
            var tableta = Obj("tableta_ar");
            Assert.IsTrue(tableta.Disponible, "La tableta AR está en la recepción desde el prólogo");
            tableta.Interactuar();
            yield return Esperar(() => SceneManager.GetActiveScene().name == GameManager.EscenaAR, 5f);
            Assert.AreEqual(GameManager.EscenaAR, SceneManager.GetActiveScene().name, "La tableta abre las tarjetas AR");
            yield return null;
            Assert.AreEqual("ar_intro", Narrador.Actual, "El mismo narrador explica el modo AR");
            var volver = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.name == "Boton_Menu");
            StringAssert.Contains("Volver", volver.GetComponentInChildren<Text>().text);
            volver.onClick.Invoke();
            yield return Esperar(() => SceneManager.GetActiveScene().name == GameManager.EscenaExploracion && HotspotNavigation.Instancia != null, 5f);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(GameManager.EscenaExploracion, SceneManager.GetActiveScene().name, "«Volver» regresa a la investigación");
            Assert.AreEqual("recepcion", HotspotNavigation.Instancia.Actual.id, "Se conserva el punto donde estaba el jugador");
            Assert.IsFalse(CinematicaIntro.Instancia.Reproduciendo, "No repite la cinemática");
        }
    }
}
