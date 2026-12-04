using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;

namespace BancoAndino
{
    /// <summary>
    /// Integración aislada con Vuforia Engine. No referencia el SDK en tiempo de
    /// compilación (usa reflexión), por lo que el proyecto compila y la vista
    /// previa funciona aunque Vuforia no esté instalado.
    ///
    /// Con Vuforia instalado: crea en tiempo de ejecución un Image Target con
    /// el nombre indicado (Tarjeta_Viernes, ...) a partir del PNG del marcador,
    /// con el ancho impreso en metros, y mueve el módulo del día como hijo del
    /// target. Añade DefaultObserverEventHandler para mostrar/ocultar el módulo.
    /// </summary>
    public class ARTargetBinder : MonoBehaviour
    {
        public string nombreTarget = "Tarjeta_Viernes";
        public Texture2D marcador;
        [Tooltip("Ancho impreso de la tarjeta en metros (15 cm).")]
        public float anchoImpresoMetros = 0.15f;
        public DayTarget dayTarget;
        [Tooltip("Tarjeta de referencia visible solo en el modo simulado (sin Vuforia).")]
        public GameObject tarjetaSimulada;

        public GameObject TargetCreado { get; private set; }

        public static Type BuscarTipo(string nombreCompleto)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = null;
                try { t = asm.GetType(nombreCompleto, false); } catch { }
                if (t != null) return t;
            }
            return null;
        }

        static Type BuscarPorNombre(string nombre)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] tipos;
                try { tipos = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { tipos = e.Types.Where(x => x != null).ToArray(); }
                foreach (var t in tipos) if (t.Name == nombre) return t;
            }
            return null;
        }

        public static bool VuforiaDisponible => BuscarTipo("Vuforia.VuforiaBehaviour") != null;

        static object Estatico(Type t, string prop) =>
            t?.GetProperty(prop, BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        static object Prop(object o, string prop) =>
            o?.GetType().GetProperty(prop, BindingFlags.Public | BindingFlags.Instance)?.GetValue(o);

        public static bool VuforiaCorriendo()
        {
            var app = Estatico(BuscarTipo("Vuforia.VuforiaApplication"), "Instance");
            return Prop(app, "IsRunning") is bool b && b;
        }

        /// <summary>Añade VuforiaBehaviour a la cámara principal si la escena aún no tiene ARCamera.</summary>
        public static void AsegurarARCamera()
        {
            var tipo = BuscarTipo("Vuforia.VuforiaBehaviour");
            if (tipo == null || UnityEngine.Object.FindAnyObjectByType(tipo) != null) return;
            var cam = Camera.main;
            if (cam == null) return;
            cam.gameObject.AddComponent(tipo);
            var errores = BuscarPorNombre("DefaultInitializationErrorHandler");
            if (errores != null && typeof(Component).IsAssignableFrom(errores)) cam.gameObject.AddComponent(errores);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }

        IEnumerator Start()
        {
            if (!VuforiaDisponible) yield break;
            if (tarjetaSimulada != null) tarjetaSimulada.SetActive(false);
            if (dayTarget != null) dayTarget.SetVisible(false);
            float limite = Time.realtimeSinceStartup + 30f;
            while (!VuforiaCorriendo() && Time.realtimeSinceStartup < limite) yield return null;
            if (!VuforiaCorriendo())
            {
                Debug.LogWarning("[BancoAndino] Vuforia no se inició (¿falta la clave de licencia en Vuforia Configuration?).");
                yield break;
            }
            Crear();
        }

        void Crear()
        {
            try
            {
                var vb = Estatico(BuscarTipo("Vuforia.VuforiaBehaviour"), "Instance");
                var factory = Prop(vb, "ObserverFactory");
                var metodo = factory?.GetType().GetMethods().FirstOrDefault(m =>
                {
                    if (m.Name != "CreateImageTarget") return false;
                    var p = m.GetParameters();
                    return p.Length == 3 && p[0].ParameterType == typeof(Texture2D) && p[1].ParameterType == typeof(float) && p[2].ParameterType == typeof(string);
                });
                if (metodo == null)
                {
                    Debug.LogError("[BancoAndino] No se encontró ObserverFactory.CreateImageTarget(Texture2D, float, string). Revisa la versión de Vuforia.");
                    return;
                }
                var target = metodo.Invoke(factory, new object[] { marcador, anchoImpresoMetros, nombreTarget }) as Component;
                if (target == null) return;
                TargetCreado = target.gameObject;
                TargetCreado.name = nombreTarget;

                var handlerType = BuscarPorNombre("DefaultObserverEventHandler");
                Component handler = handlerType != null ? TargetCreado.AddComponent(handlerType) : null;

                // Mover el contenido (módulo del día) como hijo del Image Target.
                for (int i = transform.childCount - 1; i >= 0; i--)
                {
                    var c = transform.GetChild(i);
                    if (tarjetaSimulada != null && c.gameObject == tarjetaSimulada) continue;
                    c.SetParent(TargetCreado.transform, false);
                }

                if (handler != null)
                {
                    Escuchar(handler, "OnTargetFound", () => { dayTarget?.SetVisible(true); dayTarget?.SetRastreado(true); });
                    Escuchar(handler, "OnTargetLost", () => { dayTarget?.SetRastreado(false); dayTarget?.SetVisible(false); });
                }
                Debug.Log($"[BancoAndino] Image Target creado: {nombreTarget} ({anchoImpresoMetros * 100f:0} cm)");
            }
            catch (Exception e)
            {
                Debug.LogError("[BancoAndino] Error al crear el Image Target " + nombreTarget + ": " + e);
            }
        }

        static void Escuchar(Component handler, string campo, UnityAction accion)
        {
            var f = handler.GetType().GetField(campo, BindingFlags.Public | BindingFlags.Instance);
            if (f?.GetValue(handler) is UnityEvent ev) ev.AddListener(accion);
        }
    }
}
