using System;
using System.Collections;
using System.Collections.Generic;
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
    /// Pruebas en modo Play de la exploración 3D «Contrarreloj»: cámara (toque vs.
    /// arrastre, interfaz), navegación por hotspots (grafo, obstáculos, bloqueos),
    /// evidencias sin duplicados, recorrido completo de los cuatro capítulos,
    /// decisiones con consecuencias y persistencia compartida con el modo AR.
    /// </summary>
    public class PruebasJuego
    {
        const string Exploracion = "Assets/BancoAndino/Escenas/Banco_Exploracion3D.unity";
        const string Menu = "Assets/BancoAndino/Escenas/MainMenu.unity";
        const string AR = "Assets/BancoAndino/Escenas/Respuesta_AR.unity";

        [SetUp]
        public void Preparar()
        {
            GameManager.ReiniciarEnMemoria();
            GameManager.Progreso.tutorialVisto = true;
            GameManager.Progreso.introVista = true;
            GameManager.Progreso.ataqueVisto = true;
            Time.timeScale = 1f;
        }

        [TearDown]
        public void Limpiar() => Time.timeScale = 1f;

        static IEnumerator Cargar(string ruta)
        {
            LogAssert.ignoreFailingMessages = false;
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ruta, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(ruta));
#endif
            yield return null;
            yield return null;
            yield return null;
        }

        static HotspotNavigation Nav => HotspotNavigation.Instancia;
        static StoryManager Story => StoryManager.Instancia;
        static UIManager UI => UIManager.Instancia;

        static IEnumerator Mover(string id)
        {
            var n = Nav.Buscar(id);
            Assert.IsNotNull(n, "No existe el nodo " + id);
            Assert.IsTrue(Nav.MoverA(n), $"No se pudo mover de {Nav.Actual.id} a {id}");
            float limite = Time.realtimeSinceStartup + 6f;
            while (Nav.EnTransicion && Time.realtimeSinceStartup < limite) yield return null;
            Assert.AreEqual(id, Nav.Actual.id);
            yield return null;
        }

        static IEnumerator Ruta(params string[] ids)
        {
            foreach (var id in ids) yield return Mover(id);
        }

        static InteractableObject Obj(string id)
        {
            var o = InteractableObject.Todos.FirstOrDefault(x => x.id == id);
            Assert.IsNotNull(o, "No existe (o no está activo) el interactivo " + id);
            return o;
        }

        static IEnumerator Interactuar(string id)
        {
            var o = Obj(id);
            Assert.IsTrue(o.Disponible, $"{id} no está disponible en el capítulo {GameManager.Progreso.capituloActual}");
            o.Interactuar();
            yield return null;
            if (DialogueManager.Instancia.Activo) DialogueManager.Instancia.Saltar();
            if (UI.InspeccionAbierta) UI.CerrarInspeccion();
            yield return null;
        }

        static IEnumerator Decidir(int dia, bool correcta)
        {
            Assert.IsTrue(UI.DecisionAbierta, "No se abrió el panel de decisión del día " + dia);
            var d = SesionIncidente.Escenario.dias[dia];
            int a = d.acciones.FindIndex(o => o.correcta == correcta);
            UI.SeleccionarOpcion(0, a);
            UI.SeleccionarOpcion(1, d.responsables.FindIndex(o => o.correcta));
            UI.SeleccionarOpcion(2, d.plazos.FindIndex(o => o.correcta));
            UI.ConfirmarDecision();
            yield return null;
            UI.TerminarDecision();
            yield return null;
        }

        static IEnumerator EsperarCapitulo(int c)
        {
            float limite = Time.realtimeSinceStartup + 10f;
            while (GameManager.Progreso.capituloActual != c && Time.realtimeSinceStartup < limite) yield return null;
            Assert.AreEqual(c, GameManager.Progreso.capituloActual, "No se avanzó al capítulo " + c);
            while (Nav.EnTransicion && Time.realtimeSinceStartup < limite) yield return null;
            yield return new WaitForSecondsRealtime(0.9f);   // fundido de capítulo
        }

        // ------------------------------------------------------------------
        [UnityTest]
        public IEnumerator Exploracion_GrafoDeHotspotsValidoYSinObstaculos()
        {
            yield return Cargar(Exploracion);
            Assert.IsNotNull(Nav);
            Assert.That(Nav.nodos.Count, Is.InRange(8, 12), "Entre 8 y 12 hotspots útiles");
            // Componentes del mundo cargados de verdad en modo Play (sin «scripts faltantes»).
            Assert.AreEqual(3, UnityEngine.Object.FindObjectsByType<PuertaZona>(FindObjectsSortMode.None).Length, "Puertas por capítulo");
            Assert.GreaterOrEqual(UnityEngine.Object.FindObjectsByType<EstadoCapitulo>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, 3, "Estados por capítulo");
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<MuroCronologia>(FindObjectsSortMode.None).Length, "Muro de cronología");
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<SonidoPendiente>(FindObjectsSortMode.None).Length, "Teléfono que suena");
            Assert.IsNotNull(GameObject.Find("Cronometro_3D"), "Falta Cronometro_3D");
            Assert.IsNotNull(GameObject.Find("Panel_Plan"), "Falta Panel_Plan");
            // Con todas las puertas abiertas (exploración libre) cada tramo debe estar libre de obstáculos.
            GameManager.ExploracionLibre = true;
            yield return null;
            yield return new WaitForSeconds(0.2f);
            Physics.SyncTransforms();
            var problemas = new List<string>();
            foreach (var n in Nav.nodos)
            {
                Assert.IsNotEmpty(n.vecinos, n.id + " no tiene vecinos");
                foreach (var v in n.vecinos)
                {
                    Assert.IsTrue(v.vecinos.Contains(n), $"La conexión {n.id}-{v.id} no es bidireccional (no hay ruta de regreso)");
                    if (!HotspotNavigation.RutaLibre(n.transform.position, v.transform.position, out var obs)) problemas.Add($"{n.id}→{v.id} cruza {obs}");
                }
                Assert.IsNotNull(Nav.Ruta(Nav.nodoInicial, n), "Nodo inalcanzable: " + n.id);
            }
            Assert.IsEmpty(problemas, string.Join("; ", problemas));
        }

        [UnityTest]
        public IEnumerator Camara_ArrastreGiraSinMoverseYToqueMueve()
        {
            yield return Cargar(Exploracion);
            var cam = CameraController.Instancia;
            Assert.AreEqual("entrada", Nav.Actual.id);
            yield return new WaitForSeconds(0.3f);

            // Arrastre largo sobre el hotspot de Recepción: gira la vista y NO activa el hotspot.
            var destino = Nav.Buscar("recepcion");
            Vector2 p = cam.Camara.WorldToScreenPoint(destino.transform.position + Vector3.up * 0.1f);
            float yaw0 = cam.Yaw;
            bool fueToque = cam.SimularGesto(p, p + new Vector2(Screen.width * 0.25f, 0), 0.4f);
            Assert.IsFalse(fueToque, "Un arrastre no debe contarse como toque");
            Assert.Greater(Mathf.Abs(cam.Yaw - yaw0), 1f, "El arrastre debe girar la vista");
            yield return null;
            Assert.AreEqual("entrada", Nav.Actual.id, "Tras arrastrar no debe activarse el hotspot");

            // Vuelve a mirar al frente y hace un toque corto: se mueve.
            cam.Teletransportar(cam.transform.position, 0f);
            yield return new WaitForSeconds(0.2f);
            p = cam.Camara.WorldToScreenPoint(destino.transform.position + Vector3.up * 0.1f);
            Assert.IsTrue(cam.SimularGesto(p, p + new Vector2(2, 1), 0.12f), "El toque corto debe reconocerse");
            Assert.IsTrue(Nav.EnTransicion || Nav.Actual == destino, "El toque corto en el hotspot debe iniciar el movimiento");
            float limite = Time.realtimeSinceStartup + 5f;
            while (Nav.EnTransicion && Time.realtimeSinceStartup < limite) yield return null;
            Assert.AreEqual("recepcion", Nav.Actual.id);
            Assert.AreEqual(1.6f, cam.transform.position.y, 0.05f, "La cámara mantiene la altura de los ojos");
        }

        [UnityTest]
        public IEnumerator Camara_ToqueSobreLaInterfazNoMueveNiGira()
        {
            yield return Cargar(Exploracion);
            var cam = CameraController.Instancia;
            yield return new WaitForSeconds(0.2f);
            var pausa = GameObject.Find("Boton_Pausa");
            Assert.IsNotNull(pausa);
            var rt = (RectTransform)pausa.transform;
            Vector3[] esquinas = new Vector3[4];
            rt.GetWorldCorners(esquinas);
            Vector2 centro = (esquinas[0] + esquinas[2]) / 2f;
            float yaw0 = cam.Yaw, pitch0 = cam.Pitch;
            bool toque = cam.SimularGesto(centro, centro + new Vector2(300, 120), 0.3f);
            Assert.IsFalse(toque);
            Assert.AreEqual(yaw0, cam.Yaw, 0.001f, "Arrastrar desde un botón no debe girar la cámara");
            Assert.AreEqual(pitch0, cam.Pitch, 0.001f);
            Assert.AreEqual("entrada", Nav.Actual.id);
        }

        [UnityTest]
        public IEnumerator Camara_PitchLimitadoYRotacionHorizontalLibre()
        {
            yield return Cargar(Exploracion);
            var cam = CameraController.Instancia;
            cam.Girar(0, 500f);
            Assert.LessOrEqual(cam.Pitch, cam.pitchMax + 0.01f);
            cam.Girar(0, -1000f);
            Assert.GreaterOrEqual(cam.Pitch, cam.pitchMin - 0.01f);
            float y0 = cam.Yaw;
            cam.Girar(720f, 0);
            Assert.AreEqual(y0 + 720f, cam.Yaw, 0.01f, "La rotación horizontal no tiene límites (360°)");
        }

        [UnityTest]
        public IEnumerator Navegacion_BloqueosPorCapituloYNodosNoConectados()
        {
            yield return Cargar(Exploracion);
            yield return Ruta("recepcion", "pasillo_sur");
            Assert.IsFalse(Nav.MoverA(Nav.Buscar("mon_entrada")), "Monitoreo está bloqueado en el prólogo");
            Assert.AreEqual("pasillo_sur", Nav.Actual.id);
            Assert.IsFalse(Nav.MoverA(Nav.Buscar("crisis_mesa")), "No se puede saltar a un nodo no conectado");
            Assert.IsTrue(Nav.PuedeVolver);
            Assert.IsTrue(Nav.Volver());
            float limite = Time.realtimeSinceStartup + 5f;
            while (Nav.EnTransicion && Time.realtimeSinceStartup < limite) yield return null;
            Assert.AreEqual("recepcion", Nav.Actual.id, "Volver regresa al punto anterior");
            // Una puerta cerrada bloquea la vista/paso hacia la sala aún no disponible.
            Physics.SyncTransforms();
            Assert.IsFalse(HotspotNavigation.RutaLibre(Nav.Buscar("pasillo_sur").transform.position, Nav.Buscar("mon_entrada").transform.position, out _),
                "La puerta de monitoreo debe estar cerrada en el prólogo");
        }

        [UnityTest]
        public IEnumerator Evidencias_NoSeDuplican()
        {
            yield return Cargar(Exploracion);
            Assert.IsTrue(EvidenceManager.Registrar("ev_impresora"));
            Assert.IsFalse(EvidenceManager.Registrar("ev_impresora"));
            Assert.IsFalse(EvidenceManager.Registrar("inexistente"));
            Assert.AreEqual(1, EvidenceManager.Cantidad);
        }

        [UnityTest]
        public IEnumerator Historia_RecorridoCompleto_PlanCorrectoRetieneFondos()
        {
            yield return Cargar(Exploracion);
            Assert.AreEqual(0, GameManager.Progreso.capituloActual);

            // Prólogo
            yield return Mover("recepcion");
            Assert.IsTrue(Story.Completado("ir_recepcion"));
            // El expediente exige hablar antes con Carmen
            Obj("expediente").Interactuar();
            yield return null;
            Assert.IsFalse(UI.InspeccionAbierta, "El requisito (hablar con Carmen) debe cumplirse antes");
            yield return Interactuar("npc_carmen");
            Assert.IsTrue(Story.Completado("hablar_carmen"));
            Obj("expediente").Interactuar();
            yield return null;
            Assert.IsTrue(UI.InspeccionAbierta, "Se abre la vista de inspección");
            Assert.IsTrue(CameraController.Instancia.Inspeccionando, "La cámara entra en modo inspección");
            float d0 = Vector3.Distance(CameraController.Instancia.transform.position, Obj("expediente").Centro);
            CameraController.Instancia.ZoomInspeccion(0.3f);
            yield return new WaitForSeconds(0.4f);
            Assert.Less(Vector3.Distance(CameraController.Instancia.transform.position, Obj("expediente").Centro), d0, "El zoom de inspección acerca la cámara");
            UI.CerrarInspeccion();
            yield return null;
            Assert.IsFalse(CameraController.Instancia.Inspeccionando);
            Assert.IsTrue(EvidenceManager.Tiene("ev_expediente"));
            yield return Ruta("pasillo_sur", "ops_escritorios");
            yield return EsperarCapitulo(1);

            // Capítulo 1 · viernes
            yield return Interactuar("npc_hugo");
            yield return Mover("ops_impresora");
            yield return Interactuar("impresora");
            yield return Interactuar("registro");
            yield return Interactuar("bandeja");
            var antes = IncidentTimer.Calcular(ModoJuego.Defensa).minutosPerdidos;
            Obj("formulario").Interactuar();
            yield return null;
            yield return Decidir(0, true);
            Assert.Less(IncidentTimer.Calcular(ModoJuego.Defensa).minutosPerdidos, antes, "La decisión correcta reduce el tiempo perdido");
            Assert.IsTrue(GameManager.Progreso.aciertoPrimerIntento[0]);
            yield return EsperarCapitulo(2);

            // Capítulo 2 · sábado
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(GameObject.Find("Puerta_Monitoreo").GetComponent<PuertaZona>().bloqueo.enabled, "La puerta de monitoreo se abre en el capítulo 2");
            Assert.IsTrue(InteractableObject.Todos.Any(o => o.id == "npc_raul"), "Raúl aparece el sábado");
            Assert.AreEqual("pasillo_sur", Nav.Actual.id);
            yield return Mover("mon_entrada");
            yield return Mover("mon_terminal");
            yield return Interactuar("terminal_swift");
            yield return Interactuar("npc_raul");
            yield return Interactuar("carpeta");
            Obj("panel_responsables").Interactuar();
            yield return null;
            Assert.IsTrue(UI.MinijuegoAbierto);
            Assert.IsFalse(UI.ColocarTarjeta(2), "Escalar antes de detectar es un error");
            for (int i = 0; i < 4; i++) Assert.IsTrue(UI.ColocarTarjeta(i));
            UI.TerminarMinijuego();
            yield return null;
            Assert.AreEqual(1, GameManager.Progreso.ordenTarjetasErrores);
            Obj("consola_incidentes").Interactuar();
            yield return null;
            yield return Decidir(1, true);
            yield return EsperarCapitulo(3);

            // Capítulo 3 · lunes
            Assert.IsFalse(InteractableObject.Todos.Any(o => o.id == "npc_raul"), "Raúl ya no está el lunes");
            Assert.IsTrue(InteractableObject.Todos.Any(o => o.id == "npc_andres"), "Andrés aparece el lunes");
            Assert.AreEqual("pasillo_norte", Nav.Actual.id);
            yield return Mover("crisis_entrada");
            yield return Interactuar("npc_andres");
            yield return Mover("crisis_mesa");
            yield return Interactuar("solicitud");
            yield return Interactuar("calendario");
            yield return Interactuar("telefono");
            Obj("pizarra").Interactuar();
            yield return null;
            Assert.IsTrue(UI.MinijuegoAbierto);
            var mj = Guion.Minijuegos["asignacion"];
            for (int i = 0; i < mj.ordenCorrecto.Count; i++) UI.AsignarResponsable(i, mj.responsableCorrecto[i]);
            Assert.IsTrue(UI.ComprobarAsignacion());
            for (int i = 0; i < 4; i++) Assert.IsTrue(UI.ColocarTarjeta(i));
            UI.TerminarMinijuego();
            yield return null;
            Obj("laptop_escalamiento").Interactuar();
            yield return null;
            yield return Decidir(2, true);
            yield return EsperarCapitulo(4);

            // Capítulo 4 · martes
            Assert.AreEqual("mon_entrada", Nav.Actual.id);
            yield return Mover("mon_terminal");
            yield return Interactuar("reloj");
            yield return Interactuar("orden");
            Obj("monitor_recepcion").Interactuar();
            yield return null;
            yield return Decidir(3, true);
            yield return Mover("mon_entrada");
            Obj("muro_cronologia").Interactuar();
            yield return null;

            Assert.IsTrue(UI.ResultadosAbiertos, "Se muestran los resultados finales");
            Assert.IsTrue(GameManager.Progreso.juegoTerminado);
            var r = ResultsManager.Defensa;
            Assert.IsTrue(r.fondosRetenidos, "Con el plan correcto los fondos quedan retenidos");
            Assert.AreEqual(5801, ResultsManager.Ataque.minutosPerdidos, "El modo ataque conserva la hora del caso (9:11)");
            var texto = UI.TextoResultados();
            StringAssert.Contains("el dinero no sale", texto);
            StringAssert.Contains("9:11", texto);
            StringAssert.Contains("Responsable:", texto);
            var p = GameManager.CalcularPuntuacion();
            Assert.AreEqual(4, p.decisionesCorrectas);
            Assert.GreaterOrEqual(p.evidencias, 10);
            Debug.Log($"[BancoAndino] Recorrido completo OK · puntuación {p.total} · estrellas {p.estrellas} · evidencias {p.evidencias}/{p.evidenciasTotal}");
        }

        [UnityTest]
        public IEnumerator Decision_Incorrecta_TieneConsecuenciaYSePuedeReconsiderar()
        {
            GameManager.Progreso.capituloActual = 1;
            GameManager.Progreso.capituloMaximo = 1;
            GameManager.Progreso.objetivos.AddRange(new[] { "hablar_hugo", "inspeccionar_impresora", "revisar_registro" });
            yield return Cargar(Exploracion);
            Assert.AreEqual("ops_escritorios", Nav.Actual.id, "El capítulo empieza en su nodo inicial");
            Obj("formulario").Interactuar();
            yield return null;
            Assert.IsTrue(UI.DecisionAbierta);
            var d = SesionIncidente.Escenario.dias[0];
            UI.SeleccionarOpcion(0, d.acciones.FindIndex(o => !o.correcta));
            UI.SeleccionarOpcion(1, d.responsables.FindIndex(o => o.correcta));
            UI.SeleccionarOpcion(2, d.plazos.FindIndex(o => o.correcta));
            UI.ConfirmarDecision();
            Assert.IsFalse(GameManager.Progreso.aciertoPrimerIntento[0]);
            Assert.AreEqual(5801, IncidentTimer.Calcular(ModoJuego.Defensa).minutosPerdidos, "Con una acción incorrecta la secuencia no cambia");
            // Reconsiderar: se corrige y ahora sí cambia el resultado.
            UI.TerminarDecision();
            yield return null;
            Assert.IsTrue(Story.Completado("decidir_viernes"), "Seguir con una decisión insuficiente también avanza (con consecuencias)");
            Story.RepetirCapitulo(1);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsFalse(Story.Completado("decidir_viernes"), "Repetir el capítulo borra su decisión");
            Assert.IsFalse(SesionIncidente.Decisiones[0].Completa);
        }

        [UnityTest]
        public IEnumerator AR_EvidenciasYDecisionesSeCompartenConLaExploracion()
        {
            yield return Cargar(AR);
            var viernes = DayTarget.Activos.First(t => t.indiceDia == 0 && t.GetComponentInParent<ARTargetBinder>() != null);
            viernes.SetRastreado(true);
            viernes.SetRastreado(false);
            viernes.SetRastreado(true);   // perder y recuperar la tarjeta
            Assert.AreEqual(1, EvidenceManager.Registradas().Count(e => e.id == "ev_impresora"), "Reescanear no duplica la evidencia");
            GameManager.AplicarDefensa("Viernes");
            Assert.IsTrue(SesionIncidente.DiaResuelto(0));
            yield return Cargar(Exploracion);
            Assert.IsTrue(EvidenceManager.Tiene("ev_impresora"), "La evidencia AR aparece en la exploración");
            Assert.IsTrue(SesionIncidente.Decisiones[0].EsCorrecta(SesionIncidente.Escenario.dias[0]), "La decisión tomada en AR se conserva");
            Assert.IsTrue(GameManager.Progreso.defensas.Contains("Viernes"));
        }

        [UnityTest]
        public IEnumerator Menu_CargaSinErroresYMuestraBotones()
        {
            yield return Cargar(Menu);
            var textos = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Select(t => t.text).ToList();
            foreach (var b in new[] { "Jugar", "Capítulos", "Instrucciones", "Ajustes", "Créditos" })
                Assert.IsTrue(textos.Any(t => t.StartsWith(b)), "Falta el botón " + b);
            // Una sola experiencia continua: AR y exploración libre van dentro de la historia, no como modos del menú.
            foreach (var b in new[] { "Modo AR (tarjetas)", "Explorar 3D (libre)" })
                Assert.IsFalse(textos.Any(t => t.StartsWith(b)), "El menú ya no debe ofrecer " + b);
        }

        // ------------------------------------------------------------------
        // Capturas para revisión visual (carpeta indicada en BA_CAPTURAS)
        [UnityTest, Category("CapturasJuego")]
        public IEnumerator Capturas_Exploracion()
        {
            string carpeta = Environment.GetEnvironmentVariable("BA_CAPTURAS");
            if (string.IsNullOrEmpty(carpeta)) { Assert.Ignore("Sin BA_CAPTURAS"); yield break; }
            Directory.CreateDirectory(carpeta);
            yield return Cargar(Menu);
            yield return new WaitForSeconds(0.5f);
            yield return Foto(carpeta, "00_menu");

            GameManager.ReiniciarEnMemoria();
            GameManager.Progreso.tutorialVisto = true;
            GameManager.Progreso.introVista = true;
            GameManager.Progreso.ataqueVisto = true;
            yield return Cargar(Exploracion);
            yield return new WaitForSeconds(1.0f);
            yield return Foto(carpeta, "01_entrada_titulo");
            yield return new WaitForSeconds(4.5f);
            yield return Foto(carpeta, "02_entrada");
            yield return Mover("recepcion");
            yield return Mirar(-20f, 5f);
            yield return Foto(carpeta, "03_recepcion");
            Obj("npc_carmen").Interactuar();
            yield return new WaitForSeconds(0.6f);
            yield return Foto(carpeta, "04_dialogo_carmen");
            DialogueManager.Instancia.Saltar();
            Obj("expediente").Interactuar();
            yield return new WaitForSeconds(1.0f);
            yield return Foto(carpeta, "05_inspeccion_expediente");
            UI.CerrarInspeccion();
            yield return Ruta("pasillo_sur");
            yield return Mirar(-90f, 0f);
            yield return Foto(carpeta, "06_pasillo_hacia_operaciones");
            yield return Mirar(0f, 0f);
            yield return Foto(carpeta, "07_pasillo_norte");
            yield return Mover("ops_escritorios");
            yield return new WaitForSeconds(5.5f);
            yield return Mirar(-35f, 5f);
            yield return Foto(carpeta, "08_operaciones_hugo");
            yield return Mover("ops_impresora");
            yield return Mirar(-80f, 10f);
            yield return Foto(carpeta, "09_impresora");
            GameManager.Progreso.objetivos.AddRange(new[] { "hablar_hugo", "inspeccionar_impresora", "revisar_registro" });
            Obj("formulario").Interactuar();
            yield return new WaitForSeconds(0.4f);
            yield return Foto(carpeta, "10_decision_viernes");
            UI.TerminarDecision();

            GameManager.ExploracionLibre = true;
            UI.Refrescar();
            yield return new WaitForSeconds(0.6f);
            yield return Ruta("ops_escritorios", "pasillo_sur", "mon_entrada");
            yield return Mirar(80f, 0f);
            yield return Foto(carpeta, "11_monitoreo");
            yield return Mover("mon_terminal");
            yield return Mirar(70f, 8f);
            yield return Foto(carpeta, "12_terminal_swift");
            yield return Mover("mon_entrada");
            yield return Mirar(180f, 0f);
            yield return Foto(carpeta, "13_muro_cronologia");
            yield return Mirar(0f, 0f);
            yield return Foto(carpeta, "14_panel_responsables");
            Obj("panel_responsables").Interactuar();
            yield return new WaitForSeconds(0.4f);
            yield return Foto(carpeta, "15_minijuego_orden");
            UI.Escape();
            yield return Ruta("pasillo_sur", "pasillo_norte", "servidores");
            yield return Mirar(-90f, 0f);
            yield return Foto(carpeta, "16_servidores");
            yield return Ruta("pasillo_norte", "crisis_entrada");
            yield return Mirar(60f, 0f);
            yield return Foto(carpeta, "17_sala_crisis");
            yield return Mover("crisis_mesa");
            yield return Mirar(20f, 5f);
            yield return Foto(carpeta, "18_mesa_coordinacion");
            UI.AbrirEvidencias();
            yield return new WaitForSeconds(0.3f);
            yield return Foto(carpeta, "19_evidencias");
            UI.Escape();
            foreach (var dia in new[] { "Viernes", "Sabado", "Lunes", "Martes" }) GameManager.AplicarDefensa(dia);
            UI.MostrarResultados();
            yield return new WaitForSeconds(0.4f);
            yield return Foto(carpeta, "20_resultados");
            var barra = UnityEngine.Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None).First(s => s.isActiveAndEnabled && s.GetComponentInParent<Canvas>().name == "Lienzo_Juego");
            barra.verticalNormalizedPosition = 0f;
            yield return Foto(carpeta, "20b_resultados_final");
            UI.AbrirAtaque();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Foto(carpeta, "22_ataque_pregunta");
            for (int i = 0; i < 7; i++)
            {
                UI.ElegirControl(i == 4 ? 1 : CadenaAtaque.Fases[i].correcto);
                yield return null;
                if (i == 4) yield return Foto(carpeta, "23_ataque_respuesta");
                UI.SiguienteFase();
            }
            yield return null;
            yield return Foto(carpeta, "24_ataque_fin");
            UI.TerminarAtaque();
            UI.CerrarResultados();
            UI.AbrirPausa();
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Foto(carpeta, "21_pausa");
            UI.Escape();
        }

        static IEnumerator Mirar(float yaw, float pitch)
        {
            var cam = CameraController.Instancia;
            cam.Teletransportar(cam.transform.position, yaw);
            cam.Girar(0, pitch);
            yield return new WaitForSeconds(0.5f);
        }

        static IEnumerator Foto(string carpeta, string nombre)
        {
            yield return null;   // WaitForEndOfFrame no se dispara en modo batch
            const int W = 1600, H = 900;
            var cam = Camera.main;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var lienzos = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            foreach (var c in lienzos) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.05f; }
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            foreach (var c in lienzos) c.renderMode = RenderMode.ScreenSpaceOverlay;
            File.WriteAllBytes(Path.Combine(carpeta, nombre + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            rt.Release();
        }
    }
}
