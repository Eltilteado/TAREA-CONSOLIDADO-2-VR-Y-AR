using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace BancoAndino.Tests
{
    /// <summary>
    /// Pruebas en modo Play de la escena de vista previa y de la escena AR en
    /// modo simulado. Simulan toques con el EventSystem real (raycast físico).
    /// </summary>
    public class PruebasMapa
    {
        const string Preview = "Assets/BancoAndino/Escenas/Mapa_BancoAndino_Preview.unity";
        const string AR = "Assets/BancoAndino/Escenas/Respuesta_AR.unity";

        static readonly string[] Frases = { "impresora apagada", "A file is missing or changed", "feriado en Filipinas", "9:11" };

        [SetUp]
        public void Preparar() => GameManager.ReiniciarEnMemoria();   // progreso vacío, sin tocar PlayerPrefs

        IEnumerator Cargar(string ruta)
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ruta, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(System.IO.Path.GetFileNameWithoutExtension(ruta));
#endif
            yield return null;
            yield return null;
        }

        static DayTarget Modulo(int dia) => DayTarget.Activos.First(t => t.indiceDia == dia);

        static string TextoPanel(string nombre)
        {
            var panel = GameObject.Find(nombre);
            Assert.IsNotNull(panel, "No existe el panel " + nombre);
            return string.Join("\n", panel.GetComponentsInChildren<Text>().Select(t => t.text));
        }

        /// <summary>Toca el objeto del día: raycast real del EventSystem desde la cámara.</summary>
        static GameObject Tocar(int dia)
        {
            var cam = Camera.main;
            var obj = Modulo(dia).GetComponentsInChildren<InteractableEvidence>().First();
            var col = obj.GetComponent<Collider>();
            Vector2 sp = cam.WorldToScreenPoint(col.bounds.center);
            var ev = new PointerEventData(EventSystem.current) { position = sp };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ev, hits);
            Assert.IsTrue(hits.Count > 0, $"El toque en {obj.name} no alcanzó ningún objeto");
            var tocado = hits[0].gameObject;
            var ie = tocado.GetComponentInParent<InteractableEvidence>();
            Assert.IsNotNull(ie, $"El primer objeto bajo el toque fue {tocado.name}, no un objeto táctil del día");
            ExecuteEvents.ExecuteHierarchy(tocado, ev, ExecuteEvents.pointerClickHandler);
            return tocado;
        }

        static void ElegirCorrecto(int dia)
        {
            var d = SesionIncidente.Escenario.dias[dia];
            var picker = ActionPicker.Instancia;
            picker.Abrir(dia);
            picker.Seleccionar(0, d.acciones.FindIndex(o => o.correcta));
            picker.Seleccionar(1, d.responsables.FindIndex(o => o.correcta));
            picker.Seleccionar(2, d.plazos.FindIndex(o => o.correcta));
            picker.Confirmar();
        }

        static void ElegirIncorrecto(int dia)
        {
            var d = SesionIncidente.Escenario.dias[dia];
            var picker = ActionPicker.Instancia;
            picker.Abrir(dia);
            picker.Seleccionar(0, d.acciones.FindIndex(o => !o.correcta));
            picker.Seleccionar(1, d.responsables.FindIndex(o => o.correcta));
            picker.Seleccionar(2, d.plazos.FindIndex(o => o.correcta));
            picker.Confirmar();
        }

        [UnityTest]
        public IEnumerator Preview_CuatroModulosConObjetosTactiles()
        {
            yield return Cargar(Preview);
            Assert.AreEqual(4, DayTarget.Activos.Count, "Deben existir cuatro módulos");
            for (int i = 0; i < 4; i++)
            {
                var objs = Modulo(i).GetComponentsInChildren<InteractableEvidence>();
                Assert.IsTrue(objs.Length > 0, "Módulo sin objeto táctil: " + i);
                foreach (var o in objs)
                {
                    Assert.AreEqual(i, o.indiceDia);
                    Assert.IsTrue(o.GetComponent<Collider>().enabled);
                }
                Assert.IsNotNull(Modulo(i).transform.Find("Anclajes/Cronometro_3D"), "Falta Cronometro_3D");
                Assert.IsNotNull(Modulo(i).transform.Find("Anclajes/Panel_Plan"), "Falta Panel_Plan");
            }
        }

        [UnityTest]
        public IEnumerator Preview_CadaTarjetaMuestraEvidenciaYOpciones()
        {
            yield return Cargar(Preview);
            var pc = Object.FindAnyObjectByType<PreviewController>();
            for (int i = 0; i < 4; i++)
            {
                pc.Seleccionar(i, true);
                yield return null;
                Assert.AreEqual(i, SesionIncidente.DiaActivo, "El botón del día no activó el módulo");
                Tocar(i);
                yield return null;
                Assert.AreEqual(i, ActionPicker.Instancia.DiaAbierto, "El toque no abrió la evidencia del día " + i);
                var texto = TextoPanel("Panel_ActionPicker");
                StringAssert.Contains(Frases[i], texto);
                StringAssert.Contains("Acción", texto);
                StringAssert.Contains("Responsable", texto);
                StringAssert.Contains("Plazo", texto);
                Debug.Log($"[Prueba] Día {i}: evidencia y opciones visibles.");
            }
        }

        [UnityTest]
        public IEnumerator Ataque_SecuenciaDelCaso()
        {
            yield return Cargar(Preview);
            SesionIncidente.SetModo(ModoJuego.Ataque);
            var r = IncidentTimer.Calcular();
            Assert.AreEqual(5801, r.minutosPerdidos);
            Assert.IsFalse(r.fondosRetenidos);
            var sello = Modulo(0).transform.Find("Estados/Sello_Marca");
            Assert.IsFalse(sello.gameObject.activeSelf, "El sello no debe verse en modo Ataque");
            Assert.IsTrue(Modulo(1).transform.Find("Estados/Icono_Alerta_SWIFT").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Defensa_PlanCorrecto_FondosRetenidosDesdeElViernes()
        {
            yield return Cargar(Preview);
            SesionIncidente.SetModo(ModoJuego.Defensa);
            for (int i = 0; i < 4; i++) ElegirCorrecto(i);
            yield return new WaitForSeconds(1.5f);

            var r = IncidentTimer.Calcular();
            Assert.IsTrue(r.planCompleto);
            Assert.IsTrue(r.fondosRetenidos);
            Assert.AreEqual(0, r.primerDiaCorrecto, "El congelamiento debe ocurrir el viernes");
            Assert.AreEqual(150, r.minutosPerdidos);

            Assert.IsTrue(Modulo(0).transform.Find("Estados/Sello_Marca").gameObject.activeSelf, "Falta el sello «Fondos retenidos» en el viernes");
            Assert.IsTrue(Modulo(0).transform.Find("Estados/Reportes_Impresos").gameObject.activeSelf);
            Assert.IsTrue(Modulo(1).transform.Find("Estados/Icono_OK_SWIFT").gameObject.activeSelf);
            Assert.IsFalse(Modulo(1).transform.Find("Estados/Icono_Alerta_SWIFT").gameObject.activeSelf);

            var crono = Modulo(0).GetComponentInChildren<CronometroDisplay>();
            Assert.AreEqual("2 h 30 min", crono.valor.text, "El cronómetro 3D no refleja las decisiones");
            var plan = Modulo(0).GetComponentInChildren<PanelPlanDisplay>();
            Assert.AreEqual("FONDOS RETENIDOS", plan.pie.text);
            StringAssert.Contains("[OK]", plan.cuerpo.text);

            PlanBuilder.Instancia.Abrir();
            yield return null;
            StringAssert.Contains("FONDOS RETENIDOS desde el viernes", TextoPanel("Panel_PlanFinal"));
        }

        [UnityTest]
        public IEnumerator Defensa_ViernesIncorrecto_CongelamientoTardio()
        {
            yield return Cargar(Preview);
            SesionIncidente.SetModo(ModoJuego.Defensa);
            ElegirIncorrecto(0);
            for (int i = 1; i < 4; i++) ElegirCorrecto(i);
            yield return null;
            var r = IncidentTimer.Calcular();
            Assert.IsFalse(r.fondosRetenidos);
            Assert.AreEqual(1590, r.minutosPerdidos, "Sin el viernes, el congelamiento pasa al sábado (dato de simulación)");
            Assert.IsFalse(Modulo(0).transform.Find("Estados/Sello_Marca").gameObject.activeSelf);
            StringAssert.Contains("[REVISAR]", PlanBuilder.TextoPlan(false));
        }

        [UnityTest]
        public IEnumerator AR_ModoSimulado_CuatroImageTargets()
        {
            yield return Cargar(AR);
            foreach (var n in new[] { "Tarjeta_Viernes", "Tarjeta_Sabado", "Tarjeta_Lunes", "Tarjeta_Martes" })
            {
                var go = GameObject.Find(n);
                Assert.IsNotNull(go, "Falta " + n);
                var b = go.GetComponent<ARTargetBinder>();
                Assert.IsNotNull(b);
                Assert.AreEqual(n, b.nombreTarget);
                Assert.AreEqual(0.15f, b.anchoImpresoMetros, 1e-4f);
                Assert.IsNotNull(b.marcador);
                Assert.IsTrue(b.marcador.isReadable, "El marcador debe ser legible para Vuforia");
                var m = b.dayTarget.transform;
                Assert.AreEqual(go.transform, m.parent, "El prefab debe ser hijo de su Image Target");
                Assert.AreEqual(0f, m.localPosition.y, 1e-5f, "Altura cero en el plano de la tarjeta");
            }
            var ar = Object.FindAnyObjectByType<ARSceneController>();
            if (!ARTargetBinder.VuforiaDisponible)
            {
                Assert.IsTrue(ar.modoSimulado);
                var pc = Object.FindAnyObjectByType<PreviewController>();
                for (int i = 0; i < 4; i++)
                {
                    pc.Seleccionar(i, true);
                    yield return null;
                    Tocar(i);
                    yield return null;
                    Assert.AreEqual(i, ActionPicker.Instancia.DiaAbierto);
                }
            }
        }
    }
}
